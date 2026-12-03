using TaskFlow.Services.Features.Boards.DTOs;

namespace TaskFlow.Services.Features.Boards.Interfaces;

/// <summary>The starting board of a project: its columns can be added, renamed, moved and deleted.</summary>
public interface IBoardService
{
    Task<BoardDto> GetBoardAsync(int projectId, string userId);
    Task<ColumnDto> AddColumnAsync(int projectId, string userId, CreateColumnDto dto);
    /// <summary>Renames the column and / or moves it to another place.</summary>
    Task<ColumnDto> UpdateColumnAsync(int projectId, int columnId, string userId, UpdateColumnDto dto);
    Task DeleteColumnAsync(int projectId, int columnId, string userId);
}
