namespace TaskFlow.Services.Features.Teams.DTOs;

public class TeamMemberDto
{
    public string UserId { get; set; } = "";
    public string FullName { get; set; } = "";
    public bool IsLead { get; set; }
}
