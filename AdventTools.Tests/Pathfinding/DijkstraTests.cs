using static AdventOfCode.Pathfinding.Dijkstra;

namespace AdventOfCode;

public class DijkstraTests
{
	[Test]
	public async Task SimpleDistanceFindingWorks()
	{
		// ...
		// ...
		// ...
		Func<Coordinate, IEnumerable<Coordinate>> findAdjacentNodes = from => {
			return from switch {
				//            N       S       E       W
				(1, 1) => [         (1, 2), (2, 1)         ],
				(1, 2) => [ (1, 1), (1, 3), (2, 2)         ],
				(1, 3) => [ (1, 2),         (2, 3)         ],

				(2, 1) => [         (2, 2), (3, 1), (1, 1) ],
				(2, 2) => [ (2, 1), (2, 3), (3, 2), (1, 2) ],
				(2, 3) => [ (2, 2),         (3, 3), (1, 3) ],

				(3, 1) => [         (3, 2),         (2, 1) ],
				(3, 2) => [ (3, 1), (3, 3),         (2, 2) ],
				(3, 3) => [ (3, 2),                 (2, 3) ],

				_ => throw new InvalidOperationException(),
			};
		};

		var distances = FindDistances((2, 2), findAdjacentNodes);

		await Assert.That(distances.OrderBy(d => d.Key.Y).ThenBy(d => d.Key.X)).IsEquivalentTo([
			KeyValuePair.Create(new Coordinate(1, 1), 2f),
			KeyValuePair.Create(new Coordinate(2, 1), 1f),
			KeyValuePair.Create(new Coordinate(3, 1), 2f),
			KeyValuePair.Create(new Coordinate(1, 2), 1f),
			KeyValuePair.Create(new Coordinate(2, 2), 0f),
			KeyValuePair.Create(new Coordinate(3, 2), 1f),
			KeyValuePair.Create(new Coordinate(1, 3), 2f),
			KeyValuePair.Create(new Coordinate(2, 3), 1f),
			KeyValuePair.Create(new Coordinate(3, 3), 2f),
		]);
	}
}
