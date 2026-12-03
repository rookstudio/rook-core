using System.Runtime.CompilerServices;
using Re.Abi;

namespace Re.Testing;

/// <summary>In-memory <see cref="IStore"/> backed by a dictionary keyed by <see cref="EntityRef"/>.
/// Reads cast to the requested type; a stored value of a different type reads as null. Mutations
/// share one lock so the atomic insert/update methods are safe inside one process.</summary>
public sealed class InMemoryStore : IStore, IStoreAtomic
{
    private readonly object _gate = new();
    private readonly Dictionary<EntityRef, object> _values = new();
    private readonly Dictionary<EntityRef, long> _revisions = new();

    /// <summary>Reads <typeparamref name="T"/> at <paramref name="entity"/>; null when absent or
    /// of a different stored type.</summary>
    public Task<T?> GetAsync<T>(EntityRef entity, CancellationToken ct = default) where T : class
    {
        lock (_gate)
        {
            return Task.FromResult(
                _values.TryGetValue(entity, out var value) && value is T typed ? typed : null);
        }
    }

    /// <summary>Stores <paramref name="value"/> at <paramref name="entity"/>.</summary>
    public Task SetAsync<T>(EntityRef entity, T value, CancellationToken ct = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(value);
        lock (_gate)
        {
            _values[entity] = value;
            _revisions[entity] = _revisions.TryGetValue(entity, out var revision) ? revision + 1 : 1;
        }

        return Task.CompletedTask;
    }

    /// <summary>Deletes <paramref name="entity"/>; true if it existed.</summary>
    public Task<bool> DeleteAsync<T>(EntityRef entity, CancellationToken ct = default) where T : class
    {
        lock (_gate)
        {
            _revisions.Remove(entity);
            return Task.FromResult(_values.Remove(entity));
        }
    }

    /// <inheritdoc />
    public Task<StoreWriteResult<T>> TryAddAsync<T>(
        EntityRef entity,
        T value,
        CancellationToken ct = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(value);
        lock (_gate)
        {
            if (_values.ContainsKey(entity))
                return Task.FromResult(new StoreWriteResult<T>(StoreWriteStatus.AlreadyExists, 0, null));

            _values[entity] = value;
            _revisions[entity] = 1;
            return Task.FromResult(new StoreWriteResult<T>(StoreWriteStatus.Written, 1, value));
        }
    }

    /// <inheritdoc />
    public Task<StoreWriteResult<T>> UpdateAsync<T>(
        EntityRef entity,
        Func<T, T> update,
        CancellationToken ct = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(update);
        lock (_gate)
        {
            if (!_values.TryGetValue(entity, out var value))
                return Task.FromResult(new StoreWriteResult<T>(StoreWriteStatus.Missing, 0, null));
            if (value is not T current)
                return Task.FromResult(
                    new StoreWriteResult<T>(StoreWriteStatus.TypeMismatch, 0, null));

            var next = update(current);
            ArgumentNullException.ThrowIfNull(next);
            _values[entity] = next;
            var revision = _revisions.TryGetValue(entity, out var previous) ? previous + 1 : 1;
            _revisions[entity] = revision;
            return Task.FromResult(new StoreWriteResult<T>(StoreWriteStatus.Written, revision, next));
        }
    }

    /// <summary>Enumerates every stored entity whose value is <typeparamref name="T"/>.</summary>
    public async IAsyncEnumerable<(EntityRef Entity, T Value)> QueryAsync<T>(
        [EnumeratorCancellation] CancellationToken ct = default) where T : class
    {
        (EntityRef Entity, T Value)[] rows;
        lock (_gate)
        {
            rows = _values
                .Where(pair => pair.Value is T)
                .Select(pair => (pair.Key, (T)pair.Value))
                .ToArray();
        }

        foreach (var row in rows)
        {
            ct.ThrowIfCancellationRequested();
            yield return row;
        }

        await Task.CompletedTask;
    }
}