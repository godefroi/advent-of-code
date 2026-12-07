using AdventOfCode.Pathfinding;

namespace AdventOfCode.Year2026.Day06;

public class Problem
{
	public static (long, string) Execute(string[] input)
	{
		// so step 1 here is to turn the input into an undirected graph
		// we're gonna represent that graph as an adjacency list, "flattened"
		// into an array where node n's neighbors go into positions 4n to 4n + i
		// (unconnected are -1)

		// because we "don't know" how many nodes we have, we'll guess big
		const int nodeCount = 2048;

		var adjacencyList = new int[nodeCount * 4];
		Array.Fill(adjacencyList, -1); // 0 would work too, because nodes are numbered from 1

		foreach (var line in input) {
			ParseInput(line, adjacencyList);
		}

		// find 3 corner nodes
		var (c0, c1, c2, c3) = FindCorners(adjacencyList);

		// find the paths between the corner nodes;
		var c0_c1 = Bfs.FindPath(c0, n => n == c1, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException("Could not find path from c0 to c1");
		var c1_c2 = Bfs.FindPath(c1, n => n == c2, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException("Could not find path from c1 to c2");
		var c0_c2 = Bfs.FindPath(c0, n => n == c2, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException("Could not find path from c0 to c2");
		var c0_c3 = Bfs.FindPath(c0, n => n == c3, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException("Could not find path from c0 to c3");
		var c1_c3 = Bfs.FindPath(c1, n => n == c3, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException("Could not find path from c1 to c3");
		var c2_c3 = Bfs.FindPath(c2, n => n == c3, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException("Could not find path from c2 to c3");

		// find the length of the short side (not the diagonal)
		var side_length = Math.Min(c0_c1.Count, Math.Min(c1_c2.Count, c0_c2.Count));
		Stack<int> side_a, side_b;
		int corner_a, corner_b;

		// now we're looking for two paths that are of the same length that do NOT share
		// a corner; these will be opposite sides of the square
		if (c0_c1.Count == c2_c3.Count && c0_c1.Count == side_length) {
			side_a = c0_c1;
			side_b = c2_c3;
			corner_a = c0;
			corner_b = c1;
		} else if (c0_c3.Count == c1_c2.Count && c0_c3.Count == side_length) {
			side_a = c0_c3;
			side_b = c1_c2;
			corner_a = c0;
			corner_b = c3;
		} else {
			throw new InvalidOperationException("Uh, that ain't gonna work.");
		}

		// our FindPath implementations (currently) have this oddity that they include
		// the start node in the path; this implementation depends on that fact (as
		// does probably every problem that use them)
		for (var i = 0; i < side_length / 2; i++ ) {
			side_a.Pop();
			side_b.Pop();
		}

		var mid_a = side_a.Pop();
		var mid_b = side_b.Pop();

		var middle_path = Bfs.FindPath(mid_a, n => n == mid_b, n => FindAdjacentNodes(n, adjacencyList)) ?? throw new InvalidOperationException($"Unable to find path from {mid_a} to {mid_b}");

		for (var i = 0; i < side_length / 2; i++ ) {
			middle_path.Pop();
		}

		var center = middle_path.Pop();

		// ok; now, we're going to run Dijkstra's from the two adjacent corners so we get two
		// complete distance maps; then, we can use those two maps to calculate the coordinates
		// of any node in the grid
		var distancesA  = Dijkstra.FindDistances(corner_a, n => FindAdjacentNodes(n, adjacencyList));
		var distancesB  = Dijkstra.FindDistances(corner_b, n => FindAdjacentNodes(n, adjacencyList));
		var coord1      = FindCoordinate(1,    side_length - 1, distancesA, distancesB);
		var coord2      = FindCoordinate(2,    side_length - 1, distancesA, distancesB);
		var coord3      = FindCoordinate(3,    side_length - 1, distancesA, distancesB);
		var coord2026   = FindCoordinate(2026, side_length - 1, distancesA, distancesB);
		var coord1Given = new Coordinate(47, 30);
		var coord2Given = new Coordinate(29, 59);
		var coord3Given = new Coordinate(56, 35);

		for (var i = 0; i < 8; i++) {
			var swap    = (i & 0b001) > 0;
			var negateX = (i & 0b010) > 0;
			var negateY = (i & 0b100) > 0;
			var coord1T = Transform(coord1, swap, negateX, negateY);
			var coord2T = Transform(coord2, swap, negateX, negateY);
			var coord3T = Transform(coord3, swap, negateX, negateY);
			var coordTT = Transform(coord2026, swap, negateX, negateY);
			var offset  = coord1Given - coord1T;

			if (coord2T + offset == coord2Given && coord3T + offset == coord3Given) {
				// found the transform
				return (center, $"{coordTT.X + offset.X},{coordTT.Y + offset.Y}");
			}
		}

		return (center, "[no solution]");
	}

	private static void ParseInput(ReadOnlySpan<char> input, Span<int> adjacencyList)
	{
		Span<Range> ranges = stackalloc Range[10];

		var rcnt = input.SplitAny(ranges, ['-', ',']);
		var from = int.Parse(input[ranges[0]]);

		for (var i = 1; i < rcnt; i++) {
			// node n's neighbors go into positions 4n to 4n + slot_number
			var to = int.Parse(input[ranges[i]]);

			// record from -> to
			adjacencyList[FindEmptySlot(from, adjacencyList)] = to;

			// and to -> from
			adjacencyList[FindEmptySlot(to, adjacencyList)] = from;
		}
	}

	private static int FindEmptySlot(int nodeId, ReadOnlySpan<int> adjacencyList)
	{
		var slot0 = nodeId * 4;

		for (var i = 0; i < 4; i++) {
			if (adjacencyList[slot0 + i] == -1) {
				return slot0 + i;
			}
		}

		throw new InvalidOperationException($"Could not find a slot for node {nodeId}");
	}

	private static IEnumerable<int> FindAdjacentNodes(int node, int[] adjacencyList)
	{
		var slot0 = node * 4;

		for (var i = 0; i < 4 && adjacencyList[slot0 + i] > -1; i++) {
			yield return adjacencyList[slot0 + i];
		}
	}

	private static (int c1, int c2, int c3, int c4) FindCorners(Span<int> adjacencyList)
	{
		Span<int> corners = stackalloc int[4];

		var cpos = 0;

		for (var i = 0; i < adjacencyList.Length; i += 4) {
			if (adjacencyList[i] != -1 && adjacencyList[i + 1] != -1 && adjacencyList[i + 2] == -1) {
				corners[cpos] = i / 4;

				if (++cpos >= corners.Length) {
					return (corners[0], corners[1], corners[2], corners[3]);
				}
			}
		}

		throw new InvalidOperationException("Could not find sufficient corners");
	}

	private static Coordinate FindCoordinate(int node, int sideLength, IReadOnlyDictionary<int, float> distancesA, IReadOnlyDictionary<int, float> distancesB)
	{
		var dA = distancesA[node];
		var dB = distancesB[node];

		return ((int)((dA - dB + sideLength) / 2), (int)((dA + dB - sideLength) / 2));
	}

	private static Coordinate Transform(Coordinate coordinate, bool swap, bool negateX, bool negateY)
	{
		return swap switch {
			false when negateX && negateY => (-coordinate.X, -coordinate.Y),
			false when negateX => (-coordinate.X, coordinate.Y),
			false when negateY => (coordinate.X, -coordinate.Y),
			false => (coordinate.X, coordinate.Y),
			true when negateX && negateY => (-coordinate.Y, -coordinate.X),
			true when negateX => (-coordinate.Y, coordinate.X),
			true when negateY => (coordinate.Y, -coordinate.X),
			true => (coordinate.Y, coordinate.X),
		};
	}
}
