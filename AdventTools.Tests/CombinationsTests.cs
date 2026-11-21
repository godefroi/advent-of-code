namespace AdventOfCode;

public class CombinationsEnumeratorTests
{
	[Test]
	public async Task EnumeratorWorks()
	{
		var testData   = Enumerable.Range(1, 9).ToArray();
		var combosGen  = new List<(int, int)>();
		var combosIter = new List<(int, int)>();

		Tools.GenerateCombinations(testData, 2, (items, indices, _) => {
			combosGen.Add((items[indices[0]], items[indices[1]]));
		});

		foreach (var combo in testData.EnumerateCombinations(2)) {
			combosIter.Add((combo[0], combo[1]));
		}

		await Assert.That(combosIter).IsEquivalentTo(combosGen);
	}
}

public class PowerSetEnumeratorTests
{
	[Test]
	public async Task EnumeratorWorks()
	{
		var testData = new[] { "A", "B", "C" };
		var expectedSets = new[] {
			Array.Empty<string>(),
			["A"],
			["B"],
			["C"],
			["A", "B"],
			["A", "C"],
			["B", "C"],
			["A", "B", "C"]
		};
		var actualSets = new List<string[]>();

		foreach (var items in testData.EnumeratePowerSet()) {
			actualSets.Add([.. items.ToArray().Order()]);
		}

		actualSets.Sort(CompareArrays);

		await Assert.That(actualSets).IsEquivalentTo(expectedSets);
	}

	private static int CompareArrays(string[] left, string[] right)
	{
		var minLength = Math.Min(left.Length, right.Length);

		// Compare element by element up to the minimum length
		for (var i = 0; i < minLength; i++) {
			var elementComparison = left[i].CompareTo(right[i]);

			if (elementComparison != 0) {
				return elementComparison;
			}
		}

		// If all compared elements are equal, the shorter array comes first
		return left.Length.CompareTo(right.Length);
	}
}
