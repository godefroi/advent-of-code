using System.Diagnostics;

namespace AdventOfCode;

public abstract record ProblemMetadata
{
	public required int Year { get; init; }

	public required int Day { get; init; }

	public required string Path { get; init; }

	public required Type Problem { get; init; }

	public Type? Benchmarks { get; init; }

	public abstract object? Execute(ProblemInput input);

	public abstract (TimeSpan Elapsed, object? Output) Time(ProblemInput input, int warmups, int executions);

	public static ProblemMetadata Create<T>(int year, int day, string path, Type problemType, Type? benchmarks, Func<ProblemInput, T> main) =>
		new ProblemMetadata<T>() {
			Year = year,
			Day = day,
			Path = path,
			Problem = problemType,
			Benchmarks = benchmarks,
			Main = main,
		};
}

public sealed record ProblemMetadata<T> : ProblemMetadata
{
	public required Func<ProblemInput, T> Main { get; init; }

	public override object? Execute(ProblemInput input) => Main(input);

	public override (TimeSpan Elapsed, object? Output) Time(ProblemInput input, int warmups, int executions)
	{
		T? output = default;
		var deleg = Main;

		// run the warmups
		for (var i = 0; i < warmups; i++) {
			output = deleg(input);
		}

		var start = Stopwatch.GetTimestamp();

		// run the executions
		for (var i = 0; i < executions; i++) {
			output = deleg(input);
		}

		var elapsed = Stopwatch.GetElapsedTime(start);

		return (elapsed, output);
	}
}