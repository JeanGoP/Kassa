using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Data;
using System.Threading.Tasks;
using TPV.Application.Interfaces;

namespace TPV.Infrastructure.Persistence
{
    public class ApplicationTransaction : IApplicationTransaction
    {
        private readonly ApplicationDbContext _dbContext;

        public ApplicationTransaction(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
        {
            if (_dbContext.Database.CurrentTransaction != null)
            {
                return await operation();
            }

            await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var result = await operation();
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task AcquireLockAsync(string resource)
        {
            var transaction = _dbContext.Database.CurrentTransaction
                ?? throw new InvalidOperationException("La operación requiere una transacción activa.");
            await using var command = _dbContext.Database.GetDbConnection().CreateCommand();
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
                throw new InvalidOperationException("Otro usuario está guardando este registro. Intente nuevamente.");
            if (result is not int code || code < 0)
                throw new InvalidOperationException("No se pudo reservar el registro para esta operación.");
        }
    }
}
