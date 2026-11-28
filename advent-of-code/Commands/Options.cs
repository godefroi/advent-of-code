using System.CommandLine;

namespace AdventOfCode.Commands;

public static class Options
{
	public readonly static int? EnvYear = int.TryParse(Environment.GetEnvironmentVariable("AOC_YEAR"), out var result) ? result : null;
	public readonly static int? EnvDay  = int.TryParse(Environment.GetEnvironmentVariable("AOC_DAY"), out var result) ? result : null;
	private readonly static string? _envVarInput = Environment.GetEnvironmentVariable("AOC_INPUTFILE");

	public static Option<bool> All { get; } = new("--all") {
		Description = "Include all problems",
		DefaultValueFactory = pr => false,
		Recursive = false,
	};

	public static Option<int> Warmups { get; } = new("--warmups") {
		Description = "Number of times to execute problems for warmup",
		DefaultValueFactory = pr => 10,
		Recursive = false,
	};

	public static Option<int> Executions { get; } = new("--executions") {
		Description = "Number of times to execute each problem",
		DefaultValueFactory = pr => 5000,
		Recursive = false,
		Validators = {
			result => {
				if (result.GetValueOrDefault<int>() < 1) {
					result.AddError("Executions must be at least one.");
				}
			}
		}
	};

	public static Option<string> InputName { get; } = new("--inputFile") {
		Description = "Filename to read as problem input (env AOC_INPUTFILE)",
		DefaultValueFactory = pr => _envVarInput ?? "input.txt",
		Recursive = false,
	};

	public static Option<int> Year { get; } = new("--year") {
		Description = "Year on which to operate (env AOC_YEAR)",
		DefaultValueFactory = pr => EnvYear ?? Problems.CurrentProblem.Year,
		Recursive = true,
		Validators = {
			result => {
				var year = result.GetValueOrDefault<int>();
				if (!Problems.Years.Contains(year)) {
					result.AddError($"No problems exist for year {year}");
				}
			}
		}
	};

	public static Option<int> Day { get; } = new("--day") {
		Description = "Day on which to operate (env AOC_DAY)",
		DefaultValueFactory = pr => EnvDay ?? Problems.CurrentProblem.Day,
		Recursive = false,
		Validators = {
			result => {
				if (!result.Implicit && result.GetValue(All)) {
					result.AddError("Cannot specify a day when 'all' is specified");
				}
			},
			result => {
				if (result.Implicit) {
					return;
				}

				var year = result.GetValue(Year);

				if (!Problems.Years.Contains(year)) {
					return;
				}

				var day = result.GetValueOrDefault<int>();

				if (!Problems.GetProblems(year).ContainsKey(day)) {
					result.AddError($"No problem exists for year {year} day {day}");
				}
			}
		}
	};
}
