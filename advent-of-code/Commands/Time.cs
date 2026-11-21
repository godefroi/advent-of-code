using System.CommandLine;
using System.Diagnostics;

namespace AdventOfCode.Commands;

public static class Time
{
	public static Command GetCommand()
	{
		var command = new Command("time", "Time the execution of a problem (or problems)") {
			Options.All,
			Options.Year,
			Options.Day,
			Options.Warmups,
			Options.Executions,
		};

		command.SetAction(Execute);

		return command;
	}

	private static async Task Execute(ParseResult parseResult)
	{
		var warmups    = parseResult.GetValue(Options.Warmups);
		var executions = parseResult.GetValue(Options.Executions);
		var console    = Console.Out;
		var sw         = new Stopwatch();

		foreach (var problem in Problems.GetProblems(parseResult)) {
			var input  = new ProblemInput(problem);
			var output = default(object);

			// timing is always against the real input
			await input.LoadInput("input.txt");

			try {
				Console.SetOut(TextWriter.Null);

				// run the warmups
				for (var i = 0; i < warmups; i++) {
					output = problem.Main(input);
				}

				sw.Restart();

				// run the executions
				for (var i = 0; i < executions; i++) {
					problem.Main(input);
				}

				sw.Stop();
			} finally {
				Console.SetOut(console);
			}

			Console.WriteLine($"{problem.Year}/{problem.Day:00} output: {output}");
			Console.WriteLine($"{problem.Year}/{problem.Day:00} avg: {sw.Elapsed.TotalMilliseconds / executions:F3}ms");
		}
	}
}
