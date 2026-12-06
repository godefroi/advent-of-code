namespace AdventOfCode.Year2026.Day04;

public class Problem
{
	public static (long, long) Execute(string[] input)
	{
		var part1  = 0;

		Span<char> part2Code = stackalloc char[30_000];
		var part2Pos = 0;

		foreach (var i in input) {
			part1 += FindPatternLength(i);
			
			i.CopyTo(part2Code[part2Pos..]);

			part2Pos += i.Length;
		}

		var part2 = FindPatternLength(part2Code[..part2Pos]);

		return (part1, part2);
	}

	public static (long, long) ExecuteHilariouslySlow(string[] input)
	{
		// ok, first we'll do it the wrong way; by generating k-permutations
		// n! for everyone! you get a k-permutation! and you get a k-permutation!

		const int bufferSize = 16; // real inputs are max 8

		ReadOnlySpan<char> colors = ['r', 'o', 'y', 'g', 'b', 'v'];

		Span<char> permBuffer = stackalloc char[bufferSize];
		Span<int>  counters   = stackalloc int[bufferSize];

		var part1 = 0;

		foreach (var i in input) {
			part1 += FindPatternLength(i, colors, permBuffer, counters);
		}

		return (part1, 0);
	}

	private static int FindPatternLength(ReadOnlySpan<char> barCode)
	{
		for (var l = 1; l <= barCode.Length; l++) {
			if (LengthWorks(barCode, l)) {
				return l;
			}
		}

		throw new InvalidOperationException("Could not find a pattern");
	}

	private static bool LengthWorks(ReadOnlySpan<char> barCode, int length)
	{
		// a pattern of a given length works only if all the characters in the
		// code for each position in the pattern are either the same, or are ?

		// so we'll go through all the chars in the code using the pattern
		// length as the stride, finding the first one that isn't ? and checking
		// whether all the others for that stride are either the same or ?

		for (var r = 0; r < length; r++) {
			var foundChar = default(char);

			for (var pos = r; pos < barCode.Length; pos += length) {
				if (barCode[pos] == '?') {
					continue;
				} else if (foundChar == default) {
					foundChar = barCode[pos];
				} else if (barCode[pos] != foundChar) {
					return false;
				}
			}
		}

		return true;
	}

	private static int FindPatternLength(string barCode, ReadOnlySpan<char> colors, Span<char> permBuffer, Span<int> counters)
	{
		for (var pLen = 1; pLen <= barCode.Length; pLen++) {
			foreach (var pattern in Combinations.EnumerateKPermutationsWithRepetition(colors, permBuffer[..pLen], counters[..pLen])) {
				if (Matches(barCode, pattern)) {
					return pLen;
				}
			}
		}

		throw new InvalidOperationException("Could not find a pattern");
	}

	private static bool Matches(ReadOnlySpan<char> barCode, ReadOnlySpan<char> pattern)
	{
		var pPos = 0;

		for (var i = 0; i < barCode.Length; i++) {
			if (barCode[i] != '?' && pattern[pPos] != barCode[i]) {
				return false;
			}

			if (++pPos >= pattern.Length) {
				pPos = 0;
			}
		}

		return true;
	}

	[Test]
	[Arguments("rgbrgbrgbr", "rgbrgbrgbr", true)]
	[Arguments("rgbrgbrgbr", "rgb", true)]
	[Arguments("?rv", "orv", true)]
	[Arguments("?rv", "vr", true)]
	[Arguments("o??v???y", "ovyvo", true)]
	public async Task PatternsMatchCorrectly(string barCode, string pattern, bool matches)
	{
		await Assert.That(Matches(barCode, pattern)).IsEqualTo(matches);
	}

	[Test]
	[Arguments("r?b", 1, false)]
	[Arguments("????", 1, true)]
	[Arguments("rgbrgbr", 3, true)]
	[Arguments("rgbrgbr", 2, false)]
	[Arguments("o??v???y", 5, true)]
	public async Task LengthWorksIsCorrect(string barCode, int length, bool works)
	{
		await Assert.That(LengthWorks(barCode, length)).IsEqualTo(works);
	}
}
