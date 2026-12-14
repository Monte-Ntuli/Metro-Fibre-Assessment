namespace RecipeOptimiser.Domain.Validation;

/// <summary>Thrown when data breaks one or more domain rules. Carries every error found.</summary>
public sealed class DomainValidationException : Exception
{
    /// <summary>Creates the exception from the errors found.</summary>
    /// <param name="errors">The broken rules.</param>
    public DomainValidationException(IEnumerable<ValidationError> errors)
        : this(errors.ToArray())
    {
    }

    private DomainValidationException(ValidationError[] errors)
        : base(string.Join(Environment.NewLine, errors.Select(e => $"{e.Field}: {e.Message}")))
        => Errors = Array.AsReadOnly(errors);

    /// <summary>Every broken rule.</summary>
    public IReadOnlyList<ValidationError> Errors { get; }
}
