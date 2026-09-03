using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Re.Abi;

namespace Re.Testing;

/// <summary>The canonical way to write plugin conformance tests. Autonomous stub-host: drives a set
/// of plugins through <see cref="IPlugin.Configure"/> → <see cref="IPlugin.ActivateAsync"/> over
/// in-memory platform services, resolving contribution verdicts like the real broker. Does NOT
/// reference the app's <c>Re.Host</c> — plugin authors depend only on this SDK package.
/// <c>CreateBuilder()</c> → <c>AddPlugin(...)</c> → <c>BuildAsync()</c> → assert.</summary>
public sealed class TestHostBuilder
{
    private readonly List<(PluginId Id, IPlugin Plugin, TrustLevel Trust)> _plugins = new();
    private readonly InMemoryStore _store = new();
    private readonly InMemoryEvents _events = new();
    private readonly InMemoryJobs _jobs = new();
    private readonly InMemorySecretVault _secrets = new();
    private readonly Dictionary<PluginId, HashSet<PermissionId>> _granted = new();

    /// <summary>Grants a permission for this run. Nothing is granted by default: a conformance stub
    /// that says yes to everything teaches a plugin author that the question is decoration, and the
    /// refusal is then met for the first time on a user's machine.</summary>
    /// <param name="id">The plugin to grant to.</param>
    /// <param name="permission">The permission to grant.</param>
    /// <returns>This builder, for chaining.</returns>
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
    private readonly List<ResolvedPoint> _resolved = new();

    // Permissions a test chose to grant. Empty by default, because a plugin author must SEE the
    // refusal in their own test run rather than meet it for the first time on a user's machine.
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
        // Phase 1: Configure (registration).
        foreach (var (id, plugin, _) in _source)
        {
            var builder = new StubPluginBuilder(id);
            plugin.Configure(builder);
            _builders[id] = builder;
        }

        // Phase 2: per-plugin containers.
        foreach (var (id, _, _) in _source)
            _containers[id] = _builders[id].Services.BuildServiceProvider();

        // Phase 3: seed declared points so dynamic contributes have a home.
        foreach (var (id, _, _) in _source)
            foreach (var (epId, policy) in _builders[id].Declared)
                if (_resolved.All(r => r.Id != epId))
                    _resolved.Add(new ResolvedPoint(epId, policy, new List<Contribution<object?>>()));

        // Phase 4: route static contributions, assign verdicts per policy and trust.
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
                point.Contributions.Add(new Contribution<object?>(value, id, meta ?? new ContributionMeta()));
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
    public Task DeactivateAsync(CancellationToken ct = default)
    {
        foreach (var (id, plugin, _) in _source.Where(x => _states[x.Id] == PluginState.Active))
        {
            _states[id] = PluginState.Disabled;
            return plugin.DeactivateAsync(ct);
        }
        return Task.CompletedTask;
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
    public StubPluginBuilder(PluginId id) => Id = id;

    public PluginId Id { get; }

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
        => Static.Add((id, (object?)factory, meta));

    public void Export<TService>(Func<IServiceProvider, TService> factory) where TService : class
    {
        _exports.Add(typeof(TService));
        Services.AddSingleton(_ => factory(Services.BuildServiceProvider()));
    }

    public IImport<TService> Import<TService>(ImportPolicy policy = ImportPolicy.Optional) where TService : class
    {
        var provider = Services.BuildServiceProvider();
        var value = provider.GetService<TService>();
        var available = value is not null;
        if (policy == ImportPolicy.Required && !available)
            Diag.Add(new ContributionStatus(new ExtensionPointId("<import>"), Id,
                ContributionVerdict.Misconfigured, $"required import {typeof(TService).Name} unavailable"));
        else if (!available)
            Diag.Add(new ContributionStatus(new ExtensionPointId("<import>"), Id,
                ContributionVerdict.Superseded, $"optional import {typeof(TService).Name} unavailable"));
        return new StubImport<TService>(available, value);
    }

    public void AddCommand<TCommand, TIn, TOut>() where TCommand : ICommand<TIn, TOut>
    {
        var attr = typeof(TCommand).GetCustomAttributes(typeof(CommandAttribute), false) is
            [CommandAttribute a, ..] ? a : null;
        if (attr is not null)
            _commands[new CommandId(attr.Id)] = typeof(TCommand);
    }

    public void AddService<TService, TImplementation>() where TImplementation : class, TService
        => Services.AddSingleton(typeof(TService), typeof(TImplementation));

    public IComponentBuilder<TComponent> Component<TComponent>() where TComponent : class
        => new NoopComponentBuilder<TComponent>();
}

internal sealed class NoopComponentBuilder<TComponent> : IComponentBuilder<TComponent> where TComponent : class
{
    public IComponentBuilder<TComponent> Migrate(int from, int to,
        Func<System.Text.Json.Nodes.JsonObject, System.Text.Json.Nodes.JsonObject> migration) => this;
}

internal sealed class StubImport<TService> : IImport<TService> where TService : class
{
    private readonly TService? _value;
    public StubImport(bool available, TService? value) { IsAvailable = available; _value = value; }
    public bool IsAvailable { get; }
    public TService Value => _value ?? throw new InvalidOperationException(
        $"Required import {typeof(TService).Name} is unavailable");
    public bool TryGet(out TService? service) { service = _value; return IsAvailable; }
}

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

    // Denied unless granted, matching the real host: a conformance stub that grants everything would
    // let a plugin pass its tests and then fail in front of a user.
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
// NOTE: this stub-host is intentionally self-contained and does not reference Re.Host. Its
// conformance semantics (contributions resolve per policy and trust) match the app broker.