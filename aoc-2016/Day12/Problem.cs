namespace AdventOfCode.Year2016.Day12;

public class Problem
{
	public static (long, long) Execute(string[] input)
	{
		// input = [
		// 	"cpy 41 a",
		// 	"inc a",
		// 	"inc a",
		// 	"dec a",
		// 	"jnz a 2",
		// 	"dec a",
		// 	];

		var part1 = RunProgram(input);
		var part2 = RunProgram(input, 1);

		return (part1, part2);
	}

	private static int RunProgram(string[] program, int cInit = 0)
	{
		var ip = 0;
		var regs = new Dictionary<char, int>() {
			{ 'c', cInit }
		};

		Span<Range> ranges = stackalloc Range[3];

		while (ip < program.Length) {
			var instr = program[ip];
			var rangeCnt = instr.Split(ranges, ' ');

			//Console.WriteLine(instr);

			switch (instr[0]) {
				case 'c': // cpy x y -> copy x into register y (int/char, char)
					var val = int.TryParse(instr[ranges[1]], out var cpval) ? cpval : regs.GetValueOrDefault(instr[ranges[1].Start.Value]);
					regs[instr[ranges[2].Start.Value]] = val;
					break;

				case 'i': // inc x -> increment the value in register x by one (char)
					regs.Increment(instr[4]);
					break;

				case 'd': // dec x -> decrement the value in register x by one (char)
					regs.Increment(instr[4], -1);
					break;

				case 'j': // jnz x y -> jump to an instruction y away (+ for forward, y for backward) if x is not zero (int/char, int)
					var check = int.TryParse(instr[ranges[1]], out var jpval) ? jpval : regs.GetValueOrDefault(instr[ranges[1].Start.Value]);
					var addr = int.Parse(instr[ranges[2]]);
					if (check != 0) {
						ip += addr - 1;
					}
					break;
			}

			//Console.WriteLine($"{ip}: {instr}\t{string.Join(", ", regs.Select(kvp => $"{kvp.Key}->{kvp.Value}"))}");
			ip++;
		}

		return regs.GetValueOrDefault('a');
	}
}
