using TaskFlow.Data.Entities;
using TaskFlow.Services.Features.Boards.DTOs;

namespace TaskFlow.Services.Features.Boards.Mappers;

public static class BoardMapper
{
    public static ColumnDto ToDto(Column column) => new() { Id = column.Id, BoardId = column.BoardId, Name = column.Name, Position = column.Position, WipLimit = column.WipLimit };

    public static BoardDto ToDto(Board board) => new()
    {
        Id = board.Id,
        ProjectId = board.ProjectId,
        Name = board.Name,
        Position = board.Position,
        Columns = board.Columns.OrderBy(c => c.Position).Select(ToDto).ToList()
    };
}
