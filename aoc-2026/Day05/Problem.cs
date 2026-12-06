using System.Diagnostics;
using AdventOfCode.Pathfinding;

namespace AdventOfCode.Year2026.Day05;

public class Problem
{
	private enum Operation
	{
		Append,
		Multiply,
		Divide,
		Replace,
		Octalize,
		Backspace
	}

	private readonly record struct Button(Operation Operation, long OperandA, long OperandB);

	public static (long, long) Execute(char[] input)
	{
		var buttons = ParseButtons(input);

		var part1 = Bfs.FindReachable(0L, 3, n => FindAdjacentNodesP1(n, buttons)).Sum();
		var part2 = Bfs.FindReachable(0L, int.MaxValue, n => FindAdjacentNodesP2(n, buttons)).Sum();

		return (part1, part2);
	}

	private static Button[] ParseButtons(ReadOnlySpan<char> input)
	{
		Span<Range> ranges = stackalloc Range[32];

		var buttonCount = input.SplitAny(ranges, [' ', '[', ']'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		var ret         = new Button[buttonCount];

		for (var i = 0; i < ret.Length; i++) {
			var buttonDef = input[ranges[i]];
			var dashPos   = buttonDef.IndexOf('-');

			ret[i] = buttonDef[0] switch {
				'*' => new(Operation.Multiply, long.Parse(buttonDef[1..]), 0L),
				'/' => new(Operation.Divide, long.Parse(buttonDef[1..]), 0L),
				'o' => new(Operation.Octalize, 0L, 0L),
				'b' => new(Operation.Backspace, 0L, 0L),
				_ when dashPos == -1 => new(Operation.Append, long.Parse(buttonDef), 0L),
				_ => new(Operation.Replace, long.Parse(buttonDef[..dashPos]), long.Parse(buttonDef[(dashPos + 2)..]))
			};

			if (ret[i].OperandA > 9 || ret[i].OperandB > 9) {
				throw new NotImplementedException("Multi-digit operands aren't implemented. Adjacent node generation would need to be smarter.");
			}
		}

		return ret;
	}

	private static IEnumerable<long> FindAdjacentNodesP1(long node, Button[] buttons)
	{
		// given where we're at (node.Node), return one adjacent node for each button
		var ret = new long[buttons.Length];

		for (var i = 0; i < ret.Length; i++) {
			ret[i] = Calculate(node, buttons[i]);
		}

		return ret;
	}

	private static IEnumerable<long> FindAdjacentNodesP2(long node, Button[] buttons)
		=> buttons.Select(b => Calculate(node, b)).Where(r => r <= 9999);

	private static long Calculate(long value, Button button)
	{
		return button.Operation switch {
			Operation.Append when value == 0 => button.OperandA,
			Operation.Append => (value * 10) + button.OperandA,
			Operation.Multiply => value * button.OperandA,
			Operation.Divide => value / button.OperandA,
			Operation.Replace => long.Parse(value.ToString().Replace(button.OperandA.ToString(), button.OperandB.ToString())), // this one is a heinous war crime against performance
			Operation.Octalize => long.Parse(Convert.ToString(value, 8)), // this one is a crime against performance
			Operation.Backspace => value / 10,
			_ => throw new UnreachableException(),
		};
	}
}
