using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace Re.Abi;

/// <summary>A plugin. The unit of registration, activation and deactivation.</summary>
public interface IPlugin
{
    /// <summary>Synchronous registration; must be side-effect free, and may run for a disabled plugin before activation.</summary>
    void Configure(IPluginBuilder builder);

    /// <summary>Activation; the plugin may read the store, subscribe to events and contribute dynamically.</summary>
    Task ActivateAsync(IActivationContext context, CancellationToken ct);

    /// <summary>Deactivation; must tear down subscriptions, workers, dynamic contributions and exports.</summary>
    Task DeactivateAsync(CancellationToken ct);
}

/// <summary>A contribution whose visibility follows the owning plugin's activation lifecycle.
/// The host attaches it through <see cref="IActivationContext.Attach"/>: deactivation and a failed
/// activation suspend it, the next successful activation resumes it. The host never disposes it —
/// the owner keeps the handle until the owning module generation unloads. A stale handle (already
/// disposed or replaced) ignores both calls.</summary>
public interface IPluginAttachment : IDisposable
{
    /// <summary>Hides the contribution without discarding it. Idempotent; a stale handle no-ops.</summary>
    void Suspend();

    /// <summary>Restores a suspended contribution. Idempotent; a stale handle no-ops.</summary>
    void Resume();

    /// <summary>Whether the contribution is suspended. False for an active or stale handle.</summary>
    bool IsSuspended { get; }
}

/// <summary>Accumulates what a plugin declares during <see cref="IPlugin.Configure"/>.</summary>
public interface IPluginBuilder
{
    /// <summary>The plugin's identity, seeded by the host before <see cref="IPlugin.Configure"/> runs.</summary>
    PluginId Id { get; }

    /// <summary>Declares a typed extension-point slot with a policy.</summary>
    void DefineExtensionPoint<TContribution>(ExtensionPointId id, ExtensionPointPolicy policy);

    /// <summary>Adds a static contribution value to an extension point.</summary>
    void Contribute<TContribution>(ExtensionPointId id, TContribution contribution,
                                   ContributionMeta? meta = null);

    /// <summary>Adds a lazy static contribution, materialized from the plugin's container.</summary>
    void Contribute<TContribution>(ExtensionPointId id, Func<IServiceProvider, TContribution> factory,
                                   ContributionMeta? meta = null);

    /// <summary>Publishes a service for other plugins to import.</summary>
    void Export<TService>(Func<IServiceProvider, TService> factory) where TService : class;

    /// <summary>Requests a service exported by another plugin (or this plugin's own container).</summary>
    IImport<TService> Import<TService>(ImportPolicy policy = ImportPolicy.Optional) where TService : class;

    /// <summary>Registers a command type; its id comes from <see cref="CommandAttribute"/>.</summary>
    void AddCommand<TCommand, TIn, TOut>() where TCommand : ICommand<TIn, TOut>;

    /// <summary>Declares a component (a store entity with a current version).</summary>
    void Component<TComponent>() where TComponent : class;

    /// <summary>Declares a component with a migration from an older stored JSON shape. The
    /// migration is applied only after a durable intent record; returning null refuses the
    /// migration and leaves the old row quarantined.</summary>
    void Component<TComponent>(Func<JsonObject, JsonObject?> migrate) where TComponent : class;
}

/// <summary>What a plugin sees during activation. No ambient access to the host's DI container.</summary>
public interface IActivationContext
{
    /// <summary>This plugin's identity.</summary>
    PluginId Id { get; }

    /// <summary>Loader-assigned module provenance, or null when the plugin was registered by the
    /// host or a test without a module manifest.</summary>
    ModuleOrigin? Origin => null;

    /// <summary>This plugin assembly's version.</summary>
    string Version { get; }

    /// <summary>Trust tier this plugin was registered under.</summary>
    TrustLevel Trust { get; }

    /// <summary>Logger bound to this plugin.</summary>
    ILogger Log { get; }

    /// <summary>The platform component store.</summary>
    IStore Store { get; }

    /// <summary>The platform typed-event bus.</summary>
    IEvents Events { get; }

    /// <summary>The platform background-job runner.</summary>
    IJobs Jobs { get; }

    /// <summary>The platform secret vault for this plugin's own secrets.</summary>
    ISecretVault Secrets { get; }

    /// <summary>This plugin's private container.</summary>
    IServiceProvider Services { get; }

    /// <summary>Cancelled when this plugin is being deactivated.</summary>
    CancellationToken Lifetime { get; }

    /// <summary>Resolves a live view of an extension point.</summary>
    IExtensionPoint<TContribution> ExtensionPoint<TContribution>(ExtensionPointId id);

    /// <summary>Resolves a live view when the point exists, without treating absence as an
    /// exception. A consumer that needs an optional owner uses this during activation.</summary>
    bool TryExtensionPoint<TContribution>(
        ExtensionPointId id, [NotNullWhen(true)] out IExtensionPoint<TContribution>? point)
    {
        point = null;
        return false;
    }

    /// <summary>Dynamic contribution; the returned handle revokes it when disposed.</summary>
    IDisposable Contribute<TContribution>(ExtensionPointId id, TContribution contribution,
                                          ContributionMeta? meta = null);

    /// <summary>Attaches a contribution handle to this plugin's activation lifecycle. The host
    /// suspends it when the plugin deactivates or fails activation and resumes it on the next
    /// successful activation; disposal remains with the owner (for example a module generation
    /// unload). Attaching when the plugin is not activating or active suspends the handle unless
    /// another attached plugin still keeps it live. A host that does not track attachments ignores
    /// the call; the real broker and the conformance test host implement it.</summary>
    void Attach(IPluginAttachment attachment)
    {
    }

    /// <summary>Whether this plugin holds <paramref name="permission"/>. Advisory in v1.</summary>
    bool HasPermission(PermissionId permission);

    /// <summary>Verdicts for this plugin's contributions; basis for <c>rl plugin list</c> and
    /// <c>rl doctor</c>.</summary>
    IReadOnlyList<ContributionStatus> Diagnostics { get; }
}

/// <summary>Lifecycle state of a plugin.</summary>
public enum PluginState
{
    /// <summary>Metadata present, not yet resolved.</summary>
    Discovered,

    /// <summary>Resolved: abi/contracts/imports satisfied.</summary>
    Resolved,

    /// <summary><see cref="IPlugin.ActivateAsync"/> in flight.</summary>
    Activating,

    /// <summary>Active and contributing.</summary>
    Active,

    /// <summary>Failed to resolve or activate.</summary>
    Failed,

    /// <summary>Deliberately disabled (and deactivated).</summary>
    Disabled,

    /// <summary>Quarantined (e.g. contract range left behind).</summary>
    Quarantined
}