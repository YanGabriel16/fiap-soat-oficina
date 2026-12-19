using Oficina.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Storage;

namespace Oficina.Infra.Data.Context;

public sealed class EfUnitOfWork(OficinaDbContext context) : IUnitOfWork
{
    private IDbContextTransaction? transaction;

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        transaction = await context.Database.BeginTransactionAsync(ct);
    }

    public async Task AddAsync<TEntity>(TEntity entity, CancellationToken ct) where TEntity : class
        => await context.AddAsync(entity, ct);

    public Task SaveChangesAsync(CancellationToken ct)
        => context.SaveChangesAsync(ct);

    public async Task CommitAsync(CancellationToken ct)
    {
        await context.SaveChangesAsync(ct);

        if (transaction is not null)
        {
            await transaction.CommitAsync(ct);
            await transaction.DisposeAsync();
            transaction = null;
        }
    }

    public async Task RollbackAsync(CancellationToken ct)
    {
        if (transaction is null) return;

        await transaction.RollbackAsync(ct);
        await transaction.DisposeAsync();
        transaction = null;
    }
}
