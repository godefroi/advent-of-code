using System.Net;

namespace AdventOfCode;

public class ProblemInput(ProblemMetadata problem)
{
	private char[]? _charsInput;
	private string? _stringInput;
	private string[]? _stringsInput;
	private readonly ProblemMetadata _problem = problem;

	public char[] Chars => _charsInput!;

	public string String => _stringInput!;

	public string[] Strings => _stringsInput!;

	public async Task LoadInput(string inputName)
	{
		var inputFilename = Path.Combine(_problem.Path, inputName);

		if (!File.Exists(inputFilename)) {
			await DownloadInput(_problem, inputFilename);
		}

		// yeah, it's not ideal, but it's the only way to be fair
		_stringInput  = await File.ReadAllTextAsync(inputFilename);
		_stringsInput = await File.ReadAllLinesAsync(inputFilename);
		_charsInput   = [.. _stringInput, '\n'];
		// NOTE NOTE NOTE we append a \n here, because we stripped it off in
		// DownloadInput(); that's probably not ideal, but I don't really wanna
		// go through and rework all the problems, so here we stand... at least
		// problems written for char[] will be correct.
	}

	public static async Task DownloadInput(int year, int day, string fileName)
	{
		var session = Environment.GetEnvironmentVariable("AOC_SESSION");

		if (string.IsNullOrWhiteSpace(session)) {
			throw new InvalidOperationException("Set the AOC_SESSION environment variable.");
		} else if (session.StartsWith("session=", StringComparison.InvariantCultureIgnoreCase)) {
			session = session["session=".Length..];
		}

		var cc = new CookieContainer();

		cc.Add(new Cookie("session", session, "/", "adventofcode.com"));

		using var handler = new HttpClientHandler() { CookieContainer = cc };
		using var hc      = new HttpClient(handler);

		File.WriteAllText(fileName, (await hc.GetStringAsync($"https://adventofcode.com/{year}/day/{day}/input")).TrimEnd('\n'));
	}

	private static Task DownloadInput(ProblemMetadata problem, string fileName)
		=> DownloadInput(problem.Year, problem.Day, fileName);
}
