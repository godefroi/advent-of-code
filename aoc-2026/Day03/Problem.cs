namespace AdventOfCode.Year2026.Day03;

public class Problem
{
	public static (long, long) Execute(char[] input)
	{
		var trees = new HashSet<Coordinate>(2048);
		var part1 = 0;
		var part2 = 0;

		var x = 0;
		var y = 0;

		for (var i = 0; i < input.Length; i++) {
			if (input[i] == '\n') {
				y++;
				x = 0;
				continue;
			} else if (input[i] == '#') {
				trees.Add((x, y));
			} 

			x++;
		}

		// the input is square, and our x got reset (\n at the end because we mangle our
		// input) so we're gonna take y-1 and make that our max for both dimensions

		foreach (var tree in trees) {
			// for every tree, find how many squares this tree is the top-left corner of
			for (var stride = 1; tree.X + stride < y && tree.Y + stride < y; stride++) {
				var topRight = (tree.X + stride, tree.Y);

				if (!trees.Contains(topRight)) {
					continue;
				}

				var botLeft  = (tree.X, tree.Y + stride);
				var botRight = (tree.X + stride, tree.Y + stride);
				if (trees.Contains(botLeft) && trees.Contains(botRight)) {
					part1++;
				}
			}
		}

		// so for part 2, I guess we start at every tree, and use every tree where x > tree.X
		// and y > tree.Y, then test for a square using the distance as the stride
		foreach (var tree in trees) {
			foreach (var topRight in trees) {
				var dX = topRight.X - tree.X;
				var dY = topRight.Y - tree.Y;

				// only interested in trees that could be the top right of the rotated
				// square; note that this IGNORES aligned squares, so we'll need to add
				// those back in; luckily, we already counted them...
				if (dX <= 0 || dY <= 0) {
					continue;
				}

				var botLeft  = (tree.X - dY, tree.Y + dX);
				var botRight = (topRight.X - dY, topRight.Y + dX);

				if (trees.Contains(botLeft) && trees.Contains(botRight)) {
					part2++;
				}
			}
		}

		return (part1, part2 + part1);
	}
}
