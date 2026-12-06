namespace TaskFlow.Data.Entities;

/// <summary>Roles inside a workspace. A bigger number = more power.</summary>
public enum WorkspaceRole
{
    Viewer = 0,
    Member = 1,
    Admin = 2,
    Owner = 3
}

public enum InvitationStatus
{
    Pending = 0,
    Accepted = 1,
    Revoked = 2,
    Expired = 3
}

/// <summary>Pre-built starting points for a project's board.</summary>
public enum ProjectTemplate
{
    Basic = 0,
    Agile = 1,
    Scrum = 2
}

/// <summary>The job of a person in the company. It decides the pages and the approval steps.</summary>
public enum JobRole
{
    Employee = 0,
    TeamLeader = 1,
    ProjectManager = 2,
    CEO = 3,
    HR = 4,
    // Display title for the designated system administrator; authorization remains the Identity SuperAdmin role.
    SystemAdministrator = 5
}
