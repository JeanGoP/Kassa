using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Domain.Entities;
using TPV.Domain.Interfaces;

namespace TPV.Application.Services;

public class TechnicianAvailabilityService(
    IRepository<Branch> branches,
    IRepository<Technician> technicians,
    IRepository<TechnicianShift> shifts,
    IRepository<TechnicianAbsence> absences,
    ICurrentTenantService currentTenant,
    IUserService users,
    IApplicationTransaction transaction) : ITechnicianAvailabilityService
{
    private const int MaxQueryDays = 93;
    private const int MaxRecurrenceDays = 366;

    public async Task<IReadOnlyList<TechnicianAvailabilityPointDto>> GetPointsAsync(string userId, bool isAdmin)
    {
        var (tenantId, assignedBranchId) = await GetScopeAsync(userId, isAdmin);
        var points = await branches.GetAsync(
            point => point.TenantId > 0 && (!tenantId.HasValue || point.TenantId == tenantId) &&
                (!assignedBranchId.HasValue || point.Id == assignedBranchId),
            orderBy: query => query.OrderBy(point => point.Name).ThenBy(point => point.Id));
        return points.Select(point => new TechnicianAvailabilityPointDto(point.Id, point.Name, point.IsActive)).ToArray();
    }

    public async Task<TechnicianAvailabilityResponseDto> GetAsync(
        int branchId, DateOnly from, DateOnly to, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(branchId, userId, isAdmin);
        if (from > to || to == DateOnly.MaxValue || to.DayNumber - from.DayNumber >= MaxQueryDays)
            throw new InvalidOperationException($"Seleccione un periodo válido de máximo {MaxQueryDays} días.");

        var lower = from.ToDateTime(TimeOnly.MinValue);
        var upper = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var pointShifts = await shifts.GetAsync(
            item => item.TenantId == branch.TenantId && item.BranchId == branch.Id && item.IsActive &&
                item.StartsAt < upper && item.EndsAt > lower,
            orderBy: query => query.OrderBy(item => item.StartsAt).ThenBy(item => item.Id));
        var pointAbsences = await absences.GetAsync(
            item => item.TenantId == branch.TenantId && item.BranchId == branch.Id && item.IsActive &&
                item.StartsAt < upper && item.EndsAt > lower,
            orderBy: query => query.OrderBy(item => item.StartsAt).ThenBy(item => item.Id));

        var historyIds = pointShifts.Select(item => item.TechnicianId)
            .Concat(pointAbsences.Select(item => item.TechnicianId)).Distinct().ToArray();
        var people = await technicians.GetAsync(
            person => person.TenantId == branch.TenantId &&
                ((person.IsActive && (person.BranchId == null || person.BranchId == branch.Id)) || historyIds.Contains(person.Id)),
            orderBy: query => query.OrderBy(person => person.Name).ThenBy(person => person.Id));

        var totals = TechnicianAvailabilityCalculator.Calculate(from, to, pointShifts, pointAbsences);
        var peopleDtos = people.Select(person =>
        {
            var canSchedule = branch.IsActive && person.IsActive && (person.BranchId == null || person.BranchId == branch.Id);
            return totals.TryGetValue(person.Id, out var minutes)
                ? new TechnicianAvailabilityPersonDto(person.Id, person.Name, canSchedule,
                    minutes.ScheduledMinutes, minutes.AbsenceMinutes, minutes.AvailableMinutes)
                : new TechnicianAvailabilityPersonDto(person.Id, person.Name, canSchedule, 0, 0, 0);
        }).ToArray();

        return new TechnicianAvailabilityResponseDto(branch.Id, from, to, peopleDtos,
            pointShifts.Select(ToDto).ToArray(), pointAbsences.Select(ToDto).ToArray());
    }

    public async Task<IReadOnlyList<TechnicianShiftDto>> CreateShiftAsync(
        TechnicianShiftRequest request, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(request.BranchId, userId, isAdmin, forWrite: true);
        var intervals = ExpandShifts(request);
        return await WithTechnicianLockAsync<IReadOnlyList<TechnicianShiftDto>>(branch, request.TechnicianId, async () =>
        {
            await RequireCurrentTechnicianAsync(branch, request.TechnicianId);
            await EnsureNoShiftOverlapAsync(branch.TenantId, request.TechnicianId, intervals);

            var created = new List<TechnicianShiftDto>(intervals.Count);
            foreach (var (startsAt, endsAt) in intervals)
            {
                var shift = await shifts.AddAsync(new TechnicianShift
                {
                    TenantId = branch.TenantId, BranchId = branch.Id, TechnicianId = request.TechnicianId,
                    StartsAt = startsAt, EndsAt = endsAt
                });
                created.Add(ToDto(shift));
            }
            return created;
        });
    }

    public async Task UpdateShiftAsync(int id, TechnicianShiftRequest request, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(request.BranchId, userId, isAdmin, forWrite: true);
        var initial = await FindShiftAsync(branch, id);
        EnsureSameTechnician(initial.TechnicianId, request.TechnicianId);
        if (request.RepeatUntil.HasValue || request.DaysOfWeek is { Length: > 0 })
            throw new InvalidOperationException("La edición cambia un solo turno. Para repetirlo, cree un turno nuevo.");
        ValidateShiftInterval(request.StartsAt, request.EndsAt);

        await WithTechnicianLockAsync(branch, initial.TechnicianId, async () =>
        {
            var shift = await FindShiftAsync(branch, id);
            await EnsureNoShiftOverlapAsync(branch.TenantId, shift.TechnicianId,
                [(request.StartsAt, request.EndsAt)], excludedId: shift.Id);
            shift.StartsAt = request.StartsAt;
            shift.EndsAt = request.EndsAt;
            await shifts.UpdateAsync(shift);
            return true;
        });
    }

    public async Task DeleteShiftAsync(int id, int branchId, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(branchId, userId, isAdmin, forWrite: true);
        var initial = await FindShiftAsync(branch, id, includeInactive: true);
        await WithTechnicianLockAsync(branch, initial.TechnicianId, async () =>
        {
            var shift = await FindShiftAsync(branch, id, includeInactive: true);
            if (shift.IsActive)
            {
                shift.IsActive = false;
                await shifts.UpdateAsync(shift);
            }
            return true;
        });
    }

    public async Task<TechnicianAbsenceDto> CreateAbsenceAsync(TechnicianAbsenceRequest request, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(request.BranchId, userId, isAdmin, forWrite: true);
        ValidateInterval(request.StartsAt, request.EndsAt);
        var category = NormalizeCategory(request.Category);

        return await WithTechnicianLockAsync(branch, request.TechnicianId, async () =>
        {
            await RequireCurrentTechnicianAsync(branch, request.TechnicianId);
            var absence = await absences.AddAsync(new TechnicianAbsence
            {
                TenantId = branch.TenantId, BranchId = branch.Id, TechnicianId = request.TechnicianId,
                StartsAt = request.StartsAt, EndsAt = request.EndsAt, Category = category
            });
            return ToDto(absence);
        });
    }

    public async Task UpdateAbsenceAsync(int id, TechnicianAbsenceRequest request, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(request.BranchId, userId, isAdmin, forWrite: true);
        var initial = await FindAbsenceAsync(branch, id);
        EnsureSameTechnician(initial.TechnicianId, request.TechnicianId);
        ValidateInterval(request.StartsAt, request.EndsAt);
        var category = NormalizeCategory(request.Category);

        await WithTechnicianLockAsync(branch, initial.TechnicianId, async () =>
        {
            var absence = await FindAbsenceAsync(branch, id);
            absence.StartsAt = request.StartsAt;
            absence.EndsAt = request.EndsAt;
            absence.Category = category;
            await absences.UpdateAsync(absence);
            return true;
        });
    }

    public async Task DeleteAbsenceAsync(int id, int branchId, string userId, bool isAdmin)
    {
        var branch = await RequireBranchAsync(branchId, userId, isAdmin, forWrite: true);
        var initial = await FindAbsenceAsync(branch, id, includeInactive: true);
        await WithTechnicianLockAsync(branch, initial.TechnicianId, async () =>
        {
            var absence = await FindAbsenceAsync(branch, id, includeInactive: true);
            if (absence.IsActive)
            {
                absence.IsActive = false;
                await absences.UpdateAsync(absence);
            }
            return true;
        });
    }

    private async Task<(int? TenantId, int? AssignedBranchId)> GetScopeAsync(string userId, bool isAdmin)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new UnauthorizedAccessException();
        var tenantId = currentTenant.TenantId;
        if (tenantId is <= 0) throw new UnauthorizedAccessException();
        if (isAdmin && tenantId.HasValue) return (tenantId, null);

        var assignedBranchId = await users.GetUserBranchIdAsync(userId);
        if (assignedBranchId is null or <= 0) throw new UnauthorizedAccessException();
        return (tenantId, assignedBranchId);
    }

    private async Task<Branch> RequireBranchAsync(int branchId, string userId, bool isAdmin, bool forWrite = false)
    {
        var (tenantId, assignedBranchId) = await GetScopeAsync(userId, isAdmin);
        if (assignedBranchId.HasValue && assignedBranchId != branchId) throw new UnauthorizedAccessException();

        var branch = (await branches.GetAsync(point => point.Id == branchId && point.TenantId > 0 &&
            (!tenantId.HasValue || point.TenantId == tenantId), take: 1)).FirstOrDefault();
        if (branch == null) throw new UnauthorizedAccessException();
        if (forWrite && !branch.IsActive)
            throw new InvalidOperationException("El punto está inactivo. Su disponibilidad histórica sigue en consulta.");
        return branch;
    }

    private async Task RequireCurrentTechnicianAsync(Branch branch, int technicianId)
    {
        var matches = await technicians.GetAsync(person => person.Id == technicianId && person.IsActive &&
            person.TenantId == branch.TenantId && (person.BranchId == null || person.BranchId == branch.Id), take: 1);
        if (matches.Count == 0) throw new InvalidOperationException("Seleccione un técnico activo habilitado para este punto.");
    }

    private static void EnsureSameTechnician(int current, int requested)
    {
        if (current != requested)
            throw new InvalidOperationException("Para cambiar el técnico, anule el registro y cree uno nuevo.");
    }

    private async Task<TechnicianShift> FindShiftAsync(Branch branch, int id, bool includeInactive = false) =>
        (await shifts.GetAsync(item => item.Id == id && item.TenantId == branch.TenantId && item.BranchId == branch.Id &&
            (includeInactive || item.IsActive), take: 1)).FirstOrDefault()
        ?? throw new KeyNotFoundException("El turno no existe en este punto.");

    private async Task<TechnicianAbsence> FindAbsenceAsync(Branch branch, int id, bool includeInactive = false) =>
        (await absences.GetAsync(item => item.Id == id && item.TenantId == branch.TenantId && item.BranchId == branch.Id &&
            (includeInactive || item.IsActive), take: 1)).FirstOrDefault()
        ?? throw new KeyNotFoundException("La ausencia no existe en este punto.");

    private Task<T> WithTechnicianLockAsync<T>(Branch branch, int technicianId, Func<Task<T>> operation) =>
        transaction.ExecuteAsync(async () =>
        {
            await transaction.AcquireLockAsync(FormattableString.Invariant($"Kassa:disponibilidad:{branch.TenantId}:{technicianId}"));
            return await operation();
        });

    private async Task EnsureNoShiftOverlapAsync(int tenantId, int technicianId,
        IReadOnlyList<(DateTime StartsAt, DateTime EndsAt)> intervals, int? excludedId = null)
    {
        var earliest = intervals[0].StartsAt;
        var latest = intervals[^1].EndsAt;
        var candidates = await shifts.GetAsync(item => item.TenantId == tenantId && item.TechnicianId == technicianId &&
            item.IsActive && item.Id != excludedId && item.StartsAt < latest && item.EndsAt > earliest);
        if (candidates.Any(item => intervals.Any(interval => item.StartsAt < interval.EndsAt && item.EndsAt > interval.StartsAt)))
            throw new InvalidOperationException("Uno o más turnos se cruzan con un turno vigente del técnico en la empresa.");
    }

    private static IReadOnlyList<(DateTime StartsAt, DateTime EndsAt)> ExpandShifts(TechnicianShiftRequest request)
    {
        ValidateShiftInterval(request.StartsAt, request.EndsAt);
        var days = request.DaysOfWeek;
        if (!request.RepeatUntil.HasValue && (days == null || days.Length == 0))
            return [(request.StartsAt, request.EndsAt)];

        var firstDay = DateOnly.FromDateTime(request.StartsAt);
        if (request.RepeatUntil is not DateOnly lastDay || lastDay < firstDay ||
            lastDay.DayNumber - firstDay.DayNumber >= MaxRecurrenceDays)
            throw new InvalidOperationException($"Indique un periodo de repetición de máximo {MaxRecurrenceDays} días, contando desde el inicio.");
        if (days == null || days.Length == 0 || days.Any(day => day is < 0 or > 6))
            throw new InvalidOperationException("Seleccione los días de la semana para repetir el turno.");

        var startTime = TimeOnly.FromDateTime(request.StartsAt);
        var duration = request.EndsAt - request.StartsAt;
        var intervals = new List<(DateTime StartsAt, DateTime EndsAt)>();
        for (var dayNumber = firstDay.DayNumber; dayNumber <= lastDay.DayNumber; dayNumber++)
        {
            var date = DateOnly.FromDayNumber(dayNumber);
            if (!days.Contains((int)date.DayOfWeek)) continue;

            var startsAt = date.ToDateTime(startTime);
            if (DateTime.MaxValue - startsAt < duration)
                throw new InvalidOperationException("Un turno repetido termina fuera del rango de fechas permitido.");
            intervals.Add((startsAt, startsAt.Add(duration)));
        }
        if (intervals.Count == 0)
            throw new InvalidOperationException("No hay días seleccionados dentro del periodo de repetición.");
        return intervals;
    }

    private static void ValidateShiftInterval(DateTime startsAt, DateTime endsAt)
    {
        ValidateInterval(startsAt, endsAt);
        if (endsAt - startsAt > TimeSpan.FromDays(1))
            throw new InvalidOperationException("Un turno puede durar máximo 24 horas.");
    }

    private static void ValidateInterval(DateTime startsAt, DateTime endsAt)
    {
        if (startsAt.Kind != DateTimeKind.Unspecified || endsAt.Kind != DateTimeKind.Unspecified)
            throw new InvalidOperationException("Use la hora de Colombia sin indicar zona ni desplazamiento horario.");
        if (startsAt == default || startsAt >= endsAt ||
            startsAt.Ticks % TimeSpan.TicksPerMinute != 0 || endsAt.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new InvalidOperationException("Indique la hora de inicio y una hora de fin posterior, con precisión de minutos.");
    }

    private static string NormalizeCategory(string? category)
    {
        var normalized = category?.Trim().ToUpperInvariant();
        if (normalized is not ("VACACIONES" or "INCAPACIDAD" or "CAPACITACION" or "OTRA"))
            throw new InvalidOperationException("Seleccione una categoría de ausencia válida.");
        return normalized;
    }

    private static TechnicianShiftDto ToDto(TechnicianShift item) =>
        new(item.Id, item.TechnicianId, item.StartsAt, item.EndsAt);

    private static TechnicianAbsenceDto ToDto(TechnicianAbsence item) =>
        new(item.Id, item.TechnicianId, item.StartsAt, item.EndsAt, item.Category);
}
