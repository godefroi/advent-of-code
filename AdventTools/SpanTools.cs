namespace AdventOfCode;

public static class SpanTools
{
	private static readonly System.Buffers.SearchValues<char> _incrementableChars = System.Buffers.SearchValues.Create("012345678");

	/// <summary>
	/// Increments a number represented by a set of digits (as <see cref="char"/>).
	/// </summary>
	public static bool Increment(Span<char> digits)
	{
		var incrementIndex = digits.LastIndexOfAny(_incrementableChars);

		// if there are no digits <9, we can't increment this number
		if (incrementIndex == -1) {
			return false;
		}

		// otherwise, increment the one we found
		digits[incrementIndex] = (char)(Convert.ToUInt16(digits[incrementIndex]) + 1);

		// and if it's not the last one, set the rest to 0
		if (incrementIndex < digits.Length - 1) {
			digits[(incrementIndex + 1)..].Fill('0');
		}

		return true;
	}

	public static int FindAll<T>(this ReadOnlySpan<T> span, T item, Span<int> indices)
	{
		var pos = 0;
		var cnt = 0;

		while (true) {
			var nextIdx = span[pos..].IndexOf(item);

			if (nextIdx == -1) {
				break;
			}

			indices[cnt++] = pos + nextIdx;

			if (cnt >= indices.Length) {
				break;
			}

			pos += nextIdx + 1;
		}

		return cnt;
	}
}
