using TaskFlow.Data.Entities;
using TaskFlow.Services.Common.Exceptions;

namespace TaskFlow.Services.Features.Boards.Policies;

/// <summary>The rules of the columns of a board: a limit, unique names, and positions that are always 0, 1, 2...</summary>
public static class ColumnPositionPolicy
{
    public const int MaxColumns = 12;

    public static void EnsureRoom(Board board)
    {
        if (board.Columns.Count >= MaxColumns) throw new BusinessRuleException($"A board can have at most {MaxColumns} columns.");
    }

    public static void EnsureNameIsFree(Board board, string name, int? exceptColumnId)
    {
        if (board.Columns.Any(c => c.Id != exceptColumnId && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException($"There is already a column called \"{name}\".");
    }

    public static int NextPosition(Board board) => board.Columns.Count == 0 ? 0 : board.Columns.Max(c => c.Position) + 1;

    /// <summary>Puts the column at the new place and numbers every column again: 0, 1, 2...</summary>
    public static void Move(Board board, Column column, int newPosition)
    {
        var ordered = board.Columns.OrderBy(c => c.Position).ToList();
        ordered.Remove(column);
        ordered.Insert(Math.Clamp(newPosition, 0, ordered.Count), column);
        for (var i = 0; i < ordered.Count; i++) ordered[i].Position = i;
    }

    public static void Renumber(Board board)
    {
        var ordered = board.Columns.OrderBy(c => c.Position).ToList();
        for (var i = 0; i < ordered.Count; i++) ordered[i].Position = i;
    }
}
