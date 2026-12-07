using System.CommandLine;
using System.Diagnostics;
using AdventOfCode.Year2016.Day01;

namespace AdventOfCode.Commands;

public static class Scaffold
{
	private static Option<int> _year = new("--year") {
		Description = "Year to scaffold the problem for",
		DefaultValueFactory = pr => GetDefaultYear(),
	};

	private static Option<int> _day = new("--day") {
		Description = "Day to scaffold the problem for",
		DefaultValueFactory = pr => {
			var year = pr.GetResult(_year) == null ? GetDefaultYear() : pr.GetValue(_year);
			if (!Problems.Years.Contains(year)) {
				// no problems for the selected year; day is 1 in that case
				return 1;
			}
			var yearDays = Problems.GetProblems(year).Keys.DefaultIfEmpty(0).Max();
			return yearDays + 1;
		},
	};

	public static Command GetCommand()
	{
		var command = new Command("scaffold", "Scaffold a problem (if it doesn't already exist)") {
			Options = {
				_year,
				_day,
			}
		};

		command.SetAction(Execute);

		return command;
	}

	private static async Task<int> Execute(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		var year    = parseResult.GetValue(_year);
		var day     = parseResult.GetValue(_day);
		var slnRoot = FindSolutionRoot();

		if (string.IsNullOrWhiteSpace(slnRoot)) {
			Console.Error.WriteLine("Could not locate solution root path.");
			return 1;
		}

		Console.WriteLine($"Scaffolding problem for year {year} day {day}");

		var projectPath     = Path.Combine(slnRoot, $"aoc-{year}");
		var wiringSucceeded = await ScaffoldProject(slnRoot, projectPath, year, cancellationToken);
		var problemPath     = await ScaffoldProblem(projectPath, year, day, cancellationToken);

		if (!wiringSucceeded) {
			return 2;
		} else if (string.IsNullOrWhiteSpace(problemPath)) {
			return 3;
		} else {
			await ProblemInput.DownloadInput(year, day, Path.Combine(problemPath, "input.txt"));
			return 0;
		}
	}

	private static string? FindSolutionRoot()
	{
		var curPath = AppContext.BaseDirectory;
		var slnCnt  = Directory.GetFiles(curPath, "*.sln?").Length;

		while (!string.IsNullOrWhiteSpace(curPath) && slnCnt == 0) {
			curPath = Path.GetDirectoryName(curPath);
			slnCnt  = string.IsNullOrWhiteSpace(curPath) ? 0 : Directory.GetFiles(curPath, "*.sln?").Length;
		}

		return slnCnt > 0 ? curPath : null;
	}

	private static int GetDefaultYear() => Options.EnvYear ?? (DateTime.Now.Month < 12 ? Problems.Years.Max() : DateTime.Now.Year);

	private static async Task<bool> ScaffoldProject(string rootPath, string projectPath, int year, CancellationToken cancellationToken = default)
	{
		if (Problems.Years.Contains(year)) {
			return true;
		}

		Directory.CreateDirectory(projectPath);

		if (Directory.GetFiles(projectPath, "*.csproj").Length == 0) {
			await File.WriteAllTextAsync(Path.Combine(projectPath, $"aoc-{year}.csproj"), """
				<Project Sdk="Microsoft.NET.Sdk">

				</Project>

				""", cancellationToken);
		}

		// add the project to the sln
		if (!await RunDotnet($"sln add aoc-{year}", rootPath, cancellationToken)) {
			Console.Error.WriteLine("Failed to add the project to the solution");
			return false;
		}

		// add a reference to the new project from the "main" project
		if (!await RunDotnet($"add advent-of-code reference aoc-{year}", rootPath, cancellationToken)) {
			Console.Error.WriteLine("Failed to add a reference to the year project to the executable project");
			return false;
		}

		return true;
	}

	private static async Task<string?> ScaffoldProblem(string projectPath, int year, int day, CancellationToken cancellationToken = default)
	{
		var dayPath     = Path.Combine(projectPath, $"Day{day:00}");
		var problemFile = Path.Combine(dayPath, "Problem.cs");

		Directory.CreateDirectory(dayPath);

		if (File.Exists(problemFile)) {
			Console.Error.WriteLine($"The problem file {problemFile} already exists.");
			return null;
		}

		await File.WriteAllTextAsync(problemFile, $$"""
			namespace AdventOfCode.Year{{year}}.Day{{day:00}};

			public class Problem
			{
				public static (long, long) Execute(string[] input)
				{
					return (0, 0);
				}
			}

			""", cancellationToken);

		return dayPath;
	}

	private static async Task<bool> RunDotnet(string args, string cwd, CancellationToken ct)
	{
		using var p = Process.Start(new ProcessStartInfo("dotnet", args) { WorkingDirectory = cwd });

		if (p == null) {
			return false;
		}

		await p.WaitForExitAsync(ct);
		return p.ExitCode == 0;
	}
}
