namespace Ragnar.Domain.Validation;

/// <summary>Initializes validation rules for embedding connectivity and constraints.</summary>
public class EmbeddingOptionsValidator : AbstractValidator<EmbeddingOptions>
{
    public EmbeddingOptionsValidator()
    {
        RuleFor(x => x.BatchSize).NotEmpty();
    }
}
