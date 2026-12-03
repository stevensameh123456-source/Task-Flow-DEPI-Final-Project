using FluentValidation;
using TaskFlow.Data;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.Common.Exceptions;
using TaskFlow.Services.Common.Validation;
using TaskFlow.Services.Features.Boards.DTOs;
using TaskFlow.Services.Features.Boards.Interfaces;
using TaskFlow.Services.Features.Boards.Mappers;
using TaskFlow.Services.Features.Boards.Policies;
using TaskFlow.Services.Features.Permissions.Policies;
using TaskFlow.Services.Features.Projects.Services;

namespace TaskFlow.Services.Features.Boards.Services;

public class BoardService : IBoardService
{
    public const int MaxColumns = ColumnPositionPolicy.MaxColumns;

    private readonly IUnitOfWork _uow;
    private readonly ProjectAccess _access;
    private readonly IAuditLogger _audit;
    private readonly IValidator<CreateColumnDto> _createValidator;
    private readonly IValidator<UpdateColumnDto> _updateValidator;

    public BoardService(IUnitOfWork uow, ProjectAccess access, IAuditLogger audit,
                        IValidator<CreateColumnDto> createValidator, IValidator<UpdateColumnDto> updateValidator)
    {
        _uow = uow;
        _access = access;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<BoardDto> GetBoardAsync(int projectId, string userId) =>
        BoardMapper.ToDto(MainBoard(await _access.LoadAsync(projectId, userId, Permission.ViewProjects, allowArchived: true)));

    public async Task<ColumnDto> AddColumnAsync(int projectId, string userId, CreateColumnDto dto)
    {
        var project = await _access.LoadAsync(projectId, userId, Permission.ManageBoards);
        await _createValidator.EnsureValidAsync(dto);
        var board = MainBoard(project);
        var name = dto.Name.Trim();

        ColumnPositionPolicy.EnsureRoom(board);
        ColumnPositionPolicy.EnsureNameIsFree(board, name, exceptColumnId: null);

        var column = new Column { BoardId = board.Id, Name = name, Position = ColumnPositionPolicy.NextPosition(board), WipLimit = dto.WipLimit };
        board.Columns.Add(column);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ColumnAdded", nameof(Column), column.Id, name, project.WorkspaceId);
        return BoardMapper.ToDto(column);
    }

    public async Task<ColumnDto> UpdateColumnAsync(int projectId, int columnId, string userId, UpdateColumnDto dto)
    {
        var project = await _access.LoadAsync(projectId, userId, Permission.ManageBoards);
        await _updateValidator.EnsureValidAsync(dto);
        var board = MainBoard(project);
        var column = FindColumn(board, columnId);

        if (dto.Name != null)
        {
            var name = dto.Name.Trim();
            ColumnPositionPolicy.EnsureNameIsFree(board, name, exceptColumnId: columnId);
            column.Name = name;
        }
        if (dto.Position != null) ColumnPositionPolicy.Move(board, column, dto.Position.Value);
        if (dto.WipLimit != null) column.WipLimit = dto.WipLimit;
        if (dto.ClearWipLimit) column.WipLimit = null;

        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ColumnUpdated", nameof(Column), columnId, column.Name, project.WorkspaceId);
        return BoardMapper.ToDto(column);
    }

    public async Task DeleteColumnAsync(int projectId, int columnId, string userId)
    {
        var project = await _access.LoadAsync(projectId, userId, Permission.ManageBoards);
        var board = MainBoard(project);
        var column = FindColumn(board, columnId);

        if (board.Columns.Count <= 1) throw new BusinessRuleException("A board needs at least one column.");
        if ((await _uow.Tasks.GetByProjectAsync(projectId)).Any(t => t.ColumnId == columnId && !t.IsArchived))
            throw new BusinessRuleException("This column still contains tasks. Move or archive them first.");

        board.Columns.Remove(column);
        ColumnPositionPolicy.Renumber(board);
        await _uow.SaveChangesAsync();
        await _audit.LogAsync(userId, "ColumnDeleted", nameof(Column), columnId, column.Name, project.WorkspaceId);
    }

    private static Board MainBoard(Project project) =>
        project.Boards.OrderBy(b => b.Position).FirstOrDefault() ?? throw new NotFoundException("The project has no board.");

    private static Column FindColumn(Board board, int columnId) =>
        board.Columns.FirstOrDefault(c => c.Id == columnId) ?? throw new NotFoundException("Column not found.");
}
