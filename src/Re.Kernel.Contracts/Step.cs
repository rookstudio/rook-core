namespace Re.Kernel.Contracts;

/// <summary>Identifies one step within a plan; stable across a re-plan so a journalled intent
/// matches its step after a crash.</summary>
public readonly record struct StepId(string Value);

/// <summary>Whether a step can be taken back; the kernel reads only this — never the recipe — to
/// cut a plan into stages where a stage is the unit of compensation and consent.</summary>
public enum Reversibility
{
    /// <summary>A compensating step exists; the kernel may undo this step within its stage.</summary>
    Compensable,

    /// <summary>Cannot be undone; forces a stage boundary and requires explicit consent.</summary>
    Irreversible
}

/// <summary>A unit of external effect as data; the kernel schedules, validates, journals and
/// executes a step without understanding it. Carries no cost, preconditions or compensation
/// recipe — those belong in <see cref="Body"/>, read by the step's own executor.</summary>
/// <param name="Id">This step's identity within the plan.</param>
/// <param name="Effects">Everything this step touches, declared up front; the handle it receives covers exactly this set.</param>
/// <param name="Reversibility">What lets the kernel place stage boundaries before any byte is written.</param>
/// <param name="Interruptible">Whether the step may be abandoned mid-flight; if false, only cancelled at its own boundary.</param>
/// <param name="Body">The step's own instructions, opaque to the kernel.</param>
public sealed record StepEnvelope(
    StepId Id,
    IReadOnlyList<Effect> Effects,
    Reversibility Reversibility,
    bool Interruptible,
    Payload Body)
{
    /// <summary>Which declared realm root this step's filesystem targets are relative to; null
    /// means the session's default root. A root id is opaque and caller-supplied - the ecosystem
    /// that declares the writable root names it, and the kernel routes the step there without
    /// parsing a path. It is an init-only member rather than a positional one so a step authored
    /// before roots existed still compiles and journals exactly as it did.</summary>
    public string? Root { get; init; }
}
