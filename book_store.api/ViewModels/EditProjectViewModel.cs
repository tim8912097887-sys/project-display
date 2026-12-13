
using System.ComponentModel.DataAnnotations;

namespace book_store.api.ViewModels;

public sealed class EditProjectViewModel : IValidatableObject
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Project name is required.")]
    [StringLength(
        100,
        MinimumLength = 3,
        ErrorMessage = "Project name must be between 3 and 100 characters."
    )]
    [Display(Name = "Project Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Project description is required.")]
    [StringLength(
        250,
        MinimumLength = 10,
        ErrorMessage = "Project description must be between 10 and 250 characters."
    )]
    public string Description { get; set; } = string.Empty;

    [StringLength(
        250,
        ErrorMessage = "Image URL must be 250 characters or fewer."
    )]
    [Url(ErrorMessage = "Image URL must be a valid URL.")]
    [Display(Name = "Image URL")]
    public string? ImageUrl { get; set; }

    [Display(Name = "Categories")]
    public List<Guid> CategoryIds { get; set; } = [];

    public List<CategoryOptionViewModel> AvailableCategories { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CategoryIds.Count == 0)
        {
            yield return new ValidationResult(
                "At least one category is required.",
                [nameof(CategoryIds)]
            );
        }

        if (CategoryIds.Count != CategoryIds.Distinct().Count())
        {
            yield return new ValidationResult(
                "Selected categories contain duplicate values.",
                [nameof(CategoryIds)]
            );
        }

        if (CategoryIds.Any(id => id == Guid.Empty))
        {
            yield return new ValidationResult(
                "Selected categories contain an invalid category.",
                [nameof(CategoryIds)]
            );
        }
    }
}