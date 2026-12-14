
namespace book_store.api.Models;

public class Project
{
   public Guid Id { get; set; } = Guid.NewGuid();
   public string Name { get; set; } = string.Empty;
   public string Description { get; set; } = string.Empty;

   public string? ImageUrl { get; set; }

   public string OwnerId { get; set; } = string.Empty;
}
