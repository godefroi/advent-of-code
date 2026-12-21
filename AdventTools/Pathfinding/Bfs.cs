namespace AdventOfCode.Pathfinding;

public static class Bfs
{
	public static int? CountSteps<NodeType>(NodeType startNode, Func<NodeType, bool> isGoal, Func<NodeType, IEnumerable<NodeType>> findAdjacentNodes) where NodeType : notnull, IEquatable<NodeType>
		=> CountSteps(startNode, isGoal, findAdjacentNodes, EqualityComparer<NodeType>.Default);

	public static int? CountSteps<NodeType>(NodeType startNode, Func<NodeType, bool> isGoal, Func<NodeType, IEnumerable<NodeType>> findAdjacentNodes, IEqualityComparer<NodeType> equalityComparer) where NodeType : notnull
	{
		var queue   = new Queue<(NodeType Node, int Depth)>();
		var visited = new HashSet<NodeType>(equalityComparer);

		queue.Enqueue((startNode, 0));
		visited.Add(startNode);

		while (queue.TryDequeue(out var item)) {
			if (isGoal(item.Node)) {
				return item.Depth;
			}

			foreach (var adjacent in findAdjacentNodes(item.Node)) {
				if (visited.Add(adjacent)) {
					queue.Enqueue((adjacent, item.Depth + 1));
				}
			}
		}

		return null;
	}

	public static int? CountSteps<TGraph, TNode>(TGraph graph, TNode start, Span<TNode> adjacentBuffer) where TGraph : IGraph<TNode>, allows ref struct where TNode : notnull
	{
		var queue   = new Queue<(TNode Node, int Depth)>();
		var visited = new HashSet<TNode>();

		queue.Enqueue((start, 0));
		visited.Add(start);

		while (queue.TryDequeue(out var item)) {
			if (graph.IsGoal(item.Node)) {
				return item.Depth;
			}

			var aCnt = graph.FindAdjacent(item.Node, adjacentBuffer);

			for (var i = 0; i < aCnt; i++) {
				if (visited.Add(adjacentBuffer[i])) {
					queue.Enqueue((adjacentBuffer[i], item.Depth + 1));
				}
			}
		}

		return null;
	}

	public static Stack<NodeType>? FindPath<NodeType>(NodeType startNode, Func<NodeType, bool> isGoal, Func<NodeType, IEnumerable<NodeType>> findAdjacentNodes) where NodeType : notnull, IEquatable<NodeType>
		=> FindPath(startNode, isGoal, findAdjacentNodes, EqualityComparer<NodeType>.Default);

	public static Stack<NodeType>? FindPath<NodeType>(NodeType startNode, Func<NodeType, bool> isGoal, Func<NodeType, IEnumerable<NodeType>> findAdjacentNodes, IEqualityComparer<NodeType> equalityComparer) where NodeType : notnull
	{
		var queue   = new Queue<NodeType>();
		var parents = new Dictionary<NodeType, NodeType>(equalityComparer);

		queue.Enqueue(startNode);
		parents.Add(startNode, startNode);

		while (queue.TryDequeue(out var node)) {
			if (isGoal(node)) {
				var path = new Stack<NodeType>();
				for (var n = node; !equalityComparer.Equals(n, startNode); n = parents[n]) {
					path.Push(n);
				}
				path.Push(startNode);
				return path;
			}

			foreach (var adjacent in findAdjacentNodes(node)) {
				if (parents.TryAdd(adjacent, node)) {
					queue.Enqueue(adjacent);
				}
			}
		}

		return null;
	}

	public static ISet<NodeType> FindReachable<NodeType>(NodeType startNode, int maxDepth, Func<NodeType, IEnumerable<NodeType>> findAdjacentNodes) where NodeType : notnull, IEquatable<NodeType>
		=> FindReachable(startNode, maxDepth, findAdjacentNodes, EqualityComparer<NodeType>.Default);

	public static ISet<NodeType> FindReachable<NodeType>(NodeType startNode, int maxDepth, Func<NodeType, IEnumerable<NodeType>> findAdjacentNodes, IEqualityComparer<NodeType> equalityComparer) where NodeType: notnull
	{
		var queue   = new Queue<(NodeType Node, int Depth)>();
		var visited = new HashSet<NodeType>(equalityComparer);

		queue.Enqueue((startNode, 0));
		visited.Add(startNode);

		while (queue.TryDequeue(out var item)) {
			if (item.Depth >= maxDepth) {
				// break here only works because BFS dequeues in non-decreasing depth order; if it didn't
				// we would have to use continue instead
				break;
			}

			foreach (var adjacent in findAdjacentNodes(item.Node)) {
				if (visited.Add(adjacent)) {
					queue.Enqueue((adjacent, item.Depth + 1));
				}
			}
		}

		return visited;
	}
}
