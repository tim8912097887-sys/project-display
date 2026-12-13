
namespace book_store.api.ViewModels;

public sealed class NotFoundPageViewModel
{
    public required string Domain { get; init; }

    public string? ActionName { get; init; }

    public string ActionController { get; init; } = "Categories";

}
