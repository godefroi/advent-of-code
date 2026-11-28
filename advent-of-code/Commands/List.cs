using System.CommandLine;

namespace AdventOfCode.Commands;

public static class List
{
	public static Command GetCommand()
	{
		var command = new Command("list", "List available problems") {
			Options = {
				Options.All				
			},
			Validators = {
				result => {
					// in this specific command, you can't specify --year and --all
					if (result.GetValue(Options.All) && !(result.GetResult(Options.Year)?.Implicit ?? true)) {
						result.AddError("Cannot specify --all and --year when listing problems");
					}
				}
			}
		};

		command.SetAction(Execute);

		return command;
	}

	private static void Execute(ParseResult parseResult)
	{
		if (parseResult.GetValue(Options.All)) {
			foreach (var year in Problems.Years.Order()) {
				DisplayYear(year);
			}
		} else {
			DisplayYear(parseResult.GetValue(Options.Year));
		}
	}

	private static void DisplayYear(int year)
	{
		var problems = Problems.GetProblems(year).Values;
		Console.WriteLine(year);

		foreach (var problem in problems.OrderBy(m => m.Day)) {
			Console.WriteLine($"\tDay {problem.Day:00} - {problem.Path}");
		}
	}
}
