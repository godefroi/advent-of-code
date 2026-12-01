using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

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

	public static (long, long) ExecuteFast(char[] input)
	{
		Span<byte> counts = stackalloc byte[4096];

		foreach (var value in MemoryMarshal.Cast<char, ulong>(input.AsSpan())) {
			counts[(int)Bmi2.X64.ParallelBitExtract(value, 0x0000_000F_000F_000F)]++;
		}

		int t1 = 0, t2 = 0, t3 = 0;                                  // top: t1 >= t2 >= t3
		int b1 = int.MaxValue, b2 = int.MaxValue, b3 = int.MaxValue; // bottom: b1 <= b2 <= b3

		for (var i = 0; i < counts.Length; i++) {
			if (counts[i] == 0) {
				continue;
			}

			var k = (counts[i] << 12) | i;

			// with branches:
			if (k > t3) {
				if (k > t2) {
					t3 = t2;
					if (k > t1) {
						t2 = t1;
						t1 = k;
					} else {
						t2 = k;
					}
				} else {
					t3 = k;
				}
			}

			if (k < b3) {
				if (k < b2) {
					b3 = b2;
					if (k < b1) {
						b2 = b1;
						b1 = k;
					} else {
						b2 = k;
					}
				} else {
					b3 = k;
				}
			}

			// without branches if your CPU has no (or a bad) branch predictor:
			// int t = k, hi;
			// hi = Math.Max(t1, t);
			// t = Math.Min(t1, t);
			// t1 = hi;
			// hi = Math.Max(t2, t);
			// t = Math.Min(t2, t);
			// t2 = hi;
			// t3 = Math.Max(t3, t);

			// t = k; int lo;
			// lo = Math.Min(b1, t);
			// t = Math.Max(b1, t);
			// b1 = lo;
			// lo = Math.Min(b2, t);
			// t = Math.Max(b2, t);
			// b2 = lo;
			// b3 = Math.Min(b3, t);
		}

		return (Decode(t1) * Decode(t2) * Decode(t3), Decode(b1) * Decode(b2) * Decode(b3));

		static long Decode(int key) {
			int i = key & 0xFFF;
			return (i & 0xF) * 100 + ((i >> 4) & 0xF) * 10 + (i >> 8);
		}
	}
}
