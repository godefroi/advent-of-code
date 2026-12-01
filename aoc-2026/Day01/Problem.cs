namespace AdventOfCode.Year2026.Day01;

public class Problem
{
	public static (long, long) Execute(string[] input)
	{
		var counts = input
			.Select(int.Parse)
			.GroupBy(i => i)
			.Select(g => (Count: g.Count(), Id: g.Key))
			.ToArray();

		Array.Sort(counts, (x, y) => x.Count.CompareTo(y.Count));

		var part1 = counts[^1].Id * counts[^2].Id * counts[^3].Id;
		var part2 = counts[0].Id * counts[1].Id * counts[2].Id;

		return (part1, part2);
	}
}
