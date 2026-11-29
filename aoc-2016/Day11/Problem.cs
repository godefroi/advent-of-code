namespace AdventOfCode.Year2016.Day11;

public class Problem
{
	// the *real* limit here is 14; we run out of bits in a ulong after that
	private const int _maxElements = 10;
	private const int _floorCount = 4;

	private readonly record struct State(ulong Bits)
	{
		public static State Empty { get; } = new(0);

		public int ElementCount => (int)(Bits >> 60);

		public int ElevatorFloor => (int)(Bits & 0b11uL);

		public State Add(int elementIdx, bool isGenerator, int floor)
		{
			// add is just like move, but we also record the element count
			// in the leftmost four bits, so we can use those to know what
			// moves to generate
			var bits = Move(elementIdx, isGenerator, floor).Bits;
			var ecnt = Math.Max(elementIdx + 1, ElementCount);

			return new((bits & ~(0b1111uL << 60)) | ((ulong)(uint)ecnt << 60));
		}

		public State Move(int elementIdx, bool isGenerator, int floor)
		{
			var bitPos = BitPositionFor(elementIdx, isGenerator);
			return new((Bits & ~(0b11uL << bitPos)) | ((ulong)(uint)floor << bitPos));
		}

		public State MoveGenerator(int elementIdx, int floor) => Move(elementIdx, true, floor);

		public State MoveChip(int elementIdx, int floor) => Move(elementIdx, false, floor);

		public State MoveElevator(int floor) => new((Bits & ~0b11uL) | (uint)floor);

		public int FloorFor(int elementIdx, bool isGenerator) => (int)((Bits >> BitPositionFor(elementIdx, isGenerator)) & 0b11uL);

		public int FloorForGenerator(int elementIdx) => FloorFor(elementIdx, true);

		public int FloorForChip(int elementIdx) => FloorFor(elementIdx, false);

		public void GetItems(Span<int> chips, Span<int> generators, int elementCount)
		{
			for (var i = 0; i < elementCount; i++) {
				chips[i]      = FloorFor(i, false);
				generators[i] = FloorFor(i, true);
			}
		}

		/// <summary>
		/// Gets the bit position for a given item. Each pair is 4 bits; first 2 are the generator,
		/// second 2 are the microchip, all following the elevator which is the first 2 bits
		/// </summary>
		private static int BitPositionFor(int elementIndex, bool isGenerator) => (elementIndex * 4) + 2 + (isGenerator ? 0 : 2);
	}

	public static (long, long) Execute(string[] input)
	{
		var elements = new string?[_maxElements];
		var state    = State.Empty;

		for (var i = 0; i < input.Length; i++) {
			state = ParseFloor(state, i, input[i], elements);
		}

		// build a state that represents the goal for part 1; everything at floor 3
		var goal1 = Enumerable
			.Range(0, state.ElementCount)
			.Aggregate(state.MoveElevator(_floorCount - 1), (cur, idx) => cur.MoveChip(idx, _floorCount - 1).MoveGenerator(idx, _floorCount - 1));

		// set up the start state for part 2 while we have a p
		var nextE      = elements.IndexOf((string?)null);
		var part2State = state
			.Add(nextE, true, 0)
			.Add(nextE++, false, 0)
			.Add(nextE, true, 0)
			.Add(nextE, false, 0);

		// build a state that represents the goal for part 1; everything at floor 3
		var goal2 = Enumerable
			.Range(0, part2State.ElementCount)
			.Aggregate(part2State.MoveElevator(_floorCount - 1), (cur, idx) => cur.MoveChip(idx, _floorCount - 1).MoveGenerator(idx, _floorCount - 1));

		var moves1 = AStar.FindPath(state, goal1, FindMoves, (_, _) => 1.0f);
		var moves2 = AStar.FindPath(part2State, goal2, FindMoves, (_, _) => 1.0f);

		return ((moves1?.Count ?? 0) - 1, (moves2?.Count ?? 0) - 1);
	}

	private static IEnumerable<(State Node, float Weight)> FindMoves(State state)
	{
		// the rule is that a chip is protected when connected to its RTG (i.e. when it's
		// on the same floor as its RTG); thus, an unpowered chip can never be on a floor
		// with an RTG that is not the same element

		// the elevator can move two items, so each potential move can involve either one
		// or two items (and the chips and RTGs are each one item)

		// the elevator MUST move at least one item; it will not move when it is empty

		var eCnt   = state.ElementCount;
		var eFloor = state.ElevatorFloor;

		// for each 2-combination of items that are currently on this floor, move them
		// up (if we're not on the top floor) and down (if we're not on the bottom floor)

		// first, chip-chip combinations
		for (var i = 0; i < eCnt; i++) {
			if (state.FloorForChip(i) != eFloor) {
				continue;
			}

			for (var j = i; j < eCnt; j++) {
				if (state.FloorForChip(j) != eFloor) {
					continue;
				}

				if (eFloor > 0) {
					// move them down
					var destFloor = eFloor - 1;
					var downState = state.MoveElevator(destFloor).MoveChip(i, destFloor).MoveChip(j, destFloor);
					if (IsSafe(downState)) {
						yield return (downState, 1.0f);
					}
				}

				if (eFloor < _floorCount - 1) {
					// move them up
					var destFloor = eFloor + 1;
					var nextState = state.MoveElevator(destFloor).MoveChip(i, destFloor).MoveChip(j, destFloor);
					if (IsSafe(nextState)) {
						yield return (nextState, 1.0f);
					}
				}
			}
		}

		// next, rtg-rtg combinations
		for (var i = 0; i < eCnt; i++) {
			if (state.FloorForGenerator(i) != eFloor) {
				continue;
			}

			for (var j = i; j < eCnt; j++) {
				if (state.FloorForGenerator(j) != eFloor) {
					continue;
				}

				if (eFloor > 0) {
					// move them down
					var destFloor = eFloor - 1;
					var downState = state.MoveElevator(destFloor).MoveGenerator(i, destFloor).MoveGenerator(j, destFloor);
					if (IsSafe(downState)) {
						yield return (downState, 1.0f);
					}
				}

				if (eFloor < _floorCount - 1) {
					// move them up
					var destFloor = eFloor + 1;
					var nextState = state.MoveElevator(destFloor).MoveGenerator(i, destFloor).MoveGenerator(j, destFloor);
					if (IsSafe(nextState)) {
						yield return (nextState, 1.0f);
					}
				}
			}
		}

		// finally, chip-rtg combinations
		for (var i = 0; i < eCnt; i++) {
			if (state.FloorForChip(i) != eFloor) {
				continue;
			}

			for (var j = i; j < eCnt; j++) {
				if (state.FloorForGenerator(j) != eFloor) {
					continue;
				}

				if (eFloor > 0) {
					// move them down
					var destFloor = eFloor - 1;
					var downState = state.MoveElevator(destFloor).MoveChip(i, destFloor).MoveGenerator(j, destFloor);
					if (IsSafe(downState)) {
						yield return (downState, 1.0f);
					}
				}

				if (eFloor < _floorCount - 1) {
					// move them up
					var destFloor = eFloor + 1;
					var nextState = state.MoveElevator(destFloor).MoveChip(i, destFloor).MoveGenerator(j, destFloor);
					if (IsSafe(nextState)) {
						yield return (nextState, 1.0f);
					}
				}
			}
		}
	}

	private static bool IsSafe(State state)
	{
		// TODO: this could be more efficient if we only checked the floors involved in the move

		// a state is safe if, for every floor, no unpowered chips are present
		// while an RTG of a different element is present

		var eCnt = state.ElementCount;
		Span<int> chips = stackalloc int[_maxElements];
		Span<int> rtgs  = stackalloc int[_maxElements];

		// build the two maps of chip => floor and generator => floor
		state.GetItems(chips, rtgs, eCnt);

		// for each unpowered chip
		for (var e = 0; e < eCnt; e++) {
			// if the chip is powered, it's safe
			if (rtgs[e] == chips[e]) {
				continue;
			}

			// the chip is unpowered; it's not safe if there are any other rtgs on the chip's floor
			for (var g = 0; g < eCnt; g++) {
				if (rtgs[g] == chips[e]) {
					return false;
				}
			}
		}

		return true;
	}

	private static State ParseFloor(State state, int floorIdx, ReadOnlySpan<char> floor, string?[] elements)
	{
		const string aSpace = " a ";
		ReadOnlySpan<char> spaceDash = [' ', '-'];
		var apos = floor.IndexOf(aSpace);

		while (apos > -1 && floor.Length > 0) {
			floor = floor[(apos + 3)..];
			apos = floor.IndexOf(aSpace);
			var spacePos = floor.IndexOfAny(spaceDash);
			var element = floor[..spacePos].ToString();
			var elemIdx = elements.IndexOfAny(element, null);

			if (elemIdx == -1) {
				throw new InvalidOperationException($"The current implementation only has room for {_maxElements} elements, which was exceeded.");
			}

			if (elements[elemIdx] == null) {
				elements[elemIdx] = element;
			}

			state = state.Add(elemIdx, floor[spacePos] == ' ', floorIdx);
		}

		return state;
	}
}
