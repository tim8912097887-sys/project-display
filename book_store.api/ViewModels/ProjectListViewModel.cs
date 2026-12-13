
namespace book_store.api.ViewModels;

public sealed class ProjectListViewModel
{
    public List<ProjectListItemViewModel> Projects { get; set; } = [];
    public List<CategoryOptionViewModel> AvailableCategories { get; set; } = [];
    public List<Guid> SelectedCategoryIds { get; set; } = [];
    public string? SearchQuery { get; set; }
}