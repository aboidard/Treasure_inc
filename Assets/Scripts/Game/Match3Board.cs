using System.Collections.Generic;

/// <summary>The four kinds of brick of the match 3.</summary>
public enum Match3Brick
{
    Plant = 0,
    Ore = 1,
    Key = 2,
    Sword = 3,
}

/// <summary>A place of the board: row 0 is the top row, column 0 the left one.</summary>
public struct Match3Cell
{
    public int row;
    public int col;

    public Match3Cell(int row, int col)
    {
        this.row = row;
        this.col = col;
    }
}

/// <summary>A line of three bricks or more that disappeared, and how many units it gives: 3 bricks = 1, 4 = 2, 5 or more = 3.</summary>
public struct Match3Run
{
    public Match3Brick brick;
    public int length;

    public int Units => length >= 5 ? 3 : length == 4 ? 2 : 1;
}

/// <summary>A brick that fell in its column, from a row to a lower one.</summary>
public struct Match3Move
{
    public int col;
    public int fromRow;
    public int toRow;
}

/// <summary>A new brick that comes in from above the board (fromRow is negative) and falls to its row.</summary>
public struct Match3Spawn
{
    public int col;
    public int row;
    public int fromRow;
    public Match3Brick brick;
}

/// <summary>One round of a chain: what disappeared, what fell, what came in.</summary>
public class Match3Step
{
    public List<Match3Run> runs = new List<Match3Run>();
    public List<Match3Cell> cleared = new List<Match3Cell>();
    public List<Match3Move> moves = new List<Match3Move>();
    public List<Match3Spawn> spawns = new List<Match3Spawn>();
}

/// <summary>
/// The rules of the match 3, with no Unity in it: a square board of Size x Size bricks, where swapping two neighbours is
/// allowed when it makes a line of three or more; the lines disappear, the bricks above fall, new ones come in, and the
/// chain goes on while new lines appear. The board is shuffled when no swap is possible any more.
/// </summary>
public class Match3Board
{
    public const int Size = 6;
    private const int brickKinds = 4;

    private readonly Match3Brick[,] cells = new Match3Brick[Size, Size];
    private readonly System.Random random;

    /// <summary>True when the last swap left no possible move: the board was shuffled (the view must redraw it).</summary>
    public bool Reshuffled { get; private set; }

    public Match3Board(int seed)
    {
        random = new System.Random(seed);
        do
        {
            Fill();
        }
        while (!HasMove());
    }

    public Match3Brick Get(int row, int col)
    {
        return cells[row, col];
    }

    public static bool IsNeighbour(Match3Cell a, Match3Cell b)
    {
        return System.Math.Abs(a.row - b.row) + System.Math.Abs(a.col - b.col) == 1;
    }

    public static bool IsInside(Match3Cell cell)
    {
        return cell.row >= 0 && cell.row < Size && cell.col >= 0 && cell.col < Size;
    }

    /// <summary>
    /// Swaps two neighbours. Without a line the swap is undone and false comes back; otherwise the whole chain is
    /// played and the steps tell what happened, one by one.
    /// </summary>
    public bool TrySwap(Match3Cell a, Match3Cell b, out List<Match3Step> steps)
    {
        steps = new List<Match3Step>();
        Reshuffled = false;
        if (!IsInside(a) || !IsInside(b) || !IsNeighbour(a, b)) return false;
        Swap(a, b);
        if (!HasRun())
        {
            Swap(a, b);
            return false;
        }
        while (true)
        {
            bool[,] marked = new bool[Size, Size];
            Match3Step step = new Match3Step();
            FindRuns(marked, step.runs);
            if (step.runs.Count == 0) break;
            Resolve(marked, step);
            steps.Add(step);
        }
        if (!HasMove())
        {
            Shuffle();
            Reshuffled = true;
        }
        return true;
    }

    /// <summary>Whether some swap of two neighbours makes a line.</summary>
    public bool HasMove()
    {
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                Match3Cell here = new Match3Cell(row, col);
                if (col + 1 < Size && Makes(here, new Match3Cell(row, col + 1))) return true;
                if (row + 1 < Size && Makes(here, new Match3Cell(row + 1, col))) return true;
            }
        }
        return false;
    }

    private bool Makes(Match3Cell a, Match3Cell b)
    {
        Swap(a, b);
        bool found = HasRun();
        Swap(a, b);
        return found;
    }

    private void Swap(Match3Cell a, Match3Cell b)
    {
        Match3Brick kept = cells[a.row, a.col];
        cells[a.row, a.col] = cells[b.row, b.col];
        cells[b.row, b.col] = kept;
    }

    private bool HasRun()
    {
        return FindRuns(new bool[Size, Size], null);
    }

    /// <summary>Marks the bricks of every line of three or more; the runs are added to the list when there is one.</summary>
    private bool FindRuns(bool[,] marked, List<Match3Run> runs)
    {
        bool found = false;
        for (int row = 0; row < Size; row++)
        {
            int col = 0;
            while (col < Size)
            {
                int end = col;
                while (end + 1 < Size && cells[row, end + 1] == cells[row, col]) end++;
                int length = end - col + 1;
                if (length >= 3)
                {
                    found = true;
                    for (int c = col; c <= end; c++) marked[row, c] = true;
                    if (runs != null) runs.Add(new Match3Run { brick = cells[row, col], length = length });
                }
                col = end + 1;
            }
        }
        for (int col = 0; col < Size; col++)
        {
            int row = 0;
            while (row < Size)
            {
                int end = row;
                while (end + 1 < Size && cells[end + 1, col] == cells[row, col]) end++;
                int length = end - row + 1;
                if (length >= 3)
                {
                    found = true;
                    for (int r = row; r <= end; r++) marked[r, col] = true;
                    if (runs != null) runs.Add(new Match3Run { brick = cells[row, col], length = length });
                }
                row = end + 1;
            }
        }
        return found;
    }

    /// <summary>Removes the marked bricks, lets the others fall and fills the top of each column.</summary>
    private void Resolve(bool[,] marked, Match3Step step)
    {
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                if (marked[row, col]) step.cleared.Add(new Match3Cell(row, col));
            }
        }
        for (int col = 0; col < Size; col++)
        {
            int write = Size - 1;
            for (int row = Size - 1; row >= 0; row--)
            {
                if (marked[row, col]) continue;
                if (row != write)
                {
                    cells[write, col] = cells[row, col];
                    step.moves.Add(new Match3Move { col = col, fromRow = row, toRow = write });
                }
                write--;
            }
            int incoming = write + 1;
            for (int row = write; row >= 0; row--)
            {
                Match3Brick brick = RandomBrick();
                cells[row, col] = brick;
                step.spawns.Add(new Match3Spawn { col = col, row = row, fromRow = row - incoming, brick = brick });
            }
        }
    }

    private Match3Brick RandomBrick()
    {
        return (Match3Brick)random.Next(brickKinds);
    }

    /// <summary>Fills the board with no line of three.</summary>
    private void Fill()
    {
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                Match3Brick brick;
                do
                {
                    brick = RandomBrick();
                }
                while ((col >= 2 && cells[row, col - 1] == brick && cells[row, col - 2] == brick)
                    || (row >= 2 && cells[row - 1, col] == brick && cells[row - 2, col] == brick));
                cells[row, col] = brick;
            }
        }
    }

    /// <summary>Mixes the bricks until there is no line and a move is possible; a new board when it does not work out.</summary>
    private void Shuffle()
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            for (int i = Size * Size - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                Match3Cell a = new Match3Cell(i / Size, i % Size);
                Match3Cell b = new Match3Cell(j / Size, j % Size);
                Swap(a, b);
            }
            if (!HasRun() && HasMove()) return;
        }
        do
        {
            Fill();
        }
        while (!HasMove());
    }
}
