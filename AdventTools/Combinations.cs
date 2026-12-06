namespace AdventOfCode;

public static class Combinations
{
	/// <summary>
	/// Enumerates every k-element combination of <paramref name="items"/>, in lexicographic order by index.
	/// Each combination keeps the items' original relative order. Yields C(n, k) results; none if
	/// <paramref name="k"/> exceeds the item count, and one empty combination if <paramref name="k"/> is 0.
	/// </summary>
	/// <remarks>
	/// <see cref="CombinationsEnumerator{T}.Current"/> is a reused buffer that is overwritten on each
	/// <c>MoveNext</c>. Copy it (for example with <c>ToArray()</c>) to keep a combination.
	/// </remarks>
	/// <example>[a, b, c] with k = 2 yields [a, b], [a, c], [b, c].</example>
	public static CombinationsEnumerator<T> EnumerateCombinations<T>(this ReadOnlySpan<T> items, int k) => new(items, k);

	/// <summary>
	/// Enumerates every subset of <paramref name="items"/>, of every size, from the empty set to the
	/// full set (2^n results). Subsets are ordered by a binary counter where bit i selects items[i],
	/// so they are not grouped by size. Each subset keeps the items' original relative order.
	/// </summary>
	/// <remarks>
	/// Throws <see cref="InvalidOperationException"/> on the first <c>MoveNext</c> if there are more than 30 items.
	/// <see cref="PowerSetEnumerator{T}.Current"/> is a reused buffer that is overwritten on each
	/// <c>MoveNext</c>. Copy it to keep a subset.
	/// </remarks>
	/// <example>[a, b, c] yields [], [a], [b], [a, b], [c], [a, c], [b, c], [a, b, c].</example>
	public static PowerSetEnumerator<T> EnumeratePowerSet<T>(this ReadOnlySpan<T> items) => new(items);

	/// <summary>
	/// Enumerates every k-permutation of <paramref name="items"/>: every ordered arrangement of
	/// <paramref name="k"/> distinct positions, P(n, k) results. See <see cref="KPermutationsEnumerator{T}"/>
	/// for ordering and edge cases.
	/// </summary>
	/// <remarks>
	/// Allocates three arrays of length <paramref name="k"/> for the enumerator's state. To enumerate
	/// without allocating, use the overload that takes caller-supplied buffers.
	/// </remarks>
	/// <example>[a, b, c] with k = 2 yields [a, b], [b, a], [a, c], [c, a], [b, c], [c, b].</example>
	public static KPermutationsEnumerator<T> EnumerateKPermutations<T>(this ReadOnlySpan<T> items, int k) => new(items, new T[k], new int[k], new int[k]);

	/// <summary>
	/// Enumerates every k-permutation of <paramref name="items"/>: every ordered arrangement of k
	/// distinct positions, P(n, k) results, where k is the length of the buffers. Allocates nothing.
	/// See <see cref="KPermutationsEnumerator{T}"/> for ordering and edge cases.
	/// </summary>
	/// <param name="items">The items to arrange.</param>
	/// <param name="buffer">Receives each permutation; its length is k.</param>
	/// <param name="counters">Scratch space for Heap's algorithm; length k. Its contents on entry don't matter.</param>
	/// <param name="comboIndices">Scratch space for the underlying combination enumerator; length k.</param>
	/// <exception cref="ArgumentException">The three buffers don't all have the same length.</exception>
	public static KPermutationsEnumerator<T> EnumerateKPermutations<T>(this ReadOnlySpan<T> items, Span<T> buffer, Span<int> counters, Span<int> comboIndices) => new(items, buffer, counters, comboIndices);

	/// <summary>
	/// Enumerates every k-permutation with repetition of <paramref name="items"/>: every sequence of
	/// <paramref name="k"/> positions where each position may be any item, n^k results, in lexicographic
	/// order by index. See <see cref="KPermutationsWithRepetitionEnumerator{T}"/> for edge cases.
	/// </summary>
	/// <remarks>
	/// Allocates two arrays of length <paramref name="k"/> for the enumerator's state. To enumerate
	/// without allocating, use the overload that takes caller-supplied buffers.
	/// </remarks>
	/// <example>[a, b, c] with k = 2 yields [a, a], [a, b], [a, c], [b, a], [b, b], [b, c], [c, a], [c, b], [c, c].</example>
	public static KPermutationsWithRepetitionEnumerator<T> EnumerateKPermutationsWithRepetition<T>(this ReadOnlySpan<T> items, int k) => new(items, new T[k], new int[k]);

	/// <summary>
	/// Enumerates every k-permutation with repetition of <paramref name="items"/>: every sequence of k
	/// positions where each position may be any item, n^k results, in lexicographic order by index, where
	/// k is the length of the buffers. Allocates nothing. See <see cref="KPermutationsWithRepetitionEnumerator{T}"/>
	/// for edge cases.
	/// </summary>
	/// <param name="items">The items to arrange.</param>
	/// <param name="buffer">Receives each permutation; its length is k.</param>
	/// <param name="counters">Scratch space for the per-position counters; length k. Its contents on entry don't matter.</param>
	/// <exception cref="ArgumentException"><paramref name="buffer"/> and <paramref name="counters"/> have different lengths.</exception>
	public static KPermutationsWithRepetitionEnumerator<T> EnumerateKPermutationsWithRepetition<T>(this ReadOnlySpan<T> items, Span<T> buffer, Span<int> counters) => new(items, buffer, counters);

	public ref struct CombinationsEnumerator<T>
	{
		private readonly ReadOnlySpan<T> _items;
		private readonly Span<int> _indices;
		private readonly Span<T> _current;
		private bool _initialized = false;

		public CombinationsEnumerator(ReadOnlySpan<T> items, int k) : this(items, new T[k], new int[k]) {}

		public CombinationsEnumerator(ReadOnlySpan<T> items, Span<T> buffer, Span<int> indices)
		{
			if (buffer.Length != indices.Length) {
				throw new ArgumentException($"{nameof(buffer)} length must match {nameof(indices)} length; in this implementation, k = length");
			}

			_items   = items;
			_indices = indices;
			_current = buffer;
		}

		public readonly CombinationsEnumerator<T> GetEnumerator() => this;

		public bool MoveNext()
		{
			var k = _indices.Length;
			var i = k - 1;
			var n = _items.Length;

			// if we're not initialized, do that first
			if (!_initialized) {
				// if k > n, then there *are* no combinations
				if (k > n) {
					return false;
				}

				for (i = 0; i < k; i++) {
					_indices[i] = i;
				}

				_initialized = true;

				// full rewrite isn't strictly necessary (well, it is here), but k-permutations enumerator depends on it
				for (var ci = 0; ci < _indices.Length; ci++) {
					_current[ci] = _items[_indices[ci]];
				}

				return true;
			}

			// otherwise, make a new combination
			while (i >= 0 && _indices[i] == n - k + i) {
				i--;
			}

			if (i == -1) {
				return false;
			}

			_indices[i]++;

			for (var j = i + 1; j < k; j++) {
				_indices[j] = _indices[j - 1] + 1;
			}

			// full rewrite isn't strictly necessary, but k-permutations enumerator depends on it
			for (var ci = 0; ci < _indices.Length; ci++) {
				_current[ci] = _items[_indices[ci]];
			}

			return true;
		}

		public readonly ReadOnlySpan<T> Current => _current;
	}

	public ref struct PowerSetEnumerator<T>(ReadOnlySpan<T> items)
	{
		private readonly ReadOnlySpan<T> _items = items;
		private readonly Span<T> _current = new T[items.Length];
		private int _currentCnt = 0;
		private int _mask = 0;

		public readonly PowerSetEnumerator<T> GetEnumerator() => this;

		public bool MoveNext()
		{
			if (_items.Length > 30) {
				throw new InvalidOperationException("Cannot enumerate power sets for more than 30 items (the shifts would be wrong)");
			}

			if (_mask >= (1 << _items.Length)) {
				return false;
			}

			_currentCnt = 0;

			for (var i = 0; i < _items.Length; i++) {
				if ((_mask & (1 << i)) != 0) {
					_current[_currentCnt++] = _items[i];
				}
			}

			_mask++;

			return true;
		}

		public readonly ReadOnlySpan<T> Current => _current[.._currentCnt];
	}

	/// <summary>
	/// Enumerates every k-permutation of a set of items: every ordered arrangement of k items, chosen by
	/// position. Yields P(n, k) = n! / (n - k)! results; none if k exceeds the item count, and one empty
	/// permutation if k is 0. k is the length of the buffers passed to the constructor.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Results are grouped by combination: each k-combination (in the order of <see cref="CombinationsEnumerator{T}"/>)
	/// is yielded as-is, followed by its remaining orderings in Heap's algorithm order. The overall sequence
	/// is not lexicographic.
	/// </para>
	/// <para>
	/// Items are chosen by position, not by value, so duplicate values produce duplicate results:
	/// [a, a, b] with k = 2 yields [a, a] twice.
	/// </para>
	/// <para>
	/// Enumeration allocates nothing; all state lives in the caller's buffers.
	/// <see cref="Current"/> is a view over the caller's buffer and is overwritten on each <c>MoveNext</c>.
	/// Copy it (for example with <c>ToArray()</c>) to keep a permutation.
	/// </para>
	/// </remarks>
	/// <example>[a, b, c] with k = 2 yields [a, b], [b, a], [a, c], [c, a], [b, c], [c, b].</example>
	public ref struct KPermutationsEnumerator<T>
	{
		private CombinationsEnumerator<T> _combos;
		private readonly Span<T> _current;
		private readonly Span<int> _counters;
		private int _heapPos; // i in Heap's algorithm
		private bool _nextCombo = true;

		/// <param name="items">The items to arrange.</param>
		/// <param name="buffer">Receives each permutation; its length is k.</param>
		/// <param name="counters">Scratch space for Heap's algorithm; length k. Its contents on entry don't matter.</param>
		/// <param name="comboIndices">Scratch space for the underlying combination enumerator; length k.</param>
		/// <exception cref="ArgumentException">The three buffers don't all have the same length.</exception>
		public KPermutationsEnumerator(ReadOnlySpan<T> items, Span<T> buffer, Span<int> counters, Span<int> comboIndices)
		{
			if (counters.Length != buffer.Length || counters.Length != comboIndices.Length) {
				throw new ArgumentException($"{nameof(counters)} length must match {nameof(buffer)} length and {nameof(comboIndices)} length; in this implementation, k = length");
			}

			_combos   = new(items, buffer, comboIndices);
			_current  = buffer;
			_counters = counters;
		}

		public readonly KPermutationsEnumerator<T> GetEnumerator() => this;

		public bool MoveNext()
		{
			// for each combination (generated by the CombinationsEnumerator), we're going to
			// generate each ordering using Heap's algorithm; it's a little weird because we'll
			// generate orderings grouped by combination, in Heap's order within each combination,
			// but probably nothing depends on that, so we'll survive. Note that we rely on
			// CombinationsEnumerator writing *all* of the positions in _current and never
			// reading it (because we're going to change it)

			// our "outer loop" goes through all the combinations generated by the CombinationsEnumerator. 
			if (_nextCombo) {
				// if there are no more combinations, we're done
				if (!_combos.MoveNext()) {
					return false;
				}

				// reset our Heap algorithm state
				for (var i = 0; i < _counters.Length; i++) {
					_counters[i] = 0;
				}

				// we're at the first position in the Heap
				_heapPos = 1;

				// next time, don't make a new combination
				_nextCombo = false;

				// the unswapped combination is the next permutation
				return true;
			}

			// the "inner loop" uses Heap's algorithm to generate all the orderings of the combination
			while (_heapPos < _counters.Length) {
				if (_counters[_heapPos] < _heapPos) {
					if ((_heapPos & 1) == 0) {
						(_current[_heapPos], _current[0]) = (_current[0], _current[_heapPos]);
					} else {
						(_current[_heapPos], _current[_counters[_heapPos]]) = (_current[_counters[_heapPos]], _current[_heapPos]);
					}

					_counters[_heapPos]++;
					_heapPos = 1;

					return true;
				} else {
					_counters[_heapPos] = 0;
					_heapPos += 1;
				}
			}

			_nextCombo = true;
			return MoveNext();
		}

		public readonly ReadOnlySpan<T> Current => _current;
	}

	/// <summary>
	/// Enumerates every k-permutation with repetition of a set of items: every sequence of k positions
	/// where each position may be any item, in lexicographic order by index. Yields n^k results; k may
	/// exceed the item count. k is the length of the buffers passed to the constructor.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Edge cases: k = 0 yields one empty permutation when there is at least one item. No items yields
	/// nothing for every k, including k = 0, where 0^0 = 1 would call for one empty permutation.
	/// </para>
	/// <para>
	/// Items are chosen by position, not by value, so duplicate values produce duplicate results:
	/// [a, a] with k = 1 yields [a] twice.
	/// </para>
	/// <para>
	/// Enumeration allocates nothing; all state lives in the caller's buffers.
	/// <see cref="Current"/> is a view over the caller's buffer and is overwritten on each <c>MoveNext</c>.
	/// Copy it (for example with <c>ToArray()</c>) to keep a permutation.
	/// </para>
	/// </remarks>
	/// <example>[a, b] with k = 3 yields [a, a, a], [a, a, b], [a, b, a], [a, b, b], [b, a, a], [b, a, b], [b, b, a], [b, b, b].</example>
	public ref struct KPermutationsWithRepetitionEnumerator<T>
	{
		private readonly ReadOnlySpan<T> _items;
		private readonly Span<T> _current;
		private readonly Span<int> _counters;
		private bool _initialized = false;

		/// <param name="items">The items to arrange.</param>
		/// <param name="buffer">Receives each permutation; its length is k.</param>
		/// <param name="counters">Scratch space for the per-position counters; length k. Its contents on entry don't matter.</param>
		/// <exception cref="ArgumentException"><paramref name="buffer"/> and <paramref name="counters"/> have different lengths.</exception>
		public KPermutationsWithRepetitionEnumerator(ReadOnlySpan<T> items, Span<T> buffer, Span<int> counters)
		{
			if (buffer.Length != counters.Length) {
				throw new ArgumentException($"{nameof(buffer)} length must match {nameof(counters)} length; in this implementation, k = length");
			}

			_items    = items;
			_current  = buffer;
			_counters = counters;

			// zero the counters, because we can't guarantee they're zeroed
			for (var i = 0; i < _counters.Length; i++) {
				_counters[i] = 0;
			}
		}

		public readonly KPermutationsWithRepetitionEnumerator<T> GetEnumerator() => this;

		public bool MoveNext()
		{
			var k = _current.Length;

			// if this is the first one, generate it as all position-zero
			// or, if we weren't provided with items, also return false
			if (!_initialized || _items.Length == 0) {
				_initialized = true;

				if (_items.Length == 0) {
					return false;
				}

				for (var i = 0; i < k; i++) {
					_current[i] = _items[0];
				}

				return true;
			}

			// find the rightmost position that can be incremented
			var pos = k - 1;

			while (pos >= 0 && _counters[pos] == _items.Length - 1) {
				pos--;
			}

			// if all permutations have been generated, leave
			if (pos < 0) {
				return false;
			}

			// increment the counter at position pos, and update the corresponding element
			_counters[pos]++;
			_current[pos] = _items[_counters[pos]];

			// reset all counters to the right of pos to the first element
			for (var i = pos + 1; i < k; i++) {
				_counters[i] = 0;
				_current[i] = _items[0];
			}

			// produce this permutation
			return true;
		}

		public readonly ReadOnlySpan<T> Current => _current;
	}
}
