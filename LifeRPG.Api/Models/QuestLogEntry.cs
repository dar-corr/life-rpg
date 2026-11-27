namespace LifeRPG.Api.Models;

public class QuestLogEntry
{
    public int Id { get; set; }

    public int QuestId { get; set; }
    public Quest Quest { get; set; } = null!;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
