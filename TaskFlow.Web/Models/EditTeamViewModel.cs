using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Web.Models;

public sealed class EditTeamViewModel
{
<<<<<<< HEAD
    [Required]
    public Guid Id { get; set; }

    public Guid WorkspaceId { get; set; }

=======
    // Set from the route by the controller, never trusted from the form.
    public Guid Id { get; set; }

>>>>>>> other-repo/feature/ai-workspace-builder
    [Required]
    [StringLength(150)]
    [Display(Name = "Team name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }
<<<<<<< HEAD
}
=======
}
>>>>>>> other-repo/feature/ai-workspace-builder
