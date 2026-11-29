namespace SmartTextExpander.Core.Models;

public sealed class Group
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#2F80ED";
    public string Icon { get; set; } = "folder";
}

public sealed class Snippet
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Abbreviation { get; set; } = "";
    public string Content { get; set; } = "";
    public string Description { get; set; } = "";
    public long? GroupId { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsFavorite { get; set; }
    public bool AutoExpand { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int UseCount { get; set; }
    public DateTime? LastUsedAt { get; set; }
}
