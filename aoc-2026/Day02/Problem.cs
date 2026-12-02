using System.Diagnostics;

namespace AdventOfCode.Year2026.Day02;

public class Problem
{
	public static (long, long) Execute(char[] input)
	{
		var path  = input.AsSpan(0, input.Length - 1); // -1 because our input handling adds a \n on the end (wrongly)
		var part1 = CalculateDistance(path);

		path.Sort(CompareColors);

		var part2 = CalculateDistance(path);

		return (part1, part2);
	}

	private static int CalculateDistance(Span<char> program)
	{
		const int colorCount = 6;

		var last = 0;
		var dist = 0;

		for (var i = 0; i < program.Length; i++) {
			var next = MapColor(program[i]);
			var step = next - last;

			if (step == 0) {
				step = colorCount;
			} else if (step < 0) {
				step = colorCount + step;
			}

			dist += step;
			last = next;
		}

		return dist;

		static int MapColor(char color) => color switch {
			'r' => 0,
			'o' => 1,
			'y' => 2,
			'g' => 3,
			'b' => 4,
			'v' => 5,
			_ => throw new UnreachableException(),	
		};
	}

	private static int CompareColors(char x, char y)
	{
		// we want r to sort first, then the rest in order of distance from r
		var xKey = x switch {
			'r' => 0,
			'o' => 5,
			'y' => 4,
			'g' => 3,
			'b' => 2,
			'v' => 1,
			_ => throw new UnreachableException(),	
		};

		var yKey = y switch {
			'r' => 0,
			'o' => 5,
			'y' => 4,
			'g' => 3,
			'b' => 2,
			'v' => 1,
			_ => throw new UnreachableException(),	
		};

		return xKey.CompareTo(yKey);
	}

	public class Tests
	{
		[Test]
		[Arguments("roygbv", "rvbgyo")]
		[Arguments("rybryb", "rrbbyy")]
		[Arguments("vrvbvg", "rvvvbg")]
		[Arguments("vrvbvg", "rvvvbg")]
		public async Task ComparisonWorks(string chars, string expected)
		{
			var input = chars.ToArray();
			Array.Sort(input, CompareColors);
			await Assert.That(new string(input)).IsEqualTo(expected);
		}
	}
}
