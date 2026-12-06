using TaskFlow.Data.Enums;

namespace TaskFlow.Services.Tasks.Models;

public class TaskListItem
{
    public Guid BoardColumnId { get; set; }

    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public TaskPriority Priority { get; set; }

    public DateTime? DueDate { get; set; }

    public int Position { get; set; }

    public bool IsCompleted { get; set; }

    public bool IsArchived { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;

    // Whether the current user may edit, archive or delete this task.
    public bool CanEdit { get; set; }

    public int ChecklistDone { get; set; }

    public int ChecklistTotal { get; set; }

    public int SubtaskDone { get; set; }

    public int SubtaskTotal { get; set; }
}