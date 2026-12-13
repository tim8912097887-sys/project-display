
namespace book_store.api.ViewModels;

public sealed class PageHeaderViewModel
{
    public required string Title { get; init; }

    public string? Description { get; init; }

    public string? ActionText { get; init; }

    public string? ActionName { get; init; }

    public string ActionController { get; init; } = "Categories";

    public string ActionButtonClass { get; init; } = "btn btn-primary";
}
