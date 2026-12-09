namespace AdventOfCode.Year2026.Day08;

public class Problem
{
	public static (string, string) Execute(string[] input)
	{
		var seed  = input[0].AsSpan()[6..];
		var start = long.Parse(input[1].AsSpan()[16..]);
		var len   = int.Parse(input[2].AsSpan()[17..]);

		//var part1 = CalculatePassword(seed, start, len);

		// ok, that's obviously not gonna work for part 2 (start + 100000000000000).
		// so what we're going to do is work backwards; for each spot in the password,
		// we'll figure out what position n it depends on, then calculate THAT character
		// we'll work backwards (recursively, or just a loop) until n lands inside the
		// seed, and return

		Span<char> part1 = stackalloc char[len];
		Span<char> part2 = stackalloc char[len];

		// turn start into a zero-based index
		start -= 1;

		for (var pos = 0; pos < len; pos++) {
			part1[pos] = CharAtPosition(seed, pos + start);
		}

		start += 100000000000000;

		for (var pos = 0; pos < len; pos++) {
			part2[pos] = CharAtPosition(seed, pos + start);
		}

		return (part1.ToString(), part2.ToString());
	}

	/// <remarks>
	/// This method treats <paramref name="start"/> as one-based (as it is used in the puzzle text)
	/// </remarks>
	private static string CalculatePassword(ReadOnlySpan<char> seed, int start, int length)
	{
		var chars = new List<char>(start + length + 1024); // sure, why not
		var step  = 1;

		chars.AddRange(seed);

		while (chars.Count < start + length) {
			chars.AddRange(chars.Skip(step - 1).Take(step).Reverse());
			step++;
		}

		return new string([.. chars.Skip(start - 1).Take(length)]);
	}

	private static char CharAtPosition(ReadOnlySpan<char> seed, long targetPos)
	{
		// getting the "step number for targetPos"
		// length after s steps is the triangle number n plus the seed length
		while (targetPos >= seed.Length) {
			// figure out which step would've generated the character at targetPos
			var step = FindStepAlgebraic(targetPos, seed.Length);

			var lastStepLength = Triangle(step - 1);
			var positionInStep = targetPos - (lastStepLength + seed.Length);

			// we want the position at {last position in the source for this step} - positionInStep
			targetPos = (step - 1 + step - 1) - positionInStep;
		}

		return seed[(int)targetPos];
	}

	private static long Triangle(long n) => (n * (n + 1)) / 2;

	private static int FindStepBinarySearch(long targetPos, int seedLength)
	{
		if (targetPos < seedLength) {
			return 0;
		}

		var high = 1;

		// double the high until we're past the target position
		while (targetPos >= Triangle(high) + seedLength) {
			high *= 2;
		}

		var low = high / 2;

		// then do a binary search to find the exact step
		while (high - low > 1) {
			var middle = ((high - low) / 2) + low;

			if (middle == high || middle == low) {
				break;
			}

			// run Triangle(middle) and decide whether we're taking the top or bottom half
			if (Triangle(middle) + seedLength > targetPos) {
				// middle is high enough
				high = middle;
			} else {
				// middle is too low
				low = middle;
			}
		}

		return high;
	}

	private static int FindStepAlgebraic(long targetPos, int seedLength)
	{
		// if the target position is in the seed, it's step 0
		if (targetPos < seedLength) {
			return 0;
		}

		// adjust the target position to be relative to the generated data
		targetPos -= seedLength;

		return (int)Math.Floor((Math.Sqrt((8 * targetPos) + 1) - 1) / 2) + 1;
	}

	[Test]
	[Arguments(0, 5, 0)]
	[Arguments(4, 5, 0)]
	[Arguments(5, 5, 1)]
	[Arguments(6, 5, 2)]
	[Arguments(7, 5, 2)]
	[Arguments(8, 5, 3)]
	public async Task FindStepBinarySearchWorks(long targetPos, int seedLength, int step)
		=> await Assert.That(FindStepBinarySearch(targetPos, seedLength)).IsEqualTo(step);

	[Test]
	[Arguments(0, 5, 0)]
	[Arguments(4, 5, 0)]
	[Arguments(5, 5, 1)]
	[Arguments(6, 5, 2)]
	[Arguments(7, 5, 2)]
	[Arguments(8, 5, 3)]
	public async Task FindStepAlgebraicWorks(long targetPos, int seedLength, int step)
		=> await Assert.That(FindStepAlgebraic(targetPos, seedLength)).IsEqualTo(step);
}
