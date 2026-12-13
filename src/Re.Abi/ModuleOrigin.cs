namespace Re.Abi;

/// <summary>Loader-assigned provenance for a plugin, carried through registration so diagnostics
/// and point ownership name the module rather than the plugin assembly. The loader is the only
/// source: a plugin cannot declare its own origin.</summary>
/// <param name="ModuleId">The manifest id the plugin was loaded from.</param>
/// <param name="ManifestVersion">The manifest version string.</param>
/// <param name="SchemaVersion">The manifest schema version.</param>
/// <param name="GenerationId">The loader generation that admitted the module.</param>
/// <param name="SnapshotPath">The module directory or package snapshot the plugin came from.</param>
/// <param name="Verification">The loader's verification evidence, as a stable token.</param>
public sealed record ModuleOrigin(
    string ModuleId,
    string ManifestVersion,
    int SchemaVersion,
    string GenerationId,
    string? SnapshotPath,
    string Verification);
