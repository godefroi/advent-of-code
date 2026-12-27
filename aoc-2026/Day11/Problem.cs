using System.Diagnostics;

namespace AdventOfCode.Year2026.Day11;

public class Problem
{
	// (9) acc = acc + 89807311166045 if acc < -98904523898837
	// (9) acc = -17893677930838 - acc if acc < -8975111595081
	// (5) acc = 325017190454 - acc
	// (5) acc = acc + 866

	public readonly record struct Instruction(long? Val1, long? Val2, bool CondGt, long? CondVal);
	public readonly record struct IntRange(long Min, long Max, long Count);

	public static (long, long) Execute(string[] input)
	{
		Span<Range> splRanges = stackalloc Range[10];
		Span<Instruction> instrs = stackalloc Instruction[input.Length];
		Span<IntRange> ranges = stackalloc IntRange[1024];

		for (var i = 0; i < input.Length; i++) {
			var cnt = input[i].AsSpan().Split(splRanges, ' ');
			instrs[i] = cnt switch {
				5 when input[i][splRanges[2]][0] == 'a' => new(null, long.Parse(input[i][splRanges[4]]), false, null),
				5 when input[i][splRanges[4]][0] == 'a' => new(long.Parse(input[i][splRanges[2]]), null, false, null),
				9 when input[i][splRanges[2]][0] == 'a' => new(null, long.Parse(input[i][splRanges[4]]), input[i][splRanges[7]][0] == '>', long.Parse(input[i][splRanges[8]])),
				9 when input[i][splRanges[4]][0] == 'a' => new(long.Parse(input[i][splRanges[2]]), null, input[i][splRanges[7]][0] == '>', long.Parse(input[i][splRanges[8]])),
				_ => throw new InvalidOperationException("Unable to parse instructions"),
			};
		}

		ranges[0] = new(long.MinValue, long.MaxValue, 1);

		var acc = 2026L;
		var rangeCnt = 1;

		for (var i = 0; i < instrs.Length; i++) {
			// run the part 2 stuff (do this first, because we never skip instructions)
			var newRangeCnt = 0;
			var instr = instrs[i];

			// go through all the ranges; split (or not), then apply the instruction
			for (var r = 0; r < rangeCnt; r++) {
				if (instr.CondVal != null) {
					var have = false;
					var (run, noRun) = Split(ranges[r], instr.CondGt, instr.CondVal.Value);

					if (run.HasValue) {
						have = true;
						ranges[r] = Apply(run.Value, instr);
					}

					if (noRun.HasValue) {
						ranges[have ? rangeCnt + newRangeCnt++ : r] = noRun.Value;
					}
				} else {
					ranges[r] = Apply(ranges[r], instr);
				}
			}

			// then combine the ranges (including the new ones)
			rangeCnt = Combine(ranges, rangeCnt + newRangeCnt);

			// run the part 1 calculation
			var skip = instr.CondVal != null && instr.CondGt == true && acc <= instr.CondVal.Value
						|| instr.CondVal != null && instr.CondGt == false && acc >= instr.CondVal.Value;

			if (skip) {
				continue;
			}

			// acc = acc + X
			// acc = X - acc
			if (instr.Val1.HasValue) {
				acc = instr.Val1.Value - acc;
			} else if (instr.Val2.HasValue) {
				acc = acc + instr.Val2.Value;
			} else {
				throw new UnreachableException("Either val1 or val2 should be valued");
			}
		}

		// uh, no; if only.
		//int part2 = Part2WorkingBackwards(instrs);

		// find the part 2 range that holds our item id (2026)
		var part2 = 0L;
		for (var i = 0; i < rangeCnt; i++) {
			if (ranges[i].Min <= 2026 && ranges[i].Max >= 2026) {
				part2 = ranges[i].Count;
				break;
			}
		}

		return (acc, part2);
	}

	private static (IntRange? Runs, IntRange? Skips) Split(IntRange range, bool greaterThan, long value)
		=> greaterThan switch {
			true when range.Min > value => (range, null),
			true when range.Max <= value => (null, range),
			true => (new(value + 1, range.Max, range.Count), new(range.Min, value, range.Count)),
			false when range.Max < value => (range, null),
			false when range.Min >= value => (null, range),
			false => (new(range.Min, value - 1, range.Count), new(value, range.Max, range.Count)),
		};

	private static IntRange Apply(IntRange range, Instruction instruction)
	{
		if (instruction.Val1.HasValue) {
			// acc = X - acc
			var newMin = range.Max == long.MaxValue ? long.MinValue : instruction.Val1.Value - range.Max;
			var newMax = range.Min == long.MinValue ? long.MaxValue : instruction.Val1.Value - range.Min;
			return new(newMin, newMax, range.Count);
		} else if (instruction.Val2.HasValue) {
			// acc = acc + X
			var newMin = range.Min == long.MinValue ? long.MinValue : range.Min + instruction.Val2.Value;
			var newMax = range.Max == long.MaxValue ? long.MaxValue : range.Max + instruction.Val2.Value;
			return new(newMin, newMax, range.Count);
		} else {
			throw new UnreachableException("either val1 or val2 should have a value");
		}
	}

	private static int Combine(Span<IntRange> ranges, int rangeCount)
	{
		Span<(long Position, long Count)> changes = stackalloc (long Position, long Count)[ranges.Length * 2];
		var changeCnt = 0;

		for (var i = 0; i < rangeCount; i++) {
			changes[changeCnt++] = (ranges[i].Min, ranges[i].Count);
			if (ranges[i].Max != long.MaxValue) {
				changes[changeCnt++] = (ranges[i].Max + 1, -ranges[i].Count);
			}
		}

		changes[..changeCnt].Sort(((long, long) t1, (long, long) t2) => t1.Item1.CompareTo(t2.Item1));

		var start = changes[0].Position;
		var total = 0L;

		rangeCount = 0; // reset the rangeCount so we can use it to index into the span

		// walk the changes
		for (var i = 0; i < changeCnt; i++) {
			var (pos, cnt) = changes[i];
			
			if (pos > start && total > 0) {
				ranges[rangeCount++] = new(start, pos - 1, total);
			}

			total += cnt;
			start = pos;
		}

		if (total > 0) {
			ranges[rangeCount++] = new(start, long.MaxValue, total);
		}

		return rangeCount;
	}

	private static int Part2WorkingBackwards(Span<Instruction> instrs)
	{
		// NOTE NOTE NOTE this doesn't work; there are far too many.

		// part 2: we're going to work *backward* here
		// so, in a loop (progressing from last instruction to first):
		//   - make a new (empty) list of current candidates
		//   - take the list of candidate values (which starts with only 2026), and for each:
		//   - if there is no condition, undo the operation and put the result into the "new" list
		//   - if there is a condition, and the candidate fails the condition, add it to the "new" list
		//   - if there is a condition, undo the operation and if the result passes the condition, add it to the "new" list
		//   - replace the candidate list with the "new" list
		const int maxCandidates = 2048;
		Span<long> curCandidates = stackalloc long[maxCandidates];
		Span<long> nextCandidates = stackalloc long[maxCandidates];
		Span<long> tmp = stackalloc long[maxCandidates];
		var nextPos = 1; // 1 because that's how many we're starting with

		curCandidates[0] = 2026;

		for (var i = instrs.Length - 1; i >= 0; i--) {
			var instr = instrs[i];
			var candCnt = nextPos;

			nextPos = 0; // reset the pointer into nextCandidates

			for (var c = 0; c < candCnt; c++) {
				var cand = curCandidates[c];
				var undone = cand switch {
					_ when instr.Val1.HasValue => instr.Val1.Value - cand,
					_ when instr.Val2.HasValue => cand - instr.Val2.Value,
					_ => throw new UnreachableException("either val1 or val2 should have a value"),
				};

				if (instr.CondVal.HasValue) {
					if ((instr.CondGt && cand <= instr.CondVal.Value) || (!instr.CondGt && cand >= instr.CondVal.Value)) {
						// just add it; skips the instruction because it fails the condition
						nextCandidates[nextPos++] = cand;
					}

					if ((instr.CondGt && undone > instr.CondVal.Value) || (!instr.CondGt && undone < instr.CondVal.Value)) {
						// passes the condition, instruction runs
						nextCandidates[nextPos++] = undone;
					}
				} else {
					// undo the operation and add it to the list
					nextCandidates[nextPos++] = undone;
				}
			}

			// swap them... the price we pay here for stack-only allocations...
			tmp = curCandidates;
			curCandidates = nextCandidates;
			nextCandidates = tmp;
		}

		return nextPos;
	}

	[Test]
	[Arguments(0, 20, 100, null, 80, 100)]
	[Arguments(long.MinValue, -11, 5, null, 16, long.MaxValue)]
	[Arguments(-10, long.MaxValue, 5, null, long.MinValue, 15)]
	[Arguments(long.MinValue, long.MaxValue, 5, null, long.MinValue, long.MaxValue)]
	public async Task ApplyWorksCorrectly(long rangeMin, long rangeMax, long? instrV1, long? instrV2, long expectedMin, long expectedMax)
	{
		var range = new IntRange(rangeMin, rangeMax, 0);
		var instruction = new Instruction(instrV1, instrV2, false, null);
		var ret = Apply(range, instruction);

		await Assert.That(ret.Min).IsEqualTo(expectedMin);
		await Assert.That(ret.Max).IsEqualTo(expectedMax);
	}
}
