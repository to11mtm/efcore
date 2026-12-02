// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.EntityFrameworkCore.Storage;

/// <inheritdoc />
public class RelationalCommandBuilder : IRelationalCommandBuilder
{
    private readonly List<IRelationalParameter> _parameters = [];
    private readonly IndentedStringBuilder _commandTextBuilder = new();
    private IndentedStringBuilder? _logCommandTextBuilder;

    /// <summary>
    ///     <para>
    ///         Constructs a new <see cref="RelationalCommand" />.
    ///     </para>
    ///     <para>
    ///         This type is typically used by database providers (and other extensions). It is generally
    ///         not used in application code.
    ///     </para>
    /// </summary>
    /// <param name="dependencies">Parameter object containing dependencies for this service.</param>
    public RelationalCommandBuilder(
        RelationalCommandBuilderDependencies dependencies)
        => Dependencies = dependencies;

    /// <summary>
    ///     Relational provider-specific dependencies for this service.
    /// </summary>
    protected virtual RelationalCommandBuilderDependencies Dependencies { get; }

    /// <inheritdoc />
    [Obsolete("Code trying to add parameter should add type mapped parameter using TypeMappingSource directly.")]
    public virtual IRelationalTypeMappingSource TypeMappingSource
        => Dependencies.TypeMappingSource;

    /// <inheritdoc />
    public virtual IRelationalCommand Build()
    {
        var commandText = _commandTextBuilder.ToString();
        var logCommandText = _logCommandTextBuilder?.ToString() ?? commandText;
        return new RelationalCommand(Dependencies, commandText, logCommandText, Parameters);
    }

    /// <summary>
    ///     PROTOTYPE (span CommandText): like <see cref="Build" />, for a command that is executed once and not cached.
    ///     With PROTO_EF_SPAN=1 the command text (and the redacted log text, if any) go into pooled buffers instead of
    ///     strings; the command passes the text to the provider as a span and builds strings only if something reads them.
    /// </summary>
    public virtual IRelationalCommand BuildForSingleUse()
    {
        if (!System.Data.Common.Proto.ProtoSwitches.EfSpanCommandText)
        {
            return Build();
        }

        var commandText = ProtoPooledCommandText.From(_commandTextBuilder);
        var logCommandText = _logCommandTextBuilder is null ? null : ProtoPooledCommandText.From(_logCommandTextBuilder);
        return new RelationalCommand(Dependencies, commandText, logCommandText, Parameters);
    }

    /// <summary>
    ///     Gets the command text.
    /// </summary>
    public override string ToString()
        => _commandTextBuilder.ToString();

    /// <inheritdoc />
    public virtual IReadOnlyList<IRelationalParameter> Parameters
        => _parameters;

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder AddParameter(IRelationalParameter parameter)
    {
        _parameters.Add(parameter);

        return this;
    }

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder RemoveParameterAt(int index)
    {
        _parameters.RemoveAt(index);

        return this;
    }

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder Append(string value, bool sensitive = false)
    {
        InitializeLogCommandTextBuilderIfNeeded(sensitive);
        _commandTextBuilder.Append(value);
        _logCommandTextBuilder?.Append(sensitive ? "?" : value);

        return this;
    }

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder Append(FormattableString value, bool sensitive = false)
    {
        InitializeLogCommandTextBuilderIfNeeded(sensitive);
        _commandTextBuilder.Append(value);
        _logCommandTextBuilder?.Append(sensitive ? $"?" : value);

        return this;
    }

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder AppendLine()
    {
        _commandTextBuilder.AppendLine();
        _logCommandTextBuilder?.AppendLine();

        return this;
    }

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder IncrementIndent()
    {
        _commandTextBuilder.IncrementIndent();
        _logCommandTextBuilder?.IncrementIndent();

        return this;
    }

    /// <inheritdoc />
    public virtual IRelationalCommandBuilder DecrementIndent()
    {
        _commandTextBuilder.DecrementIndent();
        _logCommandTextBuilder?.DecrementIndent();

        return this;
    }

    /// <inheritdoc />
    public virtual int CommandTextLength
        => _commandTextBuilder.Length;

    private void InitializeLogCommandTextBuilderIfNeeded(bool sensitive)
    {
        if (sensitive
            && _logCommandTextBuilder is null
            && !Dependencies.LoggingOptions.IsSensitiveDataLoggingEnabled)
        {
            _logCommandTextBuilder = _commandTextBuilder.Clone();
        }
    }
}
