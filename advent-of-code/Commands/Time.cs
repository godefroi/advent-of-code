using System.CommandLine;

namespace AdventOfCode.Commands;

public static class Time
{
	public static Command GetCommand()
	{
		var command = new Command("time", "Time the execution of a problem (or problems)") {
			Options = {
				Options.Day,
				Options.Warmups,
				Options.Executions,
				Options.All
			}
		};

		command.SetAction(Execute);

		return command;
	}

	private static async Task Execute(ParseResult parseResult)
	{
		var warmups    = parseResult.GetValue(Options.Warmups);
		var executions = parseResult.GetValue(Options.Executions);
		var console    = Console.Out;

		foreach (var problem in Problems.GetProblems(parseResult)) {
			var input  = new ProblemInput(problem);
			var output = default(object?);
			TimeSpan elapsed;

			// timing is always against the real input
			await input.LoadInput("input.txt");

			try {
				Console.SetOut(TextWriter.Null);

				(elapsed, output) = problem.Time(input, warmups, executions);
			} finally {
				Console.SetOut(console);
			}

			Console.WriteLine($"{problem.Year}/{problem.Day:00} output: {output}");
			Console.WriteLine($"{problem.Year}/{problem.Day:00} avg: {elapsed.TotalMilliseconds / executions:F3}ms");
		}
	}
}
