using System.CommandLine;
using System.CommandLine.Parsing;
using System.Diagnostics;
using AdventOfCode.Commands;

namespace AdventOfCode;

public static class Problems
{
	private readonly static Dictionary<int, IReadOnlyDictionary<int, ProblemMetadata>> _problems = new() {
		{ 2016, Year2016.Problems.All },
		{ 2019, Year2019.Problems.All },
		{ 2020, Year2020.Problems.All },
		{ 2021, Year2021.Problems.All },
		{ 2022, Year2022.Problems.All },
		{ 2023, Year2023.Problems.All },
		{ 2024, Year2024.Problems.All },
		{ 2025, Year2025.Problems.All },
		{ 2026, Year2026.Problems.All },
	};

	private readonly static Lazy<IReadOnlyDictionary<int, ProblemMetadata>> _currentYearProblems = new(() => _problems.OrderByDescending(p => p.Key).First(p => p.Value.Count > 0).Value);

	private readonly static Lazy<ProblemMetadata> _currentProblem = new(() => _currentYearProblems.Value[_currentYearProblems.Value.Keys.Max()]);

	public static IReadOnlyDictionary<int, ProblemMetadata> CurrentYear => _currentYearProblems.Value;

	public static ProblemMetadata CurrentProblem => _currentProblem.Value;

	public static IEnumerable<int> Years => _problems.Keys;

	public static IReadOnlyDictionary<int, ProblemMetadata> GetProblems(int year) => _problems[year];

	/// <remarks>
	/// Problems may be specified in the following ways:
	/// - All problems. In this case, we'll have neither a year nor a day.
	///	- All problems for a specific year. In this case, we'll have a year but not a day.
	///	- A specific problem. In this case, we'll have both a year and a day.
	///
	///	We have three ways to specify the various inputs to this calculation:
	///	- We can directly specify the input using the command line
	///	- We can specify the input (in some cases) using environment variables
	///	- We can allow the input to take its default value
	/// </remarks>
	public static ProblemMetadata[] GetProblems(ParseResult parseResult)
	{
		var yearResult = parseResult.GetResult(Options.Year);
		var dayResult  = parseResult.GetResult(Options.Day);
		var allResult  = parseResult.GetResult(Options.All);

		if (yearResult == null || dayResult == null || allResult == null) {
			throw new UnreachableException();
		}

		// "default" means "current, but not explicitly specified"
		// Precedence is explicit (via option) > explicit (via env) > default

		static (T Value, int SpecificationLevel) GetValue<T>(OptionResult optionResult, T? envValue) where T : struct
		{
			if (!optionResult.Implicit) {
				return (optionResult.GetValueOrDefault<T>(), 2);
			} else if (envValue != null) {
				return (optionResult.GetValueOrDefault<T>(), 1);
			} else {
				return (optionResult.GetValueOrDefault<T>(), 0);
			}
		}

		// if year is explicit (and true) and day is explicit, then we specified an exact day
		// if year is explicit (and true) but day is default, then we specified a whole year
		// if year is default and day is explicit, then we specified an exact day (in the default year)
		// if year is default and day is default, then we specified an exact day (default day in default year)

		var (year, yearLevel) = GetValue(yearResult, Options.EnvYear);
		var (day,  dayLevel)  = GetValue(dayResult,  Options.EnvDay);
		var (all,  _)         = GetValue(allResult,  default(bool?));

		if (all) {
			if (yearLevel == 2) {
				// all was specified, year was specified, we're doing a whole year
				return [.. GetProblems(year).Values.OrderBy(p => p.Day)];
			} else {
				// if you do all, you have to be really explicit on year, or we do
				// all years
				return [.. Years
					.Select(GetProblems)
					.SelectMany(p => p.Values)
					.OrderBy(p => p.Year)
					.ThenBy(p => p.Day)
					.ToArray()];
			}
		} else {
			// if you explicitly specified a year but didn't explicitly specify a day
			// then we'll do all for that year
			if (yearLevel >= 1 && dayLevel < yearLevel) {
				return [.. GetProblems(year).Values.OrderBy(p => p.Day)];
			}

			// otherwise, we're doing a specific day
			var yearProblems = GetProblems(year);

			if (!yearProblems.TryGetValue(day, out var problem)) {
				throw new InvalidOperationException($"The specified problem, year {year} day {day} was not found.");
			}

			return [problem];
		}
	}
}
