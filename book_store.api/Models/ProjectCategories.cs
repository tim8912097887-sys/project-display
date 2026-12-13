
namespace book_store.api.Models;

public class ProjectCategories
{
   public Guid Id { get; set; } = Guid.NewGuid();
   public Guid ProjectId { get; set; }
   public Guid CategoryId { get; set; }
}
