namespace AdventOfCode;

public class Dijkstra
{
	public static IReadOnlyDictionary<N, float> FindDistances<N>(N start, Func<N, IEnumerable<N>> findAdjacentNodes, float maxDist = float.MaxValue) where N : notnull, IEquatable<N>
	{
		var dist     = new ScoreSet<N>();
		var queue    = new PriorityQueue<N, float>();
		var queueSet = new HashSet<N>();
		var cameFrom = new Dictionary<N, N>();

		dist[start] = 0;

		queue.Enqueue(start, dist[start]);
		queueSet.Add(start);

		while (queue.TryDequeue(out var current, out _)) {
			queueSet.Remove(current);

			foreach (var neighbor in findAdjacentNodes(current)) {
				var alt = dist[current] + 1; // the +1 here is the "distance between current and neighbor"

				// ignore anything with a higher distance than maxDist
				if (alt > maxDist) {
					continue;
				}

				if (alt < dist[neighbor]) {
					dist[neighbor]     = alt;
					cameFrom[neighbor] = current;

					if (!queueSet.Contains(neighbor)) {
						queue.Enqueue(neighbor, alt);
						queueSet.Add(neighbor);
					}
				}
			}
		}

		return dist.AsReadOnly();
	}
}
