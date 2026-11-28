using System.CommandLine;

namespace AdventOfCode.Commands;

public static class Test
{
	public static Command GetCommand()
	{
		var command = new Command("test", "Execute tests for a problem (or problems)") {
			Options = {
				Options.Day,
				Options.All
			}
		};

		command.SetAction(Execute);

		return command;
	}

	/// <summary>
	/// Runs the selected problems' tests in-process by invoking a year assembly's Microsoft.Testing.Platform
	/// entry point with a tree-node filter. TUnit discovers tests in every loaded assembly, so one run covers
	/// problems from several years; the filter limits it to the selected days' namespaces.
	/// </summary>
	private static async Task<int> Execute(ParseResult parseResult)
	{
		var problems = Problems.GetProblems(parseResult);
		var filter   = $"/*/({string.Join('|', problems.Select(p => p.Problem.Namespace))})/*/*";

		// Assembly.EntryPoint is the compiler's synchronous <Main> wrapper; call the async Main it wraps.
		var main = problems[0].Problem.Assembly.EntryPoint?.DeclaringType?.GetMethod("Main")
			?? throw new InvalidOperationException($"No test entry point found in {problems[0].Problem.Assembly.GetName().Name}.");

		return await (Task<int>)main.Invoke(null, [new[] { "--treenode-filter", filter }])!;
	}
}
