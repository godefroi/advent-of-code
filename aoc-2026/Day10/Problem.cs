using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AdventOfCode.Pathfinding;

namespace AdventOfCode.Year2026.Day10;

public class Problem
{
	public static (long, long) Execute(Span<char> input)
	{
		Span<Range> ranges = stackalloc Range[10];
		Span<Coordinate> starts = stackalloc Coordinate[16];
		Span<Coordinate> adjacents = stackalloc Coordinate[4];
		Span<(Coordinate12 Node, float Weight)> adjacentsM = stackalloc (Coordinate12 Node, float Weight)[4];
		Span<int> distances = stackalloc int[100 * 100];

		var cnt   = input.Split(ranges, ['\n', '\n']);
		var part1 = 1L;
		var part2 = 1L;

		for (var i = 0; i < cnt; i++) {
			var thisMap   = new Grid(i < cnt - 1 ? input[ranges[i].Start..(ranges[i].End.Value + 1)] : input[ranges[i]]);
			var thisDists = distances[..thisMap.Span.Length];
			var startCnt  = thisMap.IndexOf('@', starts);
			var stepCnt   = 0;

			// part 1 (for this map)
			for (var s = 0; s < startCnt; s++) {
				stepCnt += Bfs.CountSteps(new SingleGraph(thisMap), starts[s], adjacents) ?? throw new InvalidOperationException($"Could not find a path for start {s}");
			}
			part1 *= stepCnt;

			// part 2 (for this map)

			FindGoalDistances(thisMap.Span, thisMap.Width, thisDists);
			Coordinate12 mStart = new();
			for (var s = 0; s < startCnt; s++) {
				mStart[s] = starts[s];
			}
			//part2 *= Bfs.CountSteps(new MultiGraph(thisMap, startCnt), mStart, adjacentsM) ?? throw new InvalidOperationException("Could not find a part 2 solution");
			part2 *= (AStar.FindPath(new MultiGraph(thisMap, startCnt, thisDists), mStart, adjacentsM) ?? throw new InvalidOperationException("Could not find a part 2 solution")).Count - 1;
		}

		return (part1, part2);
	}

	private static void FindGoalDistances(ReadOnlySpan<char> grid, int width, Span<int> distances)
	{
		distances.Fill(-1);

		Span<int> queue     = stackalloc int[grid.Length];
		Span<int> neighbors = [-1, -1, -1, -1];
		Span<int> goals     = stackalloc int[16];

		var stride  = width + 1;
		var tail    = 0;
		var head    = 0;
		var goalCnt = grid.FindAll('S', goals);

		for (var i = 0; i < goalCnt; i++) {
			distances[goals[i]] = 0;
			queue[tail++] = goals[i];
		}

		while (head < tail) {
			var item  = queue[head++];
			var nextD = distances[item] + 1;
			neighbors[0] = item - stride;
			neighbors[1] = item + stride;
			neighbors[2] = item - 1;
			neighbors[3] = item + 1;

			for (var i = 0; i < neighbors.Length; i++) {
				if (grid[neighbors[i]] != '#' && distances[neighbors[i]] == -1) {
					distances[neighbors[i]] = nextD;
					queue[tail++] = neighbors[i];
				}
			}
		}
	}

	private readonly ref struct SingleGraph : IGraph<Coordinate>
	{
		private readonly Grid _grid;

		public SingleGraph(Grid grid) => _grid = grid;

		public int FindAdjacent(Coordinate node, Span<Coordinate> adjacents)
		{
			var idx   = 0;
			var up    = new Coordinate(node.X, node.Y - 1);
			var down  = new Coordinate(node.X, node.Y + 1);
			var left  = new Coordinate(node.X - 1, node.Y);
			var right = new Coordinate(node.X + 1, node.Y);

			if (node.Y > 0 && _grid[up] != '#') {
				adjacents[idx++] = up;
			}

			if (node.Y < _grid.Height - 1 && _grid[down] != '#') {
				adjacents[idx++] = down;
			}

			if (node.X > 0 && _grid[left] != '#') {
				adjacents[idx++] = left;
			}

			if (node.X < _grid.Width - 1 && _grid[right] != '#') {
				adjacents[idx++] = right;
			}

			return idx;
		}

		public bool IsGoal(Coordinate node) => _grid[node] == 'S';
	}

	[InlineArray(12)]
	private struct Coordinate12 : IEquatable<Coordinate12>
	{
		private Coordinate _coordinate0;

		public readonly bool Equals(Coordinate12 other)
			=> ((ReadOnlySpan<Coordinate>)this).SequenceEqual(other);

		public readonly override bool Equals([NotNullWhen(true)] object? obj)
			=> obj is Coordinate12 c12 && c12.Equals(this);

		public readonly override int GetHashCode()
		{
			var hc = new HashCode();
			hc.AddBytes(MemoryMarshal.AsBytes((ReadOnlySpan<Coordinate>)this));
			return hc.ToHashCode();
		}
	}

	private readonly ref struct MultiGraph : IWeightedGraph<Coordinate12>
	{
		private readonly static Coordinate _up = new(0, -1);
		private readonly static Coordinate _down = new(0, 1);
		private readonly static Coordinate _left = new(-1, 0);
		private readonly static Coordinate _right = new(1, 0);
		private readonly static Coordinate[] _directions = [_up, _down, _left, _right];
		private readonly Grid _grid;
		private readonly int _coordCount;
		private readonly ReadOnlySpan<int> _distances;

		public MultiGraph(Grid grid, int coordCount, ReadOnlySpan<int> distances)
		{
			_grid       = grid;
			_coordCount = coordCount;
			_distances  = distances;
		}

		public int FindAdjacent(Coordinate12 node, Span<(Coordinate12 Node, float Weight)> adjacents)
		{
			var idx = 0;

			for (var d = 0; d < _directions.Length; d++) {
				var moved = false;
				Coordinate12 adjacent = new();

				for (var i = 0; i < _coordCount; i++) {
					var dest = node[i] + _directions[d];

					// can we move in _directions[d] from node[i]? 
					if (_grid[dest] != '#') {
						moved = true;
						adjacent[i] = dest;
					} else {
						adjacent[i] = node[i];
					}
				}

				// if any of the starts had a legal move, then this one is
				// a valid adjacent state
				if (moved) {
					adjacents[idx++] = (adjacent, 1);
				}
			}

			return idx;
		}

		public bool IsGoal(Coordinate12 node)
		{
			for (var i = 0; i < _coordCount; i++) {
				if (_grid[node[i]] != 'S') {
					return false;
				}
			}

			return true;
		}

		public float Heuristic(Coordinate12 from)
		{
			var ret = 0;

			for (var i = 0; i < _coordCount; i++) {
				ret = Math.Max(ret, _distances[_grid.IndexFor(from[i])]);
			}

			return ret;
		}
	}
}