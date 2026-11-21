using static AdventOfCode.SpanTools;

namespace AdventOfCode;

public class SpanToolsTests
{
	[Test]
	[Arguments("1", "2")]
	[Arguments("9", "9")]
	[Arguments("10", "11")]
	[Arguments("19", "20")]
	[Arguments("191", "192")]
	[Arguments("199", "200")]
	public async Task IncrementWorks(string digits, string expected)
	{
		Span<char> digitSpan = stackalloc char[digits.Length];

		digits.AsSpan().CopyTo(digitSpan);

		var success = Increment(digitSpan);
		var result  = new string(digitSpan);

		await Assert.That(result).IsEqualTo(expected);
		await Assert.That(success).IsEqualTo(digits != expected);
	}
}
