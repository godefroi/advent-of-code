using System.Buffers;

namespace AdventOfCode.Year2026.Day09;

public class Problem
{
	private readonly static SearchValues<char> _traces = SearchValues.Create(['|', '-', 'F', '7', 'L', 'J']);

	public static (long, long) Execute(char[] input)
	{
		var width   = input.IndexOf('\n');
		var height  = input.Length / (width + 1); // +1 because of the \n between rows
		var chainEnds = new int[input.Length];

		var topLeftPos  = IndexFor(0, 0, width);
		var topRightPos = IndexFor(width - 1, 0, width);
		var botLeftPos  = IndexFor(0, height - 1, width);
		var botRightPos = IndexFor(width - 1, height - 1, width);

		if (input[topLeftPos] != '#') {
			input[topLeftPos] = 'F';
		}

		if (input[topRightPos] != '#') {
			input[topRightPos] = '7';
		}

		if (input[botLeftPos] != '#') {
			input[botLeftPos] = 'L';
		}

		if (input[botRightPos] != '#') {
			input[botRightPos] = 'J';
		}

		FindChains(input, chainEnds, width, height);
		PropagateTraces(input, chainEnds, width, height);
		//Console.WriteLine(new string(input).ReplaceLineEndings());

		return (PrintTime(input, width, height), Part2(input, chainEnds, width, height));
	}

	private static long Part2(char[] board, int[] chainEnds, int width, int height)
	{
		// for part 2; a depth-first search of the solution space, systematically
		// setting one unknown trace, filling out everything that can be filled out,
		// then checking whether the solution holds
		var stack     = new Stack<(char[] Board, int[] Chains)>();
		var boardPool = ArrayPool<char>.Create();
		var chainPool = ArrayPool<int>.Create();
		var solution  = -1L;

		// buffer to hold the plausible traces
		Span<char> buffer = stackalloc char[6];

		// make a copy of the input and push it onto the stack
		var origBoard  = boardPool.Rent(board.Length);
		var origChains = chainPool.Rent(board.Length);
		Array.Copy(board, origBoard, board.Length);
		Array.Copy(chainEnds, origChains, board.Length);
		stack.Push((origBoard, origChains));

		while (solution == -1) {
			// pop an item off the stack, see if it's the solution; if it isn't, then
			// push all the "adjacent" nodes onto the stack
			if (!stack.TryPop(out var state)) {
				throw new InvalidOperationException("Unable to find a solution");
			}

			var cur = state.Board.AsSpan()[..board.Length];

			if (IsCompleteSolution(cur, width)) {
				solution = PrintTime(cur, width, height);
				boardPool.Return(state.Board);
				chainPool.Return(state.Chains);
				break;
			}

			// not the solution; push the "adjacent" nodes onto the stack
			var emptyPos  = cur.IndexOf('.');
			var plausible = PlausibleTracesFor(cur, emptyPos, width, buffer);

			for (var i = 0; i < plausible; i++) {
				// make a new board/chains for the new state
				var nextBoard  = boardPool.Rent(board.Length);
				var nextChains = chainPool.Rent(board.Length);
				Array.Copy(state.Board, nextBoard, board.Length);
				Array.Copy(state.Chains, nextChains, board.Length);

				// update the board
				var (x, y) = CoordinatesFor(emptyPos, width);
				nextBoard[emptyPos] = buffer[i];
				var loopClosed = ConnectChains(nextBoard, nextChains, buffer[i], x, y, width);

				if (loopClosed && nextBoard.AsSpan()[..board.Length].IndexOf('.') > -1) {
					// this board is a dead-end, no need to go further
					boardPool.Return(nextBoard);
					chainPool.Return(nextChains);
					continue;
				}

				loopClosed = PropagateTraces(nextBoard, nextChains, width, height);

				if (loopClosed && nextBoard.AsSpan()[..board.Length].IndexOf('.') > -1) {
					// this board is a dead-end, no need to go further
					boardPool.Return(nextBoard);
					chainPool.Return(nextChains);
					continue;
				}

				// push the state onto the stack
				stack.Push((nextBoard, nextChains));
			}

			// return this array to the pool
			boardPool.Return(state.Board);
			chainPool.Return(state.Chains);
		}

		// return all the arrays in the stack
		while (stack.TryPop(out var state)) {
			boardPool.Return(state.Board);
			chainPool.Return(state.Chains);
		}

		return solution;
	}

	private static bool PropagateTraces(char[] board, int[] chainEnds, int width, int height)
	{
		var changed = true;

		while (changed) {
			changed = false;

			for (var y = 0; y < height; y++) {
				for (var x = 0; x < width; x++) {
					var herePos = IndexFor(x, y, width);
					var here = board[herePos];

					// if we already know this position, skip it
					if (here != '.') {
						continue;
					}

					// traces connect in exactly two directions; thus, if the traces
					// in exactly two of the cardinal directions connect here, we
					// know what this one should be
					var newChar = FindChar(board, x, y, width);

					if (newChar == '.') {
						continue;
					}

					changed = true;
					board[herePos] = newChar;

					// if we closed a loop, then either we're done, or this board is
					// a dead-end; either way, we don't need to go further.
					if (ConnectChains(board, chainEnds, newChar, x, y, width)) {
						return true;
					}
				}
			}
		}

		return false;
	}

	private static bool ConnectChains(char[] board, int[] chainEnds, char newChar, int x, int y, int width)
	{
		// update the chainEnds
		var loopClosed = false;
		var coordUp    = new Coordinate(x, y - 1);
		var coordDown  = new Coordinate(x, y + 1);
		var coordLeft  = new Coordinate(x - 1, y);
		var coordRight = new Coordinate(x + 1, y);

		var (connB, connC) = newChar switch {
			'J' => (coordUp, coordLeft),
			'L' => (coordUp, coordRight),
			'7' => (coordDown, coordLeft),
			'F' => (coordDown, coordRight),
			'|' => (coordUp, coordDown),
			'-' => (coordLeft, coordRight),
			_ => (Coordinate.Empty, Coordinate.Empty),
		};

		var idxB = IndexFor(connB.X, connB.Y, width);
		var idxC = IndexFor(connC.X, connC.Y, width);
		var idxA = chainEnds[idxB];
		var idxD = chainEnds[idxC];
		var idxN = IndexFor(x, y, width);

		if (board[idxB] != '.' && board[idxC] != '.') {
			if (idxA == idxC) {
				// we're closing a loop
				// --->BnC<---
				chainEnds[idxB] = -1;
				chainEnds[idxC] = -1;
				chainEnds[idxN] = -1; // it probably already is?
				loopClosed = true;
			} else {
				// we're going to connect two chains here
				// A<---->BnC<---->D becomes A<------------->D
				// chainEnds[B] will be A and chainEnds[C] will be D
				// so, we need to make these changes:
				//   chainEnds[B] => -1
				//   chainEnds[C] => -1
				//   chainEnds[A] => D
				//   chainEnds[D] => A
				chainEnds[idxB] = -1;
				chainEnds[idxC] = -1;
				chainEnds[idxA] = idxD;
				chainEnds[idxD] = idxA;
			}
		} else if (board[idxB] != '.') {
			// just extend the chain represented by connB
			// A<---->Bn becomes A<----->n
			// chainEnds[A] will be n and chainEnds[n] will be A
			// so, we need to make these changes:
			//   chainEnds[B] => -1
			//   chainEnds[A] => n
			//   chainEnds[n] => A
			chainEnds[idxB] = -1;
			chainEnds[idxA] = idxN;
			chainEnds[idxN] = idxA;
		} else if (board[idxC] != '.') {
			// just extend the chain represented by connC
			// nC<---->D becomes n<----->D
			// so, we need to make these changes:
			//   chainEnds[C] => -1
			//   chainEnds[D] => n
			//   chainEnds[n] => D
			chainEnds[idxC] = -1;
			chainEnds[idxD] = idxN;
			chainEnds[idxN] = idxD;
		} else {
			// a whole new chain, consisting only of this trace
			chainEnds[idxN] = idxN;
		}

		return loopClosed;
	}

	private static int IndexFor(int x, int y, int width)
		=> (y * (width + 1)) + x; // +1 because of the \n between the rows

	private static Coordinate CoordinatesFor(int index, int width)
		=> (index % (width + 1), index / (width + 1));

	private static char CharAt(ReadOnlySpan<char> input, int x, int y, int width)
	{
		var targetPos = IndexFor(x, y, width);

		if (targetPos < 0 || targetPos >= input.Length) {
			return '\0';
		} else {
			return input[IndexFor(x, y, width)];
		}
	}

	private static char FindChar(char[] input, int x, int y, int width)
	{
		var upChar    = CharAt(input, x,     y - 1, width);
		var downChar  = CharAt(input, x,     y + 1, width);
		var leftChar  = CharAt(input, x - 1, y,     width);
		var rightChar = CharAt(input, x + 1, y,     width);
		var connUp    = upChar == 'F' || upChar == '7' || upChar == '|';
		var connDown  = downChar == 'L' || downChar == 'J' || downChar == '|';
		var connLeft  = leftChar == 'F' || leftChar == 'L' || leftChar == '-';
		var connRight = rightChar == '7' || rightChar == 'J' || rightChar == '-';

		// we're doing no checking for invalid states here because it would make
		// this code more verbose and messy and I don't like that

		// the easy (obvious) cases where we have two pending connections
		if (connUp && connLeft) {
			return 'J';
		} else if (connUp && connRight) {
			return 'L';
		} else if (connDown && connLeft) {
			return '7';
		} else if (connDown && connRight) {
			return 'F';
		} else if (connUp && connDown) {
			return '|';
		} else if (connLeft && connRight) {
			return '-';
		}

		var potentialUp    = upChar == '.' || connUp;
		var potentialDown  = downChar == '.' || connDown;
		var potentialLeft  = leftChar == '.' || connLeft;
		var potentialRight = rightChar == '.' || connRight;

		if (potentialUp && potentialLeft && !(potentialRight || potentialDown)) {
			return 'J';
		} else if (potentialUp && potentialRight && !(potentialLeft || potentialDown)) {
			return 'L';
		} else if (potentialDown && potentialLeft && !(potentialUp || potentialRight)) {
			return '7';
		} else if (potentialDown && potentialRight && !(potentialLeft || potentialUp)) {
			return 'F';
		} else if (potentialUp && potentialDown && !(potentialLeft || potentialRight)) {
			return '|';
		} else if (potentialLeft && potentialRight && !(potentialUp || potentialDown)) {
			return '-';
		}

		// we don't know what this is yet
		return '.';
	}

	private static long PrintTime(ReadOnlySpan<char> input, int width, int height)
	{
		var ret = 0L;

		for (var y = 0; y < height; y++) {
			for (var x = 0; x < width; x++) {
				ret += (1 + (x * 1000) + y) * CharAt(input, x, y, width) switch {
					'|' => 2,
					'-' => 3,
					'F' => 5,
					'7' => 7,
					'L' => 11,
					'J' => 13,
					_ => 0,
				};
			}
		}

		return ret;
	}

	private static bool IsCompleteSolution(ReadOnlySpan<char> input, int width)
	{
		// easy case: if any traces are unknown, it's not a solution
		if (input.IndexOf('.') > -1) {
			return false;
		}

		// otherwise, count the traces on the board so we can be sure
		// we visited all of them
		var traceCount = input.CountAny(_traces);

		// pick the first trace in the top-left corner (index 0), follow it
		// around (counting as we go), and if we (a) end up where we started
		// and (b) hit every trace, then the solution is complete
		var prev  = new Coordinate(0, 0);
		var cur   = new Coordinate(1, 0);
		var count = 1;

		while (cur != (0, 0) && cur != Coordinate.Empty) {
			(prev, cur) = (cur, Follow(input, width, cur, prev));
			count++;
		}

		return count == traceCount;
	}

	private static (Coordinate One, Coordinate Two) Adjacent(ReadOnlySpan<char> board, int width, Coordinate pos)
	{
		var thisChar = board[IndexFor(pos.X, pos.Y, width)];
		var sPos     = 0;

		Span<Coordinate> positions = [Coordinate.Empty, Coordinate.Empty];

		// if this char connects above, check it
		if (thisChar == '|' || thisChar == 'J' || thisChar == 'L') {
			var aboveChar = CharAt(board, pos.X, pos.Y - 1, width);
			if (aboveChar == '|' || aboveChar == '7' || aboveChar == 'F') {
				positions[sPos++] = (pos.X, pos.Y - 1);
			}
		}

		// if this char connects below, check it
		if (thisChar == '|' || thisChar == '7' || thisChar == 'F') {
			var belowChar = CharAt(board, pos.X, pos.Y + 1, width);
			if (belowChar == '|' || belowChar == 'J' || belowChar == 'L') {
				positions[sPos++] = (pos.X, pos.Y + 1);
			}
		}

		// check left
		if (thisChar == '-' || thisChar == 'J' || thisChar == '7') {
			var leftChar = CharAt(board, pos.X - 1, pos.Y, width);
			if (leftChar == '-' || leftChar == 'F' || leftChar == 'L') {
				positions[sPos++] = (pos.X - 1, pos.Y);
			}
		}

		// check right
		if (thisChar == '-' || thisChar == 'F' || thisChar == 'L') {
			var rightChar = CharAt(board, pos.X + 1, pos.Y, width);
			if (rightChar == '-' || rightChar == '7' || rightChar == 'J') {
				positions[sPos++] = (pos.X + 1, pos.Y);
			}
		}

		return (positions[0], positions[1]);
	}

	private static Coordinate Follow(ReadOnlySpan<char> board, int width, Coordinate position, Coordinate previous)
	{
		var (c1, c2) = Adjacent(board, width, position);

		if (c1 != previous) {
			return c1;
		} else if (c2 != previous) {
			return c2;
		}

		// end of the line, buddy
		return Coordinate.Empty;
	}

	private static int PlausibleTracesFor(ReadOnlySpan<char> input, int index, int width, Span<char> buffer)
	{
		if (index == -1) {
			return 0;
		}

		var (x, y)    = CoordinatesFor(index, width);
		var upChar    = CharAt(input, x,     y - 1, width);
		var downChar  = CharAt(input, x,     y + 1, width);
		var leftChar  = CharAt(input, x - 1, y,     width);
		var rightChar = CharAt(input, x + 1, y,     width);
		var connUp    = upChar == 'F' || upChar == '7' || upChar == '|';
		var connDown  = downChar == 'L' || downChar == 'J' || downChar == '|';
		var connLeft  = leftChar == 'F' || leftChar == 'L' || leftChar == '-';
		var connRight = rightChar == '7' || rightChar == 'J' || rightChar == '-';
		var cnt       = 0;

		// the easy (obvious) cases where we have two pending connections
		if (connUp && connLeft) {
			buffer[0] = 'J';
			return 1;
		} else if (connUp && connRight) {
			buffer[0] = 'L';
			return 1;
		} else if (connDown && connLeft) {
			buffer[0] = '7';
			return 1;
		} else if (connDown && connRight) {
			buffer[0] = 'F';
			return 1;
		} else if (connUp && connDown) {
			buffer[0] = '|';
			return 1;
		} else if (connLeft && connRight) {
			buffer[0] = '-';
			return 1;
		}

		if (connUp) {
			if (downChar == '.') {
				buffer[cnt++] = '|';
			}
			if (leftChar == '.') {
				buffer[cnt++] = 'J';
			}
			if (rightChar == '.') {
				buffer[cnt++] = 'L';
			}
		}

		if (connDown) {
			if (upChar == '.') {
				buffer[cnt++] = '|';
			}
			if (leftChar == '.') {
				buffer[cnt++] = '7';
			}
			if (rightChar == '.') {
				buffer[cnt++] = 'F';
			}
		}

		if (connLeft) {
			if (upChar == '.') {
				buffer[cnt++] = 'J';
			}
			if (downChar == '.') {
				buffer[cnt++] = '7';
			}
			if (rightChar == '.') {
				buffer[cnt++] = '-';
			}
		}

		if (connRight) {
			if (upChar == '.') {
				buffer[cnt++] = 'L';
			}
			if (downChar == '.') {
				buffer[cnt++] = 'F';
			}
			if (leftChar == '.') {
				buffer[cnt++] = '-';
			}
		}

		// note that we didn't cover the "nothing points in" case (which would allow *everything*)
		// but we don't need to because of how we set up our boards (we propagate first and pick
		// the first '.' cell)

		return cnt;
	}

	private static void FindChains(ReadOnlySpan<char> board, Span<int> chainEnds, int width, int height)
	{
		var traces = new HashSet<Coordinate>(width * height);

		chainEnds.Fill(-1); // initialize to something non-valid

		for (var y = 0; y < height; y++) {
			for (var x = 0; x < width; x++) {
				var pos = (x, y);
				var posChar = CharAt(board, x, y, width);

				// if we've already examined this position, then we can get out early
				// or if it's not a trace, we don't need to examine this position at all
				if (traces.Contains(pos) || posChar == '#' || posChar == '.') {
					continue;
				}

				var (prev, _) = Adjacent(board, width, pos);

				// it *is* possible (and our input has them) to have single-trace "chains"
				if (prev == Coordinate.Empty) {
					chainEnds[IndexFor(pos.x, pos.y, width)] = IndexFor(pos.x, pos.y, width);
					traces.Add(pos);
					continue;
				}

				// otherwise, follow this chain to one end
				// NOTE NOTE NOTE this will follow a loop forever and hang
				while (true) {
					var next = Follow(board, width, pos, prev);

					// if there's no "next", we're at the end
					if (next == Coordinate.Empty) {
						break;
					}

					// otherwise, move on
					(pos, prev) = (next, pos);
				}

				// remember the start of the chain
				var start = IndexFor(pos.x, pos.y, width);
				traces.Add(pos);

				// swap pos and prev so we can trace the chain the other way
				(pos, prev) = (prev, pos);

				// and then back to the other end
				while (true) {
					var next = Follow(board, width, pos, prev);

					// if there's no "next", we're at the end
					if (next == Coordinate.Empty) {
						break;
					}

					// otherwise, move on
					(pos, prev) = (next, pos);

					// and keep track of where we've been
					traces.Add(prev);
				}

				// remember the end of the chain
				var end = IndexFor(pos.x, pos.y, width);
				traces.Add(pos);

				// now, record the chain in chainEnds; each end of the chain
				// points to the other end of the chain (to make it easy to
				// merge chains together later)
				chainEnds[start] = end;
				chainEnds[end] = start;
			}
		}
	}

	[Test]
	[Arguments(new char[] {'F', '-', '7', '\n', '|', '#', '|', '\n', 'L', '-', 'J', '\n'}, 50104L)]
	public async Task PrintTimeWorks(char[] input, long expected)
	{
		var width  = input.IndexOf('\n');
		var height = input.Length / (width + 1); // +1 because of the \n between rows

		await Assert.That(PrintTime(input, width, height)).IsEqualTo(expected);
	}

	[Test]
	[Arguments(new char[] {'F', '-', '7', '\n', '|', '#', '|', '\n', 'L', '-', 'J', '\n'})]
	public async Task CoordinateCalculationsWork(char[] input)
	{
		var width  = input.IndexOf('\n');
		var height = input.Length / (width + 1);

		for (var y = 0; y < height; y++) {
			for (var x = 0; x < width; x++) {
				var (cx, cy) = CoordinatesFor(IndexFor(x, y, width), width);
				await Assert.That(cx).IsEqualTo(x);
				await Assert.That(cy).IsEqualTo(y);
			}
		}
	}

	[Test]
	[Arguments(new char[] {'F', '-', '7', '\n', '|', '#', '|', '\n', 'L', '-', 'J', '\n'}, true)]
	[Arguments(new char[] {'F', '-', '7', '\n', '|', '#', '|', '\n', 'L', '#', 'J', '\n'}, false)]
	[Arguments(new char[] {'F', '-', '7', '\n', '|', '#', '|', '\n', 'L', '.', 'J', '\n'}, false)]
	//[Arguments(new char[] {'F', '-', '7', '\n', '#', '#', '|', '\n', 'L', '-', 'J', '\n'}, false)] // open chain covering every trace (invalid/error input)
	//[Arguments(new char[] {'F', 'F', '\n', 'L', 'J', '\n'}, false)]                                 // (1,0) doesn't connect back to (0,0) (invalid/error input)
	public async Task IsCompleteSolutionWorks(char[] input, bool isSolution)
	{
		await Assert.That(IsCompleteSolution(input, input.IndexOf('\n'))).IsEqualTo(isSolution);
	}

	[Test]
	[Arguments(new char[] {'F', '-', '.', '\n', '|', '#', '|', '\n', 'L', '-', '.', '\n'},
	           new int[] {-1, 9, -1, -1, -1, -1, 6, -1, -1, 1, -1, -1})]
	public async Task FindChainsWorks(char[] input, int[] expectedParents)
	{
		var width   = input.IndexOf('\n');
		var height  = input.Length / (width + 1);
		var parents = new int[input.Length];

		FindChains(input, parents, width, height);

		await Assert.That(parents).IsEquivalentTo(expectedParents);
	}
}
