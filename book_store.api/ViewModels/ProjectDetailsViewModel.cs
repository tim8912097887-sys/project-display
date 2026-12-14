
namespace book_store.api.ViewModels;

public sealed class ProjectDetailsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public List<CategoryOptionViewModel> Categories { get; set; } = [];

    public bool CanManage { get; set; }
}
