namespace Re.Kernel.Contracts;

/// <summary>Schema-tagged opaque bytes: the one carrier for everything the kernel transports but
/// must never interpret. Makes the "kernel does not parse payloads" invariant visible in the type
/// system — the kernel can route, journal and compare a payload, but the only way to read it is to
/// know its <paramref name="SchemaId"/>, which only the contributing package does.</summary>
/// <param name="SchemaId">Stable id of the schema describing <paramref name="Bytes"/>, owned by the
/// package that authored the payload (e.g. <c>eco:acme/profile.state@1</c>).</param>
/// <param name="Bytes">The payload itself. Opaque to the kernel.</param>
public readonly record struct Payload(string SchemaId, ReadOnlyMemory<byte> Bytes);
