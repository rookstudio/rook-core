namespace Re.Kernel.Contracts;

/// <summary>Identifies one pending question; unanswered questions are journalled so an operation
/// can wait for a human without holding a thread or terminal.</summary>
public readonly record struct QuestionId(string Value);

/// <summary>A typed request for a human decision and the only channel to a human that contributed
/// code has. Carries no text, default or deadline — those live in the payload's schema, so a new
/// kind of question is a schema release, not a change to this type.</summary>
/// <param name="Id">This question's identity.</param>
/// <param name="Body">What is being asked, opaque to the kernel; its schema defines a valid answer, the default and any deadline.</param>
/// <param name="Blocking">Whether the operation may proceed while unanswered; non-blocking questions are reported in the outcome.</param>
public sealed record Question(QuestionId Id, Payload Body, bool Blocking);
