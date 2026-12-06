namespace TaskFlow.Services.Features.Teams.DTOs;

public class AddTeamMemberDto
{
    public string UserId { get; set; } = "";
    public bool IsLead { get; set; }
}
