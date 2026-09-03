namespace Re.Kernel.Contracts;

/// <summary>Identifies one step within a plan. Stable across a re-plan so a journalled intent can
/// be matched to its step after a crash.</summary>
public readonly record struct StepId(string Value);

/// <summary>Whether a step can be taken back. The kernel reads the class — never the recipe — to
/// cut a plan into stages at irreversibility boundaries, so that a stage is the unit of
/// compensation and consent. The recipe itself lives in the step's payload.</summary>
public enum Reversibility
{
    /// <summary>A compensating step exists; the kernel may undo this step within its stage.</summary>
    Compensable,

    /// <summary>Cannot be undone. Forces a stage boundary and requires explicit consent.</summary>
    Irreversible
}

/// <summary>A unit of external effect, as data. The kernel schedules, validates, journals and
/// executes a step without understanding what it does.
///
/// <para>Deliberately does NOT carry cost, preconditions, or a compensation recipe: those are read
/// by the step's own executor, not by the kernel, and belong in <see cref="Body"/> where they can
/// evolve with a schema release instead of being frozen here.</para></summary>
/// <param name="Id">This step's identity within the plan.</param>
/// <param name="Effects">Everything this step touches, declared up front. A step may not touch what
/// it did not declare: the handle it receives covers exactly this set and nothing wider.</param>
/// <param name="Reversibility">Whether the step can be compensated, which is what lets the kernel
/// place stage boundaries before any byte is written.</param>
/// <param name="Interruptible">Whether the step may be abandoned mid-flight without leaving the
/// world unexplainable. A step that says false is only cancelled at its own boundary.</param>
/// <param name="Body">The step's own instructions, opaque to the kernel.</param>
public sealed record StepEnvelope(
    StepId Id,
    IReadOnlyList<Effect> Effects,
    Reversibility Reversibility,
    bool Interruptible,
    Payload Body);
