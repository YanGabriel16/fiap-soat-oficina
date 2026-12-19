namespace Oficina.Application.Abstractions;

public interface IUnitOfWork
{
    Task BeginTransactionAsync(CancellationToken ct);
    Task AddAsync<TEntity>(TEntity entity, CancellationToken ct) where TEntity : class;
    Task SaveChangesAsync(CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
    Task RollbackAsync(CancellationToken ct);
}
