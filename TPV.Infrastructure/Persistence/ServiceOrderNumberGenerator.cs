using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TPV.Application.Interfaces;

namespace TPV.Infrastructure.Persistence;

internal sealed class ServiceOrderNumberGenerator(ApplicationDbContext context, IApplicationTransaction transaction) : IServiceOrderNumberGenerator
{
    private const int MaximumSequence = 999999;
    private const string SequencePattern = "[0-9][0-9][0-9][0-9][0-9][0-9]";
    private static readonly TimeZoneInfo ColombiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");

    public async Task<string> AllocateAsync(int tenantId, int branchId, DateTime intakeDateTime)
    {
        var prefix = GetPrefix(branchId, intakeDateTime);
        await transaction.AcquireLockAsync(FormattableString.Invariant($"Kassa:OT:{tenantId}:{prefix}"));

        var pattern = prefix + SequencePattern;
        var previous = await context.ServiceOrders
            .Where(order => order.TenantId == tenantId && order.OrderNumber.StartsWith(prefix)
                && EF.Functions.Like(order.OrderNumber, pattern))
            .OrderByDescending(order => order.OrderNumber)
            .Select(order => order.OrderNumber)
            .FirstOrDefaultAsync();

        var sequence = previous == null ? 0 : int.Parse(previous.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture);
        if (sequence >= MaximumSequence)
            throw new InvalidOperationException("Se agotaron los consecutivos de órdenes de taller de este punto para el año del ingreso.");

        return FormattableString.Invariant($"{prefix}{sequence + 1:D6}");
    }

    private static string GetPrefix(int branchId, DateTime intakeDateTime)
    {
        // The datetime-local input already represents Colombian wall time.
        var localIntake = intakeDateTime.Kind == DateTimeKind.Unspecified
            ? intakeDateTime
            : TimeZoneInfo.ConvertTime(intakeDateTime, ColombiaTimeZone);
        return FormattableString.Invariant($"P{branchId}-{localIntake.Year:D4}-");
    }

}
