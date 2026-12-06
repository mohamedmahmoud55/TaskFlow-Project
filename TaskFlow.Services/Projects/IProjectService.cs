using TaskFlow.Data.Enums;
using TaskFlow.Services.Projects.Models;

namespace TaskFlow.Services.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectListItem>> GetProjectsAsync(
        Guid teamId,
        Guid? expectedWorkspaceId,
        string userId);

    // Every project the user can open, across all workspaces.
    Task<IReadOnlyList<MyProjectItem>> GetMyProjectsAsync(string userId);

    // Archived projects the user could restore (project Managers and
    // workspace Owners and Admins).
    Task<IReadOnlyList<MyProjectItem>> GetMyArchivedProjectsAsync(string userId);

    Task<ProjectDetails?> GetProjectAsync(
        Guid projectId,
        Guid? expectedTeamId,
        string userId);

    Task<ProjectCreationResult> CreateProjectAsync(
        Guid teamId,
        Guid? expectedWorkspaceId,
        string userId,
        string name,
        string? description);

    // Whether the user may edit, change the status of, or archive the project.
    Task<bool> CanManageProjectAsync(
        Guid projectId,
        string userId);

    Task<ProjectOperationResult> UpdateProjectAsync(
        Guid projectId,
        string userId,
        string name,
        string? description);

    Task<ProjectOperationResult> UpdateProjectStatusAsync(
        Guid projectId,
        string userId,
        ProjectStatus status);

    // Hides the project (with its boards and tasks) from everyone until it
    // is restored.
    Task<ProjectOperationResult> ArchiveProjectAsync(
        Guid projectId,
        string userId);

<<<<<<< HEAD
    Task<ProjectOperationResult> RestoreProjectAsync(
        Guid projectId,
        string userId);
=======

    // True for a Workspace Owner/Admin or an active Project Manager of an
    // unarchived project (ProjectAccess.ManageableBy).
    Task<bool> CanManageProjectAsync(
        Guid projectId,
        string userId);

    // Name, description and dates. Dates are optional; when both are given
    // the end date cannot be before the start date.
    Task<ProjectMemberOperationResult> UpdateProjectAsync(
        Guid projectId,
        string actorUserId,
        string name,
        string? description,
        DateTime? startDate,
        DateTime? endDate);

    Task<ProjectMemberOperationResult> UpdateProjectStatusAsync(
        Guid projectId,
        string actorUserId,
        ProjectStatus status);

    // Archiving never deletes anything: boards, tasks and members stay as
    // they are and simply stop appearing in normal lists.
    Task<ProjectMemberOperationResult> ArchiveProjectAsync(
        Guid projectId,
        string actorUserId);

    Task<ProjectMemberOperationResult> UnarchiveProjectAsync(
        Guid projectId,
        string actorUserId);

    // Archived projects of one team that the user may restore.
    Task<IReadOnlyList<ArchivedProjectItem>> GetArchivedProjectsAsync(
        Guid teamId,
        string userId);
>>>>>>> other-repo/feature/ai-workspace-builder
}

