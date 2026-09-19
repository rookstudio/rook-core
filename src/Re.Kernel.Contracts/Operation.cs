namespace Re.Kernel.Contracts;

/// <summary>Identifies a long-running operation: an addressable object that outlives the surface
/// and the process that started it.</summary>
public readonly record struct OperationId(string Value);
