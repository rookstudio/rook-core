using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Re.Abi;

namespace Re.Testing;

/// <summary>The canonical way to write plugin conformance tests: an autonomous stub host that drives plugins through <see cref="IPlugin.Configure"/> → <see cref="IPlugin.ActivateAsync"/> over in-memory services, resolving verdicts like the real broker; does not reference <c>Re.Host</c>, so plugin authors depend only on this SDK package.</summary>
public sealed class TestHostBuilder
{
    private readonly List<(PluginId Id, IPlugin Plugin, TrustLevel Trust)> _plugins = new();
    private readonly InMemoryStore _store = new();
    private readonly InMemoryEvents _events = new();
    private readonly InMemoryJobs _jobs = new();
    private readonly InMemorySecretVault _secrets = new();
    private readonly Dictionary<PluginId, HashSet<PermissionId>> _granted = new();

    /// <summary>Grants a permission for this run; nothing is granted by default, so a refusal is met here rather than on a user's machine.</summary>
    public TestHostBuilder Grant(PluginId id, PermissionId permission)
    {
        if (!_granted.TryGetValue(id, out var set))
            _granted[id] = set = new HashSet<PermissionId>();
        set.Add(permission);
        return this;
    }

    /// <summary>Registers a plugin under an explicit id with a trust tier.</summary>
    public TestHostBuilder AddPlugin(PluginId id, IPlugin plugin, TrustLevel trust)
    {
        _plugins.Add((id, plugin, trust));
        return this;
    }

    /// <summary>Builds and activates the registered plugins, returning the live test host.</summary>
    public async Task<TestHost> BuildAsync(CancellationToken ct = default)
        => await new TestHost(_plugins, _store, _events, _jobs, _secrets, _granted).BuildAsync(ct);
}

/// <summary>An activated host for assertions. Everything a plugin could observe is reachable
/// through this surface.</summary>
public sealed class TestHost
{
    private sealed record PluginRecord(PluginId Id, IPlugin Plugin, TrustLevel Trust, PluginState State);

    /// <summary>A resolved extension-point contributing to the host and activation contexts.</summary>
    internal sealed record ResolvedPoint(ExtensionPointId Id, ExtensionPointPolicy Policy,
        List<Contribution<object?>> Contributions);

    private readonly List<(PluginId Id, IPlugin Plugin, TrustLevel Trust)> _source;
    private readonly Dictionary<PluginId, StubPluginBuilder> _builders = new();
    private readonly Dictionary<PluginId, PluginState> _states = new();
    private readonly Dictionary<PluginId, ServiceProvider> _containers = new();
    private ServiceProvider? _shared;
    private readonly List<ResolvedPoint> _resolved = new();

    // Empty by default: a plugin author must see the refusal in their own test run.
    private readonly Dictionary<PluginId, HashSet<PermissionId>> _granted;
    private readonly InMemoryStore _store;
    private readonly InMemoryEvents _events;
    private readonly InMemoryJobs _jobs;
    private readonly InMemorySecretVault _secrets;
    private (PluginId Id, string Message)? _failed;

    internal TestHost(List<(PluginId Id, IPlugin Plugin, TrustLevel Trust)> source,
        InMemoryStore store, InMemoryEvents events, InMemoryJobs jobs, InMemorySecretVault secrets,
        Dictionary<PluginId, HashSet<PermissionId>>? granted = null)
    {
        _granted = granted ?? new Dictionary<PluginId, HashSet<PermissionId>>();
        _source = source;
        _store = store;
        _events = events;
        _jobs = jobs;
        _secrets = secrets;
        foreach (var (id, _, _) in source)
            _states[id] = PluginState.Discovered;
    }

    /// <summary>Builds every plugin: configure, containers, resolve, activate.</summary>
    internal async Task<TestHost> BuildAsync(CancellationToken ct)
    {
        // One host-wide export collection: an import resolves another plugin's export, the way the
        // real broker shares exports instead of resolving each builder in isolation.
        var exports = new ServiceCollection();

        // Phase 1: configure.
        foreach (var (id, plugin, _) in _source)
        {
            var builder = new StubPluginBuilder(id, exports);
            plugin.Configure(builder);
            _builders[id] = builder;
        }

        _shared = exports.BuildServiceProvider();
        foreach (var (id, _, _) in _source)
        {
            _builders[id].Shared(_shared);
            _containers[id] = _builders[id].Services.BuildServiceProvider();
            _builders[id].ValidateImports();
        }

        // Phase 3: seed declared points so dynamic contributes have a home.
        foreach (var (id, _, _) in _source)
            foreach (var (epId, policy) in _builders[id].Declared)
                if (_resolved.All(r => r.Id != epId))
                    _resolved.Add(new ResolvedPoint(epId, policy, new List<Contribution<object?>>()));

        // Phase 4: route static contributions; verdicts per policy and trust.
        foreach (var (id, _, trust) in _source)
        {
            var builder = _builders[id];
            foreach (var (epId, value, meta) in builder.Static)
            {
                var point = _resolved.FirstOrDefault(r => r.Id == epId);
                if (point is null)
                {
                    builder.Diag.Add(new ContributionStatus(epId, id, ContributionVerdict.UnknownToHost,
                        "no plugin declared this point"));
                    continue;
                }
                if (point.Policy.MinimumTrust > trust)
                {
                    builder.Diag.Add(new ContributionStatus(epId, id, ContributionVerdict.DeniedByTrust,
                        $"trust {trust} below minimum {point.Policy.MinimumTrust}"));
                    continue;
                }
                var resolved = value;
                if (resolved is LazyContribution lazy)
                {
                    try
                    {
                        resolved = lazy.Factory(_containers[id]);
                    }
                    catch (Exception exception)
                    {
                        builder.Diag.Add(new ContributionStatus(epId, id,
                            ContributionVerdict.Misconfigured,
                            $"contribution factory failed: {exception.Message}"));
                        continue;
                    }
                }
                point.Contributions.Add(new Contribution<object?>(resolved, id, meta ?? new ContributionMeta()));
            }
        }

        // Phase 5: order + Cardinality.One conflict resolution.
        foreach (var point in _resolved)
        {
            point.Contributions.Sort((a, b) => point.Policy.Ordering switch
            {
                Ordering.Priority => b.Meta.Priority.CompareTo(a.Meta.Priority),
                _ => 0 // DeclarationOrder: registration order is already list order.
            });
            if (point.Policy.Cardinality != Cardinality.One || point.Contributions.Count <= 1)
                continue;
            if (point.Policy.Conflict == OnConflict.AllHonored)
            {
                for (var i = 1; i < point.Contributions.Count; i++)
                {
                    var loser = point.Contributions[i];
                    _builders[loser.Source].Diag.Add(new ContributionStatus(point.Id, loser.Source,
                        ContributionVerdict.Superseded, "superseded by higher-priority winner"));
                }
                point.Contributions.RemoveRange(1, point.Contributions.Count - 1);
            }
            else // Fail / AskUser (AskUser degrades to Fail without a UI layer)
            {
                foreach (var c in point.Contributions)
                    _builders[c.Source].Diag.Add(new ContributionStatus(point.Id, c.Source,
                        ContributionVerdict.Conflicted, "Cardinality.One conflict under Fail/AskUser"));
                point.Contributions.Clear();
            }
        }

        // Phase 6: activate.
        foreach (var (id, plugin, trust) in _source)
        {
            var ctx = new StubActivationContext(id, trust, _containers[id], _store, _events,
                _jobs, _secrets, _resolved,
                _granted.TryGetValue(id, out var grants) ? grants : new HashSet<PermissionId>());
            try
            {
                await plugin.ActivateAsync(ctx, ct);
                _states[id] = PluginState.Active;
                _builders[id].Diag.AddRange(ctx.AdditionalDiagnostics);
            }
            catch (Exception ex)
            {
                _states[id] = PluginState.Failed;
                _failed = (id, ex.Message);
            }
        }
        return this;
    }

    /// <summary>Starts building a fresh test host — the canonical test seam.</summary>
    public static TestHostBuilder CreateBuilder() => new();

    /// <summary>Whether any plugin failed to activate, and why. Null when all activated.</summary>
    public (PluginId Id, string Message)? Failed => _failed;

    /// <summary>Installed plugins with current state and trust tier.</summary>
    public IReadOnlyList<(PluginId Id, PluginState State, TrustLevel Trust)> Installed
        => _source.Select(x => (x.Id, _states[x.Id], x.Trust)).ToList();

    /// <summary>Resolves a live extension-point view.</summary>
    public IExtensionPoint<TContribution> ExtensionPoint<TContribution>(ExtensionPointId id)
    {
        var point = _resolved.FirstOrDefault(r => r.Id == id);
        return point is null
            ? new EmptyExtensionPoint<TContribution>(id)
            : new StubExtensionPoint<TContribution>(id, point.Contributions);
    }

    /// <summary>A plugin's contribution verdicts.</summary>
    public IReadOnlyList<ContributionStatus> Diagnostics(PluginId id) => _builders[id].Diag;

    /// <summary>A plugin's private container.</summary>
    public IServiceProvider Services(PluginId id) => _containers[id];

    /// <summary>A plugin's current lifecycle state.</summary>
    public PluginState State(PluginId id) => _states[id];

    /// <summary>Deactivates every active plugin.</summary>
    /// <remarks>Every one of them, in order: a helper that stopped at the first would leave the
    /// rest holding whatever they opened, and a test that ends with an undisposed transport or a
    /// live file handle fails somewhere else entirely.</remarks>
    public async Task DeactivateAsync(CancellationToken ct = default)
    {
        foreach (var (id, plugin, _) in _source
            .Where(x => _states[x.Id] == PluginState.Active)
            .ToList())
        {
            _states[id] = PluginState.Disabled;
            await plugin.DeactivateAsync(ct);
        }
    }

    /// <summary>The shared platform event bus.</summary>
    public IEvents Events => _events;
}

/// <summary>A no-op extension point; returned when the id was never declared.</summary>
internal sealed class EmptyExtensionPoint<TContribution> : IExtensionPoint<TContribution>
{
    public EmptyExtensionPoint(ExtensionPointId id) => Id = id;
    public ExtensionPointId Id { get; }
    public IReadOnlyList<Contribution<TContribution>> Contributions => Array.Empty<Contribution<TContribution>>();
    public bool TryGetSingle(out Contribution<TContribution>? only) { only = null; return false; }
}

/// <summary>Live view over the resolved contribution list.</summary>
internal sealed class StubExtensionPoint<TContribution> : IExtensionPoint<TContribution>
{
    private readonly List<Contribution<object?>> _inner;
    public StubExtensionPoint(ExtensionPointId id, List<Contribution<object?>> inner)
    {
        Id = id;
        _inner = inner;
    }
    public ExtensionPointId Id { get; }
    public IReadOnlyList<Contribution<TContribution>> Contributions
        => _inner.Where(c => c.Value is TContribution)
                 .Select(c => new Contribution<TContribution>((TContribution)c.Value!, c.Source, c.Meta))
                 .ToList();
    public bool TryGetSingle(out Contribution<TContribution>? only)
    {
        var list = Contributions;
        if (list.Count == 1) { only = list[0]; return true; }
        only = null;
        return false;
    }
}

/// <summary>IPluginBuilder implementation for the stub host.</summary>
internal sealed class StubPluginBuilder : IPluginBuilder
{
    private readonly IServiceCollection _sharedExports;
    private readonly List<StubImportBase> _imports = new();
    private ServiceProvider? _shared;

    public StubPluginBuilder(PluginId id, IServiceCollection exports)
    {
        Id = id;
        _sharedExports = exports;
    }

    public PluginId Id { get; }

    internal void Shared(ServiceProvider provider) => _shared = provider;

    internal void ValidateImports()
    {
        foreach (var import in _imports)
            if (import.Validate() is { } status)
                Diag.Add(status);
    }

    public List<(ExtensionPointId Id, ExtensionPointPolicy Policy)> Declared { get; } = new();
    public List<(ExtensionPointId Id, object? Value, ContributionMeta? Meta)> Static { get; } = new();
    public List<ContributionStatus> Diag { get; } = new();
    public ServiceCollection Services { get; } = new();
    private readonly Dictionary<CommandId, Type> _commands = new();
    private readonly List<Type> _exports = new();

    public void DefineExtensionPoint<TContribution>(ExtensionPointId id, ExtensionPointPolicy policy)
        => Declared.Add((id, policy));

    public void Contribute<TContribution>(ExtensionPointId id, TContribution contribution, ContributionMeta? meta = null)
        => Static.Add((id, contribution, meta));

    public void Contribute<TContribution>(ExtensionPointId id, Func<IServiceProvider, TContribution> factory, ContributionMeta? meta = null)
        => Static.Add((id, new LazyContribution(provider => factory(provider)), meta));

    public void Export<TService>(Func<IServiceProvider, TService> factory) where TService : class
    {
        _sharedExports.AddSingleton(_ => factory(_shared ?? throw new InvalidOperationException(
            "an export cannot be resolved before the host finishes configuring plugins")));
        // The plugin's own container is what Host.Services(id) exposes and what a fixture resolves
        // an exported contract from; forward it to the one shared instance instead of building a
        // second copy from a separate provider.
        Services.AddSingleton(_ => _shared!.GetRequiredService<TService>());
    }

    public IImport<TService> Import<TService>(ImportPolicy policy = ImportPolicy.Optional) where TService : class
    {
        var import = new StubImport<TService>(Id, policy, () => _shared?.GetService<TService>());
        _imports.Add(import);
        return import;
    }

    public void AddCommand<TCommand, TIn, TOut>() where TCommand : ICommand<TIn, TOut>
    {
        var attr = (typeof(TCommand).GetCustomAttributes(typeof(CommandAttribute), false) is
            [CommandAttribute a, ..] ? a : null)
            ?? throw new InvalidOperationException(
                $"Command type {typeof(TCommand).Name} has no [Command] attribute.");
        _commands[new CommandId(attr.Id)] = typeof(TCommand);
    }

    public IComponentBuilder<TComponent> Component<TComponent>() where TComponent : class
        => new NoopComponentBuilder<TComponent>();
}

internal sealed class NoopComponentBuilder<TComponent> : IComponentBuilder<TComponent> where TComponent : class
{
    public IComponentBuilder<TComponent> Migrate(int from, int to,
        Func<System.Text.Json.Nodes.JsonObject, System.Text.Json.Nodes.JsonObject> migration) => this;
}

internal abstract class StubImportBase
{
    protected StubImportBase(PluginId id, ImportPolicy policy)
    {
        Id = id;
        Policy = policy;
    }

    protected PluginId Id { get; }
    protected ImportPolicy Policy { get; }

    internal ContributionStatus? Validate()
    {
        if (Resolve() is not null)
            return null;
        return Policy == ImportPolicy.Required
            ? new ContributionStatus(new ExtensionPointId("<import>"), Id,
                ContributionVerdict.Misconfigured, $"required import {TypeName} unavailable")
            : new ContributionStatus(new ExtensionPointId("<import>"), Id,
                ContributionVerdict.Superseded, $"optional import {TypeName} unavailable");
    }

    protected abstract object? Resolve();
    protected abstract string TypeName { get; }
}

internal sealed class StubImport<TService>(PluginId id, ImportPolicy policy,
    Func<TService?> resolve) : StubImportBase(id, policy), IImport<TService> where TService : class
{
    public bool IsAvailable => resolve() is not null;
    public TService Value => resolve() ?? throw new InvalidOperationException(
        $"Required import {typeof(TService).Name} is unavailable");
    public bool TryGet(out TService? service) { service = resolve(); return service is not null; }
    protected override object? Resolve() => resolve();
    protected override string TypeName => typeof(TService).Name;
}

/// <summary>A contribution factory that the host invokes after every plugin container exists,
/// matching the real broker instead of exposing the delegate itself as a contribution.</summary>
internal sealed record LazyContribution(Func<IServiceProvider, object?> Factory);

/// <summary>IActivationContext implementation for the stub host.</summary>
internal sealed class StubActivationContext : IActivationContext
{
    private readonly List<TestHost.ResolvedPoint> _points;
    private readonly List<ContributionStatus> _additional = new();
    private readonly InMemoryStore _store;
    private readonly InMemoryEvents _events;
    private readonly InMemoryJobs _jobs;
    private readonly InMemorySecretVault _secrets;
    private readonly HashSet<PermissionId> _granted;

    internal StubActivationContext(PluginId id, TrustLevel trust, ServiceProvider container,
        InMemoryStore store, InMemoryEvents events, InMemoryJobs jobs, InMemorySecretVault secrets,
        List<TestHost.ResolvedPoint> points, HashSet<PermissionId> granted)
    {
        _granted = granted;
        Id = id;
        Trust = trust;
        Services = container;
        _store = store;
        _events = events;
        _jobs = jobs;
        _secrets = secrets;
        _points = points;
    }

    public PluginId Id { get; }
    public string Version { get; } = "0.0.0";
    public TrustLevel Trust { get; }
    public ILogger Log { get; } = NullLogger.Instance;
    public IStore Store => _store;
    public IEvents Events => _events;
    public IJobs Jobs => _jobs;
    // Scoped to this plugin, matching the app broker: a reference another plugin stored is refused.
    public ISecretVault Secrets => new ScopedSecretVault(_secrets, Id);
    public IServiceProvider Services { get; }
    public CancellationToken Lifetime { get; } = CancellationToken.None;

    public IExtensionPoint<TContribution> ExtensionPoint<TContribution>(ExtensionPointId id)
    {
        var point = _points.FirstOrDefault(r => r.Id == id);
        return point is null
            ? new EmptyExtensionPoint<TContribution>(id)
            : new StubExtensionPoint<TContribution>(id, point.Contributions);
    }

    public IDisposable Contribute<TContribution>(ExtensionPointId id, TContribution contribution, ContributionMeta? meta = null)
    {
        var point = _points.FirstOrDefault(r => r.Id == id);
        if (point is null)
        {
            _additional.Add(new ContributionStatus(id, Id, ContributionVerdict.UnknownToHost,
                "no plugin declared this point"));
            return new NoopDisposable();
        }
        var entry = new Contribution<object?>(contribution, Id, meta ?? new ContributionMeta());
        point.Contributions.Add(entry);
        return new RevokeDisposable(point.Contributions, entry);
    }

    // Denied unless granted, matching the real host; a stub that grants everything lets a plugin pass its tests and fail in front of a user.
    public bool HasPermission(PermissionId permission) => _granted.Contains(permission);

    public IReadOnlyList<ContributionStatus> Diagnostics => _additional;

    internal IReadOnlyList<ContributionStatus> AdditionalDiagnostics => _additional;

    private sealed class NoopDisposable : IDisposable
    {
        public void Dispose() { }
    }

    private sealed class RevokeDisposable : IDisposable
    {
        private readonly List<Contribution<object?>> _list;
        private readonly Contribution<object?> _entry;
        public RevokeDisposable(List<Contribution<object?>> list, Contribution<object?> entry)
        {
            _list = list;
            _entry = entry;
        }
        public void Dispose() => _list.Remove(_entry);
    }
}
// This stub-host is intentionally self-contained (no Re.Host reference); its conformance semantics match the app broker.