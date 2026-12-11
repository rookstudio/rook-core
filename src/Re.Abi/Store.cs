namespace Re.Abi;

/// <summary>Declares a component: a stateless scheme plus its current version.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ComponentAttribute : Attribute
{
    /// <summary>Declares a component with <paramref name="id"/> at schema version <paramref name="version"/>.</summary>
    public ComponentAttribute(string id, int version)
    {
        Id = id;
        Version = version;
    }

    /// <summary>The component's stable id.</summary>
    public string Id { get; }

    /// <summary>The current version of the component scheme.</summary>
    public int Version { get; }

    /// <summary>Allow an older row to be repaired by re-reading its JSON as the current shape
    /// and writing it back at <see cref="Version"/>. The bytes are never dropped; a payload that
    /// does not deserialize is still quarantined. A successful repair is recorded in
    /// <c>ComponentStore.Repairs</c> for a diagnostic surface.</summary>
    public bool Repair { get; init; }

    /// <summary>Repair without recording a repair entry. The repair still rewrites the row at
    /// <see cref="Version"/>; a shape mismatch is still quarantined.</summary>
    public bool SilentRepair { get; init; }
}

/// <summary>The component store: typed entities addressed by <see cref="EntityRef"/>.</summary>
public interface IStore
{
    /// <summary>Reads <typeparamref name="T"/> at <paramref name="entity"/>, or null if absent or mistyped.</summary>
    Task<T?> GetAsync<T>(EntityRef entity, CancellationToken ct = default) where T : class;

    /// <summary>Stores <paramref name="value"/> at <paramref name="entity"/>.</summary>
    Task SetAsync<T>(EntityRef entity, T value, CancellationToken ct = default) where T : class;

    /// <summary>Deletes <paramref name="entity"/>. True if it existed.</summary>
    Task<bool> DeleteAsync<T>(EntityRef entity, CancellationToken ct = default) where T : class;

    /// <summary>Enumerates all stored entities whose value is <typeparamref name="T"/>.</summary>
    IAsyncEnumerable<(EntityRef Entity, T Value)> QueryAsync<T>(CancellationToken ct = default) where T : class;
}

/// <summary>The outcome of an atomic store mutation. <see cref="Written"/> is the only success;
/// <see cref="AlreadyExists"/> and <see cref="Missing"/> are ordinary races rather than failures,
/// and <see cref="TypeMismatch"/> means the address is occupied by another stored type.</summary>
public enum StoreWriteStatus
{
    /// <summary>The new value was written.</summary>
    Written,

    /// <summary>An insert found an existing address; the existing value was not changed.</summary>
    AlreadyExists,

    /// <summary>An update found no value at the address.</summary>
    Missing,

    /// <summary>The address holds a different stored type; it was not changed.</summary>
    TypeMismatch,
}

/// <summary>The result of an atomic store mutation and the revision the value now carries.</summary>
public sealed record StoreWriteResult<T>(StoreWriteStatus Status, long Revision, T? Value)
    where T : class
{
    /// <summary>True only when the value was written by this mutation.</summary>
    public bool Written => Status == StoreWriteStatus.Written;
}

/// <summary>Optional store capability for cross-process insert-if-absent and read-modify-write.
/// A store may expose this in addition to <see cref="IStore"/>; callers must fall back to their
/// own gate when the capability is absent. Implementations perform the whole mutation inside one
/// database transaction, so two CLI processes cannot lose each other's writes.</summary>
public interface IStoreAtomic
{
    /// <summary>Inserts <paramref name="value"/> only when the address is free.</summary>
    Task<StoreWriteResult<T>> TryAddAsync<T>(
        EntityRef entity,
        T value,
        CancellationToken ct = default) where T : class;

    /// <summary>Reads the current value, applies <paramref name="update"/>, and writes it as one
    /// transaction. The delegate runs while the write lock is held; it must be short and must not
    /// call back into the same store.</summary>
    Task<StoreWriteResult<T>> UpdateAsync<T>(
        EntityRef entity,
        Func<T, T> update,
        CancellationToken ct = default) where T : class;
}
