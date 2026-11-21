namespace AdventOfCode;

public class AaTreeTests
{
	[Test]
	public async Task ContainsWorksCorrectly()
	{
		var t = new AaTree<int>();

		t.Insert(2);
		t.Insert(4);
		t.Insert(6);
		t.Insert(8);

		for (var i = 1; i < 10; i++) {
			await Assert.That(t.Contains(i)).IsEqualTo(i % 2 == 0);
		}
	}

	[Test]
	public async Task DeleteWorksCorrectly()
	{
		var t = new AaTree<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		for (var i = 1; i < 10; i++) {
			await Assert.That(t.Contains(i)).IsEqualTo(i % 2 != 0);
		}

		t.Delete(5);

		for (var i = 1; i < 10; i++) {
			await Assert.That(t.Contains(i)).IsEqualTo(i != 5 && i % 2 != 0);
		}
	}

	[Test]
	public async Task TraverseWorksCorrectly()
	{
		var t = new AaTree<int>();
		var s = new List<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);
		t.Delete(5);

		t.Traverse(v => {
			s.Add(v);
			return true;
		});

		await Assert.That(s).IsEquivalentTo([
			1, 3, 7, 9
		]);
	}

	[Test]
	public async Task TryFindSuccessorWorksCorrectly()
	{
		var t = new AaTree<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		var found = t.TryFindSuccessor(5, out var successor);

		await Assert.That(found).IsTrue();
		await Assert.That(successor).IsEqualTo(7);
	}

	[Test]
	public async Task TryFindSuccessorWorksWhenValueIsNotPresent()
	{
		var t = new AaTree<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		var found = t.TryFindSuccessor(10, out var successor);

		await Assert.That(found).IsFalse();
		await Assert.That(successor).IsDefault();
	}

	[Test]
	public async Task TryFindSuccessorWorksWhenSuccessorIsNotPresent()
	{
		var t = new AaTree<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		var found = t.TryFindSuccessor(9, out var successor);

		await Assert.That(found).IsFalse();
		await Assert.That(successor).IsDefault();
	}

	[Test]
	public async Task TryFindPredecessorWorksCorrectly()
	{
		var t = new AaTree<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		var found = t.TryFindPredecessor(5, out var successor);

		await Assert.That(found).IsTrue();
		await Assert.That(successor).IsEqualTo(3);
	}

	[Test]
	public async Task TryFindPredecessorWorksWhenValueIsNotPresent()
	{
		var t = new AaTree<int>();

		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		var found = t.TryFindPredecessor(1, out var successor);

		await Assert.That(found).IsFalse();
		await Assert.That(successor).IsDefault();
	}

	[Test]
	public async Task TryFindPredecessorWorksWhenPredecessorIsNotPresent()
	{
		var t = new AaTree<int>();

		t.Insert(1);
		t.Insert(3);
		t.Insert(5);
		t.Insert(7);
		t.Insert(9);

		var found = t.TryFindPredecessor(1, out var successor);

		await Assert.That(found).IsFalse();
		await Assert.That(successor).IsDefault();
	}
}
