namespace TaskFlow.Services.Features.Teams.DTOs;

public class TeamResponseDto
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public List<TeamMemberDto> Members { get; set; } = new();
}
