namespace EShopService.Models;

public abstract class BaseModel
{
    public int Id { get; set; }
    public bool Deleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}