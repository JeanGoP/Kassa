using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TPV.Application.Interfaces;

namespace TPV.Infrastructure.Persistence;

internal sealed class ServiceOrderNumberGenerator(ApplicationDbContext context) : IServiceOrderNumberGenerator
{
    private const int MaximumSequence = 999999;
    private const string SequencePattern = "[0-9][0-9][0-9][0-9][0-9][0-9]";
    private static readonly TimeZoneInfo ColombiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");

    public async Task<string> AllocateAsync(int tenantId, int branchId, DateTime intakeDateTime)
    {
        var prefix = GetPrefix(branchId, intakeDateTime);
        await AcquireLockAsync(FormattableString.Invariant($"Kassa:OT:{tenantId}:{prefix}"));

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

    private async Task AcquireLockAsync(string resource)
    {
        var transaction = context.Database.CurrentTransaction
            ?? throw new InvalidOperationException("El consecutivo de la orden requiere una transacción activa.");
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            SELECT @result;
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@resource";
        parameter.DbType = DbType.String;
        parameter.Size = 255;
        parameter.Value = resource;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync();
        if (result is -1 or -2 or -3)
            throw new InvalidOperationException("No se pudo reservar el consecutivo en este momento. Vuelva a guardar la orden.");
        if (result is not int code || code < 0)
            throw new InvalidOperationException("No se pudo obtener el consecutivo de la orden de taller.");
    }
}
