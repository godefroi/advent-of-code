namespace AdventOfCode;

public record ProblemMetadata
{
	public required int Year { get; init; }

	public required int Day { get; init; }

	public required string Path { get; init; }

	public required Type Problem { get; init; }

	public Type? Benchmarks { get; init; }

	public required Func<ProblemInput, object> Main { get; init; }
}
