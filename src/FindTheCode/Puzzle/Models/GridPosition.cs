namespace FindTheCode.Puzzle.Models;

/// <summary>A cell of the puzzle grid; (0, 0) is the top-left corner.</summary>
internal readonly record struct GridPosition(int Column, int Row)
{
    public GridPosition Left => this with { Column = Column - 1 };
    public GridPosition Right => this with { Column = Column + 1 };
    public GridPosition Above => this with { Row = Row - 1 };
    public GridPosition Below => this with { Row = Row + 1 };

    public override string ToString() => $"({Column}, {Row})";
}
