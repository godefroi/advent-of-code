using System.Diagnostics;

namespace AdventOfCode.Year2026.Day07;

public class Problem
{
	/// <remarks>
	/// <para>If NodeC > 0, then this defintion is "{NodeA} is between {NodeB} and {NodeC}"</para>
	/// <para>Else if NodeB > 0, then this definition is "{NodeA} is {X},{Y} from {NodeB}"</para>
	/// <para>Else this definition is "{NodeA} is at {X},{Y}"</para>
	/// </remarks>
	private readonly record struct Definition(ulong NodeA, ulong NodeB, ulong NodeC, int X, int Y);

	private const double _epsilon = 1e-9;

	public static (string, string) Execute(string[] input)
	{
		Span<Definition> definitions = stackalloc Definition[input.Length];
		var colMap = new Dictionary<ulong, int>();

		// find all the node names and map them to column indices
		for (var i = 0; i < definitions.Length; i++) {
			var def = ParseDefinition(input[i]);

			definitions[i] = def;

			colMap.TryAdd(def.NodeA, colMap.Count);

			if (def.NodeB != 0) {
				colMap.TryAdd(def.NodeB, colMap.Count);
			}

			if (def.NodeC != 0) {
				colMap.TryAdd(def.NodeC, colMap.Count);
			}
		}

		var rows     = new double[definitions.Length][];
		var xCol     = colMap.Count + 0;
		var yCol     = colMap.Count + 1;
		var pivotRow = 0;
		var pivotOf  = new int[colMap.Count];

		pivotOf.AsSpan().Fill(-1);

		// build the matrix from the rule definitions
		for (var i = 0; i < definitions.Length; i++) {
			rows[i] = new double[colMap.Count + 2];

			if (definitions[i].NodeC > 0) {
				// {NodeA} is between {NodeB} and {NodeC}
				rows[i][colMap[definitions[i].NodeA]] += 2;
				rows[i][colMap[definitions[i].NodeB]] += -1;
				rows[i][colMap[definitions[i].NodeC]] += -1;
			} else if (definitions[i].NodeB > 0) {
				// {NodeA} is {X},{Y} from {NodeB}
				rows[i][colMap[definitions[i].NodeA]] += 1;
				rows[i][colMap[definitions[i].NodeB]] += -1;
				rows[i][xCol] = definitions[i].X;
				rows[i][yCol] = definitions[i].Y;
			} else {
				// {NodeA} is at {X},{Y}
				rows[i][colMap[definitions[i].NodeA]] += 1;
				rows[i][xCol] = definitions[i].X;
				rows[i][yCol] = definitions[i].Y;
			}
		}

		// do me some Gaussian elimination
		for (var col = 0; col < colMap.Count && pivotRow < rows.Length; col++) {
			var maxVal = double.MinValue;
			var maxRow = -1;
			// find the pivot
			for (var r = pivotRow; r < rows.Length; r++) {
				var absVal = Math.Abs(rows[r][col]);
				if (absVal > maxVal) {
					maxRow = r;
					maxVal = absVal;
				}
			}

			// is this a free colun? if it is, move on
			if (maxVal < _epsilon) {
				continue;
			}

			// swap the rows
			(rows[maxRow], rows[pivotRow]) = (rows[pivotRow], rows[maxRow]);

			// normalize the pivot row
			var p    = rows[pivotRow][col];
			var prow = rows[pivotRow];
			for (var c = col; c < prow.Length; c++) {
				prow[c] /= p;
			}

			// eliminate
			for (var er = 0; er < rows.Length; er++) {
				var f = rows[er][col];

				// skip the pivot row, we're working on rows above and below it
				// also skip the row if it's sparse
				if (er == pivotRow || f == 0) {
					continue;
				}

				var errow = rows[er];
				var eprow = rows[pivotRow];
				for (var ec = col; ec < errow.Length; ec++) {
					errow[ec] -= f * eprow[ec];
				}
			}

			// record (and then increment pivotrow)
			pivotOf[col] = pivotRow++;
		}

		//var shovel = PropagateValues(input);
		if (!colMap.TryGetValue(PackName("SHOVEL"), out var shovelIdx)) {
			throw new InvalidOperationException("Could not locate a column index for SHOVEL");
		}

		if (!colMap.TryGetValue(PackName("X"), out var xIdx)) {
			throw new InvalidOperationException("Could not locate a column index for X");
		}

		var shovelRow = pivotOf[shovelIdx];
		var shovelVal = new Coordinate((int)rows[shovelRow][colMap.Count], (int)rows[shovelRow][colMap.Count + 1]);
		var xRow      = pivotOf[xIdx];
		var xVal      = new Coordinate((int)rows[xRow][colMap.Count], (int)rows[xRow][colMap.Count + 1]);

		return ($"{shovelVal.X},{shovelVal.Y}", $"{xVal.X},{xVal.Y}");
	}

	private static Definition ParseDefinition(ReadOnlySpan<char> line)
	{
		Span<Range> ranges  = stackalloc Range[10];
		Span<char>  splitOn = [' ', ','];

		var rcnt = line.SplitAny(ranges, splitOn);

		if (rcnt == 6 && line[ranges[4].Start.Value] == 'f') {
			// A is +n,-n from B
			// 0 1  2  3  4    5
			return new(PackName(line[ranges[0]]), PackName(line[ranges[5]]), 0, int.Parse(line[ranges[2]]), int.Parse(line[ranges[3]]));
		} else if (rcnt == 5 && line[ranges[2].Start.Value] == 'a') {
			// A is at n,n
			// 0 1  2  3 4
			return new(PackName(line[ranges[0]]), 0, 0, int.Parse(line[ranges[3]]), int.Parse(line[ranges[4]]));
		} else if (rcnt == 6 && line[ranges[2].Start.Value] == 'b') {
			// A is between B and C
			// 0 1  2       3 4   5
			return new(PackName(line[ranges[0]]), PackName(line[ranges[3]]), PackName(line[ranges[5]]), 0, 0);
		} else {
			throw new InvalidOperationException("Unable to parse input definition");
		}
	}

	private static ulong PackName(ReadOnlySpan<char> name)
	{
		var ret = 0uL;

		for (var i = 0; i < name.Length; i++) {
			ret |= ((ulong)name[i]) << (8 * i);
		}

		return ret;
	}

	private static Coordinate PropagateValues(string[] input)
	{
		var changed = true;
		var lcnt = 0;

		Span<Definition> definitions = stackalloc Definition[input.Length];
		Dictionary<ulong, Coordinate> values = [];
		var dpos    = 0;

		// parse the definitions, handling all the givens directly instead of storing them
		for (var i = 0; i < definitions.Length; i++) {
			var def = ParseDefinition(input[i]);

			if (def.NodeB == 0) {
				values.Add(def.NodeA, new(def.X, def.Y));
			} else {
				definitions[dpos++] = def;
			}
		}

		// shorten our span so we don't loop over unvalued definitions
		definitions = definitions[..dpos];

		// resolve values until we can't anymore
		while (changed) {
			changed = false;
			lcnt++;

			for (var i = 0; i < definitions.Length; i++) {
				var node = definitions[i];
				var haveA = values.TryGetValue(node.NodeA, out var aValue);
				var haveB = values.TryGetValue(node.NodeB, out var bValue);

				if (node.NodeC > 0) {
					// {NodeA} is between {NodeB} and {NodeC}
					var haveC = values.TryGetValue(node.NodeC, out var cValue);

					if (haveA && haveB && !haveC) {
						changed = true;
						values.Add(node.NodeC, (aValue * 2) - bValue);
					} else if (haveA && haveC && !haveB) {
						changed = true;
						values.Add(node.NodeB, (aValue * 2) - cValue);
					} else if (haveB && haveC && !haveA) {
						changed = true;
						values.Add(node.NodeA, (bValue + cValue) / 2);
					}
				} else if (node.NodeB > 0) {
					// {NodeA} is {X},{Y} from {NodeB}
					if (haveA && !haveB) {
						changed = true;
						values.Add(node.NodeB, aValue - (node.X, node.Y));
					} else if (haveB && !haveA) {
						changed = true;
						values.Add(node.NodeA, bValue + (node.X, node.Y));
					}
				} else {
					throw new UnreachableException("Definitions without an A and B should not be in the list");
				}
			}
		}

		if (!values.TryGetValue(PackName("SHOVEL"), out var shovel)) {
			throw new InvalidOperationException("No value derived for SHOVEL");
		}

		return shovel;
	}
}
