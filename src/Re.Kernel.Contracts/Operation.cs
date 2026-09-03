namespace Re.Kernel.Contracts;

/// <summary>Identifies a long-running operation. An operation is an addressable object that
/// outlives the surface that started it and the process that ran it: started over SSH, watched from
/// a GUI, resumed after a reboot. This id is what makes that possible, which is why it is a type
/// and not a call-stack frame.</summary>
public readonly record struct OperationId(string Value);
