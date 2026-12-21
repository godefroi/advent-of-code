namespace AdventOfCode.Pathfinding;

public readonly ref struct Grid
{
	public readonly Span<char> Span;
	public readonly int Width;
	public readonly int Height;

	public ref char this[int x, int y] => ref Span[(y * (Width + 1)) + x];

	public ref char this[Coordinate coord] => ref Span[(coord.Y * (Width + 1)) + coord.X];

	public Grid(Span<char> span)
	{
		Width  = span.IndexOf('\n');
		Height = span.Length / (Width + 1); // +1 because of the \n between rows
		Span   = span;
	}

	public Coordinate IndexOf(char c)
	{
		var idx = Span.IndexOf(c);

		if (idx == -1) {
			return Coordinate.Empty;
		} else {
			return CoordinatesFor(idx);
		}
	}

	public int IndexOf(char c, Span<Coordinate> coordinates)
	{
		var pos = 0;
		var cnt = 0;

		while (true) {
			var nextIdx = Span[pos..].IndexOf(c);

			if (nextIdx == -1) {
				break;
			}

			coordinates[cnt++] = CoordinatesFor(pos + nextIdx);

			if (cnt >= coordinates.Length) {
				break;
			}

			pos += nextIdx + 1;
		}

		return cnt;
	}

	public int IndexFor(Coordinate coord)
		=> (coord.Y * (Width + 1)) + coord.X; // +1 because of the \n between the rows

	public Coordinate CoordinatesFor(int index)
		=> (index % (Width + 1), index / (Width + 1));
}

public interface IGraph<TNode>
{
	bool IsGoal(TNode node);

	int FindAdjacent(TNode node, Span<TNode> adjacents);
}

public interface IWeightedGraph<TNode>
{
	bool IsGoal(TNode node);

	int FindAdjacent(TNode node, Span<(TNode Node, float Weight)> adjacents);

	float Heuristic(TNode from);
}
