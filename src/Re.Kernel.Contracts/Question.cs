namespace Re.Kernel.Contracts;

/// <summary>Identifies one pending question. Outlives the surface that rendered it and the process
/// that asked it: an unanswered question is journalled, so an operation can wait hours for a human
/// without holding a thread or a terminal.</summary>
public readonly record struct QuestionId(string Value);

/// <summary>A typed request for a human decision — and the only channel to a human that contributed
/// code has. A step has no stdin, no console and no window; if it needs an answer it asks here, and
/// any connected surface may render and answer it.
///
/// <para>Carries no text, no default and no deadline: those are described by the payload's schema,
/// so that adding a kind of question is a schema release rather than a change to this type.</para></summary>
/// <param name="Id">This question's identity.</param>
/// <param name="Body">What is being asked, opaque to the kernel; its schema defines the shape of a
/// valid answer, the default, and any deadline.</param>
/// <param name="Blocking">Whether the operation may proceed while this question is unanswered. A
/// non-blocking question lets the plan continue and reports the unanswered question in the
/// outcome.</param>
public sealed record Question(QuestionId Id, Payload Body, bool Blocking);
