using Re.Abi;

namespace Re.Contracts.Commands;

/// <summary>Declares a property as a positional argument; <see cref="Position"/> 0 with no
/// explicitly-positioned sibling means declaration order, assigned by the builder.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ArgumentAttribute : Attribute
{
    /// <summary>Declares a positional argument with a wire name.</summary>
    /// <param name="name">The wire name, kebab-case.</param>
    /// <param name="position">Zero-based argument index; 0 default means declaration order.</param>
    /// <param name="required">Whether the argument is mandatory.</param>
    /// <param name="help">Help text for surfaces.</param>
    public ArgumentAttribute(string name, int position = 0, bool required = true, string? help = null)
    {
        Name = name;
        Position = position;
        Required = required;
        Help = help;
    }

    /// <summary>The wire name (kebab-case).</summary>
    public string Name { get; }

    /// <summary>Zero-based argument index; <c>0</c> default means declaration order.</summary>
    public int Position { get; init; }

    /// <summary>Whether the argument is mandatory.</summary>
    public bool Required { get; }

    /// <summary>Help text for surfaces.</summary>
    public string? Help { get; }

    /// <summary>Neutral form control; defaults to text.</summary>
    public ParamControl Control { get; init; } = ParamControl.Text;
}

/// <summary>Declares a property as a named option taking a value (<c>--name value</c>).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class OptionAttribute : Attribute
{
    /// <summary>Declares a value-taking option.</summary>
    /// <param name="name">The long name including dashes.</param>
    /// <param name="shortName">The short alias including dash, or null.</param>
    /// <param name="required">Whether the option is mandatory.</param>
    /// <param name="help">Help text for surfaces.</param>
    public OptionAttribute(string name, string? shortName = null, bool required = false, string? help = null)
    {
        LongName = name;
        ShortName = shortName;
        Required = required;
        Help = help;
    }

    /// <summary>The long name including dashes.</summary>
    public string LongName { get; }

    /// <summary>The short alias including dash.</summary>
    public string? ShortName { get; }

    /// <summary>Whether the option is mandatory.</summary>
    public bool Required { get; }

    /// <summary>Help text for surfaces.</summary>
    public string? Help { get; }

    /// <summary>The effect this option authorizes, for a surface's warning. It does not enforce
    /// anything; the command still refuses without the option.</summary>
    public ParamEffect Effect { get; init; } = ParamEffect.None;

    /// <summary>Wire names of other options/flags this option requires. Surface metadata only;
    /// the command still enforces its own preconditions.</summary>
    public string[]? Requires { get; init; }

    /// <summary>Neutral form control; defaults to text.</summary>
    public ParamControl Control { get; init; } = ParamControl.Text;
}

/// <summary>Declares a boolean property as a named switch (<c>--force</c>), no value.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FlagAttribute : Attribute
{
    /// <summary>Declares a boolean switch.</summary>
    /// <param name="name">The long name including dashes.</param>
    /// <param name="shortName">The short alias including dash, or null.</param>
    /// <param name="help">Help text for surfaces.</param>
    public FlagAttribute(string name, string? shortName = null, string? help = null)
    {
        LongName = name;
        ShortName = shortName;
        Help = help;
    }

    /// <summary>The long name including dashes.</summary>
    public string LongName { get; }

    /// <summary>The short alias including dash.</summary>
    public string? ShortName { get; }

    /// <summary>Help text for surfaces.</summary>
    public string? Help { get; }

    /// <summary>The effect this flag authorizes, for a surface's warning. It does not enforce
    /// anything; the command still refuses without the flag.</summary>
    public ParamEffect Effect { get; init; } = ParamEffect.None;

    /// <summary>Wire names of other options/flags this flag requires. Surface metadata only; the
    /// command still enforces its own preconditions.</summary>
    public string[]? Requires { get; init; }

    /// <summary>Neutral form control; defaults to text.</summary>
    public ParamControl Control { get; init; } = ParamControl.Text;
}

/// <summary>Declares that the property's value can be completed by an <see cref="ICompletionSource"/>.
/// The per-command <see cref="Config"/> is not JSON-serializable, so it stays in the host's command
/// registry and out of the declaration.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class CompleterAttribute : Attribute
{
    /// <summary>Declares the completion provider for the property.</summary>
    /// <param name="completerType">A type implementing <see cref="ICompletionSource"/>.</param>
    public CompleterAttribute(Type completerType)
    {
        CompleterType = completerType;
    }

    /// <summary>The completion provider type; must implement <see cref="ICompletionSource"/>.</summary>
    public Type CompleterType { get; }

    /// <summary>Per-command configuration handed to the provider in
    /// <see cref="CompletionRequest.Config"/>; not part of the JSON-serializable declaration.</summary>
    public object? Config { get; set; }

    /// <summary>Wire names of sibling parameters whose already-bound values the provider needs.</summary>
    public string[]? Dependencies { get; set; }
}