namespace Re.Kernel.Contracts;

/// <summary>Schema-tagged opaque bytes: the kernel can route, journal and compare a payload but
/// never interpret it; reading requires the <paramref name="SchemaId"/>'s schema, known only to
/// the contributing package.</summary>
/// <param name="SchemaId">Stable id of the schema describing <paramref name="Bytes"/>, owned by the payload's author.</param>
/// <param name="Bytes">The payload bytes; opaque to the kernel.</param>
public readonly record struct Payload(string SchemaId, ReadOnlyMemory<byte> Bytes);
