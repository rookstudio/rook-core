namespace Re.Contracts.Commands;

/// <summary>A live source of command declarations and their execution. Unlike a plugin's
/// compile-time command list, a source is queried when the surface is built, so an extension can
/// expose a command for each item it currently owns without regenerating a module.
/// <para>The host admits each declaration through the same route and descriptor validation as a
/// static command. A source is trusted module code, not a sandbox; it must still validate its own
/// input and refuse effects without the caller's consent.</para></summary>
public interface IDynamicCommandSource
{
    /// <summary>Stable source identity used in diagnostics and completion provider keys. It is not
    /// a command name and carries no routing authority.</summary>
    string Id { get; }

    /// <summary>The command-id namespace this source declares, for example <c>dyn.test</c> or
    /// <c>recipe</c>. The host refuses declarations outside this root. Declaring a root does not
    /// prove ownership. Defaults to <see cref="Id"/>.</summary>
    string CommandRoot => Id;

    /// <summary>Returns the commands the source currently owns. A malformed declaration is the
    /// source's error: the host refuses that command, not the whole source, when it can.</summary>
    ValueTask<IReadOnlyList<CommandDeclaration>> GetCommandsAsync(
        CancellationToken ct = default);

    /// <summary>Executes one admitted command with the values the command line parsed. The command
    /// id is the declaration id, so a source can keep a dictionary of handlers.</summary>
    ValueTask<object?> ExecuteAsync(
        DynamicCommandInvocation invocation, CancellationToken ct = default);

    /// <summary>Returns completions for one parameter of one admitted command. An unknown command
    /// or parameter returns an empty list; it is a keypress, not a place to raise.</summary>
    ValueTask<IReadOnlyList<CompletionCandidate>> CompleteAsync(
        DynamicCompletionRequest request, CancellationToken ct = default);
}

/// <summary>One execution request for a dynamic command.</summary>
/// <param name="CommandId">The admitted declaration's id, verbatim.</param>
/// <param name="Values">Parsed values keyed by wire name. Flags arrive as <see cref="bool"/>,
/// integer options as <see cref="int"/>, GUIDs as <see cref="Guid"/>; enums and domain ids stay
/// strings because the source owns their meaning. A missing optional value is absent.</param>
/// <param name="RawTokens">The unparsed tail after <c>--</c>, when the command declares it.</param>
/// <param name="MachineReadable">True when the surface owns stdout for a JSON envelope.</param>
public sealed record DynamicCommandInvocation(
    string CommandId,
    IReadOnlyDictionary<string, object?> Values,
    IReadOnlyList<string> RawTokens,
    bool MachineReadable);

/// <summary>One completion request for a dynamic command parameter.</summary>
public sealed record DynamicCompletionRequest(
    string CommandId,
    string ParameterName,
    CompletionRequest Request);

/// <summary>The host-seeded, module-filled set of live command sources. A registry (rather than a
/// single replaceable service) lets a module reload add its new source without trying to replace a
/// host-sealed key, and lets several extensions contribute commands in one surface.</summary>
public sealed class DynamicCommandSourceRegistry
{
    private readonly Lock _gate = new();
    private readonly List<(string Id, IDynamicCommandSource Source)> _sources = [];

    /// <summary>The sources currently registered, in registration order. The snapshot is safe to
    /// enumerate while another thread adds or removes.</summary>
    public IReadOnlyList<IDynamicCommandSource> Sources
    {
        get
        {
            lock (_gate)
                return _sources.Select(entry => entry.Source).ToArray();
        }
    }

    /// <summary>Registers a source once. A different source with the same id is refused;
    /// the owner must remove the previous registration before replacing it.</summary>
    public void Add(IDynamicCommandSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = source.Id;
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("A dynamic command source needs an id.", nameof(source));
        lock (_gate)
        {
            if (_sources.Any(entry => ReferenceEquals(entry.Source, source)))
                return;
            if (_sources.Any(entry => string.Equals(entry.Id, id, StringComparison.Ordinal)))
                throw new InvalidOperationException($"A dynamic command source with id '{id}' is already registered.");
            _sources.Add((id, source));
        }
    }

    /// <summary>Removes a source by reference identity.</summary>
    public bool Remove(IDynamicCommandSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        lock (_gate)
            return _sources.RemoveAll(entry => ReferenceEquals(entry.Source, source)) > 0;
    }
}
