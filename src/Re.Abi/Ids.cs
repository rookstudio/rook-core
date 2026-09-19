namespace Re.Abi;

/// <summary>Identifies a plugin instance: reverse-DNS, lower-case, dots and hyphens only; the value comes from the plugin manifest.</summary>
public readonly record struct PluginId(string Value);

/// <summary>Identifies an extension point: <c>owner/name</c> convention; address-based, never interface-matching.</summary>
public readonly record struct ExtensionPointId(string Value);

/// <summary>Identifies a command.</summary>
public readonly record struct CommandId(string Value);

/// <summary>Address of a stored entity; deliberately opaque to the ABI: the <c>Kind</c>-to-domain bridge lives in a contract package.</summary>
public readonly record struct EntityRef(string Kind, string Id);

/// <summary>Identifies a background job.</summary>
public readonly record struct JobId(string Value);

/// <summary>Opaque handle to a stored secret. The value is never handed to a plugin.</summary>
public readonly record struct SecretRef(string Value);

/// <summary>Identifies a permission, expressed in reverse-DNS.</summary>
public readonly record struct PermissionId(string Value);