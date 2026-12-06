
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;
using TaskFlow.Data.Enums;
using TaskFlow.Services.Projects.Models;

namespace TaskFlow.Services.Projects;

public sealed class ProjectService : IProjectService
{
    private readonly ApplicationDbContext _dbContext;

    public ProjectService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ProjectListItem>> GetProjectsAsync(
        Guid teamId,
        Guid? expectedWorkspaceId,
        string userId)
    {
        if (teamId == Guid.Empty || string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<ProjectListItem>();
        }

        var workspaceAccess = _dbContext.WorkspaceMembers
            .Where(member =>
                member.UserId == userId &&
                member.IsActive &&
                !member.Workspace.IsArchived &&
                (member.Role == WorkspaceRole.Owner ||
                 member.Role == WorkspaceRole.Admin));

        var projectAccess = _dbContext.ProjectMembers
            .Where(member =>
                member.UserId == userId &&
                member.IsActive &&
                !member.Project.IsArchived &&
                !member.Project.Team.IsArchived &&
                !member.Project.Team.Workspace.IsArchived);

        var query = _dbContext.Projects
            .AsNoTracking()
            .Where(project =>
                project.TeamId == teamId &&
                !project.IsArchived &&
                !project.Team.IsArchived &&
                !project.Team.Workspace.IsArchived);

        if (expectedWorkspaceId.HasValue)
        {
            query = query.Where(project =>
                project.Team.WorkspaceId == expectedWorkspaceId.Value);
        }

        return await query
            .Where(project =>
                workspaceAccess.Any(member =>
                    member.WorkspaceId == project.Team.WorkspaceId) ||
                projectAccess.Any(member =>
                    member.ProjectId == project.Id))
            .OrderBy(project => project.Name)
            .Select(project => new ProjectListItem(
                project.Id,
                project.TeamId,
                project.Team.WorkspaceId,
                project.Name,
                project.Description,
                project.Status,
                project.Members
                    .Where(member =>
                        member.UserId == userId && member.IsActive)
                    .Select(member => (ProjectRole?)member.Role)
                    .FirstOrDefault()))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<MyProjectItem>> GetMyProjectsAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<MyProjectItem>();
        }

        return await ToMyProjectItemsAsync(
            _dbContext.Projects.ReadableBy(userId),
            userId);
    }

    public async Task<IReadOnlyList<MyProjectItem>> GetMyArchivedProjectsAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<MyProjectItem>();
        }

        return await ToMyProjectItemsAsync(
            _dbContext.Projects.RestorableBy(userId),
            userId);
    }

    private static async Task<IReadOnlyList<MyProjectItem>> ToMyProjectItemsAsync(
        IQueryable<Project> projects,
        string userId)
    {
        return await projects
            .AsNoTracking()
            .OrderBy(project => project.Team.Workspace.Name)
            .ThenBy(project => project.Team.Name)
            .ThenBy(project => project.Name)
            .Select(project => new MyProjectItem(
                project.Id,
                project.Name,
                project.Status,
                project.TeamId,
                project.Team.Name,
                project.Team.WorkspaceId,
                project.Team.Workspace.Name,
                project.Members
                    .Where(member =>
                        member.UserId == userId && member.IsActive)
                    .Select(member => (ProjectRole?)member.Role)
                    .FirstOrDefault()))
            .ToListAsync();
    }

    public async Task<ProjectDetails?> GetProjectAsync(
        Guid projectId,
        Guid? expectedTeamId,
        string userId)
    {
        if (projectId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var query = _dbContext.Projects
            .AsNoTracking()
            .Where(project =>
                project.Id == projectId &&
                !project.IsArchived &&
                !project.Team.IsArchived &&
                !project.Team.Workspace.IsArchived);

        if (expectedTeamId.HasValue)
        {
            query = query.Where(project =>
                project.TeamId == expectedTeamId.Value);
        }

        return await query
            .Where(project =>
                project.Team.Workspace.Members.Any(member =>
                    member.UserId == userId &&
                    member.IsActive &&
                    (member.Role == WorkspaceRole.Owner ||
                     member.Role == WorkspaceRole.Admin)) ||
                project.Members.Any(member =>
                    member.UserId == userId &&
                    member.IsActive))
            .Select(project => new ProjectDetails(
                project.Id,
                project.TeamId,
                project.Team.WorkspaceId,
                project.Team.Workspace.Name,
                project.Team.Name,
                project.Name,
                project.Description,
                project.Status,
                project.Members
                    .Where(member =>
                        member.UserId == userId && member.IsActive)
                    .Select(member => (ProjectRole?)member.Role)
                    .FirstOrDefault()))
            .SingleOrDefaultAsync();
    }

    public async Task<ProjectCreationResult> CreateProjectAsync(
        Guid teamId,
        Guid? expectedWorkspaceId,
        string userId,
        string name,
        string? description)
    {
        if (teamId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return ProjectCreationResult.Failure(
                "A valid team and authenticated user are required.");
        }

        var validationError = ValidateProjectInput(
            name,
            description,
            out var trimmedName,
            out var normalizedDescription);

        if (validationError is not null)
        {
            return ProjectCreationResult.Failure(validationError);
        }

        var teamQuery = _dbContext.Teams
            .Where(team =>
                team.Id == teamId &&
                !team.IsArchived &&
                !team.Workspace.IsArchived);

        if (expectedWorkspaceId.HasValue)
        {
            teamQuery = teamQuery.Where(team =>
                team.WorkspaceId == expectedWorkspaceId.Value);
        }

        var team = await teamQuery.SingleOrDefaultAsync();

        if (team is null)
        {
            return ProjectCreationResult.Failure(
                "The requested team could not be found.");
        }

        var canCreate = await _dbContext.WorkspaceMembers
            .AnyAsync(member =>
                member.WorkspaceId == team.WorkspaceId &&
                member.UserId == userId &&
                member.IsActive &&
                !member.Workspace.IsArchived &&
                (member.Role == WorkspaceRole.Owner ||
                 member.Role == WorkspaceRole.Admin));

        if (!canCreate)
        {
            canCreate = await _dbContext.TeamMembers
                .AnyAsync(member =>
                    member.TeamId == team.Id &&
                    member.UserId == userId &&
                    member.IsActive &&
                    member.Role == TeamRole.Lead &&
                    !member.Team.IsArchived &&
                    !member.Team.Workspace.IsArchived);
        }

        if (!canCreate)
        {
            return ProjectCreationResult.Failure(
                "You do not have permission to create projects in this team.");
        }

        var project = new Project
        {
            TeamId = team.Id,
            Name = trimmedName,
            Description = normalizedDescription,
            Status = ProjectStatus.Planned,
            CreatedAt = DateTime.UtcNow,
            IsArchived = false
        };

        var membership = new ProjectMember
        {
            Project = project,
            UserId = userId,
            Role = ProjectRole.Manager,
            JoinedAt = DateTime.UtcNow,
            IsActive = true
        };

        _dbContext.Projects.Add(project);
        _dbContext.ProjectMembers.Add(membership);

        try
        {
            await _dbContext.SaveChangesAsync();
            return ProjectCreationResult.Success(project.Id);
        }
        catch (DbUpdateException)
        {
            return ProjectCreationResult.Failure(
                "The project could not be created.");
        }
    }

    // ---------------------------------------------------------
    // Edit, status and archive
    //
    // Project Managers and workspace Owners and Admins can edit a project,
    // change its status, archive it and later restore it. An archived
    // project is hidden from everyone, with its boards and tasks, because
    // every access rule requires a project to be unarchived.
    // ---------------------------------------------------------

    public async Task<bool> CanManageProjectAsync(
        Guid projectId,
        string userId)
    {
        if (projectId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        return await _dbContext.Projects
            .ManageableBy(userId)
            .AnyAsync(project => project.Id == projectId);
    }

    public async Task<ProjectOperationResult> UpdateProjectAsync(
        Guid projectId,
        string userId,
        string name,
        string? description)
    {
        var (project, error) = await LoadManageableProjectAsync(projectId, userId);

        if (project is null)
        {
            return ProjectOperationResult.Failure(error ?? "Project not found.");
        }

        var validationError = ValidateProjectInput(
            name,
            description,
            out var trimmedName,
            out var normalizedDescription);

        if (validationError is not null)
        {
            return ProjectOperationResult.Failure(validationError);
        }

        project.Name = trimmedName;
        project.Description = normalizedDescription;
        project.UpdatedAt = DateTime.UtcNow;

        return await SaveAsync("The project could not be updated.");
    }

    public async Task<ProjectOperationResult> UpdateProjectStatusAsync(
        Guid projectId,
        string userId,
        ProjectStatus status)
    {
        var (project, error) = await LoadManageableProjectAsync(projectId, userId);

        if (project is null)
        {
            return ProjectOperationResult.Failure(error ?? "Project not found.");
        }

        if (!Enum.IsDefined(status))
        {
            return ProjectOperationResult.Failure("Invalid project status.");
        }

        project.Status = status;
        project.UpdatedAt = DateTime.UtcNow;

        return await SaveAsync("The project status could not be updated.");
    }

    public async Task<ProjectOperationResult> ArchiveProjectAsync(
        Guid projectId,
        string userId)
    {
        var (project, error) = await LoadManageableProjectAsync(projectId, userId);

        if (project is null)
        {
            return ProjectOperationResult.Failure(error ?? "Project not found.");
        }

        project.IsArchived = true;
        project.UpdatedAt = DateTime.UtcNow;

        return await SaveAsync("The project could not be archived.");
    }

    public async Task<ProjectOperationResult> RestoreProjectAsync(
        Guid projectId,
        string userId)
    {
        if (projectId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return ProjectOperationResult.Failure("Archived project not found.");
        }

        var project = await _dbContext.Projects
            .RestorableBy(userId)
            .FirstOrDefaultAsync(candidate => candidate.Id == projectId);

        if (project is null)
        {
            return ProjectOperationResult.Failure("Archived project not found.");
        }

        project.IsArchived = false;
        project.UpdatedAt = DateTime.UtcNow;

        return await SaveAsync("The project could not be restored.");
    }

    // Loads a project the user may manage, or says why not: people who can
    // see the project are told they lack permission; everyone else is told
    // it does not exist.
    private async Task<(Project? Project, string? Error)> LoadManageableProjectAsync(
        Guid projectId,
        string userId)
    {
        if (projectId == Guid.Empty ||
            string.IsNullOrWhiteSpace(userId))
        {
            return (null, "Project not found.");
        }

        var project = await _dbContext.Projects
            .ManageableBy(userId)
            .FirstOrDefaultAsync(candidate => candidate.Id == projectId);

        if (project is not null)
        {
            return (project, null);
        }

        var canRead = await _dbContext.Projects
            .ReadableBy(userId)
            .AnyAsync(candidate => candidate.Id == projectId);

        return (null, canRead
            ? "You do not have permission to change this project."
            : "Project not found.");
    }

    private async Task<ProjectOperationResult> SaveAsync(string failureMessage)
    {
        try
        {
            await _dbContext.SaveChangesAsync();

            return ProjectOperationResult.Success();
        }
        catch (DbUpdateException)
        {
            return ProjectOperationResult.Failure(failureMessage);
        }
    }

    private static string? ValidateProjectInput(
        string? name,
        string? description,
        out string trimmedName,
        out string? normalizedDescription)
    {
        trimmedName = name?.Trim() ?? string.Empty;

        normalizedDescription = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        if (trimmedName.Length == 0 || trimmedName.Length > 200)
        {
            return "Project name must be between 1 and 200 characters.";
        }

        if (normalizedDescription?.Length > 2000)
        {
            return "Project description cannot exceed 2000 characters.";
        }

        return null;
    }
}
