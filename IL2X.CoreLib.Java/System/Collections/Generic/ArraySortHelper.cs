using System.Runtime.CompilerServices;

namespace System.Collections.Generic
{
	// Sorting and binary search of Array, List<T> and LINQ.
	//
	// The sort is the introspective sort of .NET, step by step: quick sort with a median of three pivot,
	// insertion sort for partitions of up to 16 elements and heap sort when the recursion gets too deep. It is
	// not stable, but because every comparison and every move is the same as in .NET, elements that compare
	// equal end up in the same order as there. This holds for comparers that are consistent (which .NET requires
	// as well); with an inconsistent comparer the order is undefined in both.
	//
	// Deviation from .NET: .NET has a second implementation of the same algorithm for types that implement
	// IComparable<T>, which calls CompareTo directly and moves NaN to the front before sorting floating point
	// numbers. Here the default order goes through ComparerHelpers.DefaultCompare, which gives the same results.
	//
	// The comparer is a type parameter that is always a struct, so calls of Compare are bound at compile time
	// and the default order of the primitive types compiles to plain comparisons.

	/// <summary>The default order of T.</summary>
	internal struct DefaultSortComparer<T> : IComparer<T>
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int Compare(T? x, T? y) => ComparerHelpers.DefaultCompare(x, y);
	}

	internal struct InterfaceSortComparer<T> : IComparer<T>
	{
		private readonly IComparer<T> _comparer;

		internal InterfaceSortComparer(IComparer<T> comparer)
		{
			_comparer = comparer;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int Compare(T? x, T? y) => _comparer.Compare(x, y);
	}

	internal struct ComparisonSortComparer<T> : IComparer<T>
	{
		private readonly Comparison<T> _comparison;

		internal ComparisonSortComparer(Comparison<T> comparison)
		{
			_comparison = comparison;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public int Compare(T? x, T? y) => _comparison(x!, y!);
	}

	internal static class ArraySortHelper
	{
		/// <summary>Partitions of up to this many elements are sorted by insertion.</summary>
		internal const int IntrosortSizeThreshold = 16;

		/// <summary>How deep quick sort may recurse before heap sort takes over: 2 * (floor(log2(length)) + 1).</summary>
		internal static int DepthLimit(int length)
		{
			int log = 0;
			for (uint value = (uint)length; value > 1; value >>= 1) ++log;
			return 2 * (log + 1);
		}

		internal static Exception BadComparer()
		{
			return new ArgumentException("Unable to sort because the IComparer.Compare() method returns inconsistent results. Either a value does not compare equal to itself, or one value repeatedly compared to another value yields different results.");
		}

		/// <summary>
		/// Deviation from .NET: the exception the comparison threw is not attached as the inner exception,
		/// because InvalidOperationException has no constructor that takes one yet.
		/// </summary>
		internal static Exception ComparerFailed(Exception exception)
		{
			return new InvalidOperationException("Failed to compare two elements in the array.");
		}
	}

	internal static class ArraySortHelper<T>
	{
		/// <summary>Sorts with a comparer, or in the default order of T when it is null.</summary>
		internal static void Sort(Span<T> keys, IComparer<T>? comparer)
		{
			if (keys.Length < 2) return;

			// As in .NET: a comparer that makes the sort leave the array is reported as such, and everything
			// else a comparison throws is wrapped.
			try
			{
				if (comparer == null || (object)comparer == Comparer<T>.Default) IntroSort(keys, ArraySortHelper.DepthLimit(keys.Length), new DefaultSortComparer<T>());
				else IntroSort(keys, ArraySortHelper.DepthLimit(keys.Length), new InterfaceSortComparer<T>(comparer));
			}
			catch (IndexOutOfRangeException)
			{
				throw ArraySortHelper.BadComparer();
			}
			catch (Exception exception)
			{
				throw ArraySortHelper.ComparerFailed(exception);
			}
		}

		internal static void Sort(Span<T> keys, Comparison<T> comparison)
		{
			if (keys.Length < 2) return;

			try
			{
				IntroSort(keys, ArraySortHelper.DepthLimit(keys.Length), new ComparisonSortComparer<T>(comparison));
			}
			catch (IndexOutOfRangeException)
			{
				throw ArraySortHelper.BadComparer();
			}
			catch (Exception exception)
			{
				throw ArraySortHelper.ComparerFailed(exception);
			}
		}

		/// <summary>The index of the value in a sorted range, or the complement of the index of the next larger element.</summary>
		internal static int BinarySearch(T[] array, int index, int length, T value, IComparer<T>? comparer)
		{
			try
			{
				if (comparer == null || (object)comparer == Comparer<T>.Default) return BinarySearch(array, index, length, value, new DefaultSortComparer<T>());
				return BinarySearch(array, index, length, value, new InterfaceSortComparer<T>(comparer));
			}
			catch (Exception exception)
			{
				throw ArraySortHelper.ComparerFailed(exception);
			}
		}

		private static int BinarySearch<TComparer>(T[] array, int index, int length, T value, TComparer comparer) where TComparer : struct, IComparer<T>
		{
			int lo = index;
			int hi = index + length - 1;
			while (lo <= hi)
			{
				int i = lo + ((hi - lo) >> 1);
				int order = comparer.Compare(array[i], value);

				if (order == 0) return i;
				if (order < 0) lo = i + 1;
				else hi = i - 1;
			}
			return ~lo;
		}

		internal static void IntroSort<TComparer>(Span<T> keys, int depthLimit, TComparer comparer) where TComparer : struct, IComparer<T>
		{
			int partitionSize = keys.Length;
			while (partitionSize > 1)
			{
				if (partitionSize <= ArraySortHelper.IntrosortSizeThreshold)
				{
					if (partitionSize == 2)
					{
						SwapIfGreater(keys, comparer, 0, 1);
						return;
					}

					if (partitionSize == 3)
					{
						SwapIfGreater(keys, comparer, 0, 1);
						SwapIfGreater(keys, comparer, 0, 2);
						SwapIfGreater(keys, comparer, 1, 2);
						return;
					}

					InsertionSort(keys.Slice(0, partitionSize), comparer);
					return;
				}

				if (depthLimit == 0)
				{
					HeapSort(keys.Slice(0, partitionSize), comparer);
					return;
				}
				--depthLimit;

				// the pivot is in its final place: sort what is right of it, then go on with what is left of it
				int p = PickPivotAndPartition(keys.Slice(0, partitionSize), comparer);
				IntroSort(keys.Slice(p + 1, partitionSize - (p + 1)), depthLimit, comparer);
				partitionSize = p;
			}
		}

		private static int PickPivotAndPartition<TComparer>(Span<T> keys, TComparer comparer) where TComparer : struct, IComparer<T>
		{
			int hi = keys.Length - 1;

			// median of three: order the first, the middle and the last element, then take the middle as the pivot
			int middle = hi >> 1;
			SwapIfGreater(keys, comparer, 0, middle);
			SwapIfGreater(keys, comparer, 0, hi);
			SwapIfGreater(keys, comparer, middle, hi);

			T pivot = keys[middle];
			Swap(keys, middle, hi - 1);

			// the first and the last element are on their sides already, and the pivot waits at hi - 1
			int left = 0;
			int right = hi - 1;
			while (left < right)
			{
				while (comparer.Compare(keys[++left], pivot) < 0) { }
				while (comparer.Compare(pivot, keys[--right]) < 0) { }

				if (left >= right) break;
				Swap(keys, left, right);
			}

			if (left != hi - 1) Swap(keys, left, hi - 1);
			return left;
		}

		private static void HeapSort<TComparer>(Span<T> keys, TComparer comparer) where TComparer : struct, IComparer<T>
		{
			int n = keys.Length;
			for (int i = n >> 1; i >= 1; --i) DownHeap(keys, i, n, comparer);

			for (int i = n; i > 1; --i)
			{
				Swap(keys, 0, i - 1);
				DownHeap(keys, 1, i - 1, comparer);
			}
		}

		private static void DownHeap<TComparer>(Span<T> keys, int i, int n, TComparer comparer) where TComparer : struct, IComparer<T>
		{
			T d = keys[i - 1];
			while (i <= n >> 1)
			{
				int child = 2 * i;
				if (child < n && comparer.Compare(keys[child - 1], keys[child]) < 0) ++child;
				if (!(comparer.Compare(d, keys[child - 1]) < 0)) break;

				keys[i - 1] = keys[child - 1];
				i = child;
			}
			keys[i - 1] = d;
		}

		private static void InsertionSort<TComparer>(Span<T> keys, TComparer comparer) where TComparer : struct, IComparer<T>
		{
			for (int i = 0; i < keys.Length - 1; ++i)
			{
				T t = keys[i + 1];

				int j = i;
				while (j >= 0 && comparer.Compare(t, keys[j]) < 0)
				{
					keys[j + 1] = keys[j];
					--j;
				}
				keys[j + 1] = t;
			}
		}

		private static void SwapIfGreater<TComparer>(Span<T> keys, TComparer comparer, int i, int j) where TComparer : struct, IComparer<T>
		{
			if (comparer.Compare(keys[i], keys[j]) > 0)
			{
				T key = keys[i];
				keys[i] = keys[j];
				keys[j] = key;
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static void Swap(Span<T> keys, int i, int j)
		{
			T key = keys[i];
			keys[i] = keys[j];
			keys[j] = key;
		}
	}

	/// <summary>Sorts keys and moves the item of every key along with it.</summary>
	internal static class ArraySortHelper<TKey, TValue>
	{
		internal static void Sort(Span<TKey> keys, Span<TValue> values, IComparer<TKey>? comparer)
		{
			if (keys.Length < 2) return;

			try
			{
				if (comparer == null || (object)comparer == Comparer<TKey>.Default) IntroSort(keys, values, ArraySortHelper.DepthLimit(keys.Length), new DefaultSortComparer<TKey>());
				else IntroSort(keys, values, ArraySortHelper.DepthLimit(keys.Length), new InterfaceSortComparer<TKey>(comparer));
			}
			catch (IndexOutOfRangeException)
			{
				throw ArraySortHelper.BadComparer();
			}
			catch (Exception exception)
			{
				throw ArraySortHelper.ComparerFailed(exception);
			}
		}

		private static void IntroSort<TComparer>(Span<TKey> keys, Span<TValue> values, int depthLimit, TComparer comparer) where TComparer : struct, IComparer<TKey>
		{
			int partitionSize = keys.Length;
			while (partitionSize > 1)
			{
				if (partitionSize <= ArraySortHelper.IntrosortSizeThreshold)
				{
					if (partitionSize == 2)
					{
						SwapIfGreater(keys, values, comparer, 0, 1);
						return;
					}

					if (partitionSize == 3)
					{
						SwapIfGreater(keys, values, comparer, 0, 1);
						SwapIfGreater(keys, values, comparer, 0, 2);
						SwapIfGreater(keys, values, comparer, 1, 2);
						return;
					}

					InsertionSort(keys.Slice(0, partitionSize), values.Slice(0, partitionSize), comparer);
					return;
				}

				if (depthLimit == 0)
				{
					HeapSort(keys.Slice(0, partitionSize), values.Slice(0, partitionSize), comparer);
					return;
				}
				--depthLimit;

				int p = PickPivotAndPartition(keys.Slice(0, partitionSize), values.Slice(0, partitionSize), comparer);
				IntroSort(keys.Slice(p + 1, partitionSize - (p + 1)), values.Slice(p + 1, partitionSize - (p + 1)), depthLimit, comparer);
				partitionSize = p;
			}
		}

		private static int PickPivotAndPartition<TComparer>(Span<TKey> keys, Span<TValue> values, TComparer comparer) where TComparer : struct, IComparer<TKey>
		{
			int hi = keys.Length - 1;

			int middle = hi >> 1;
			SwapIfGreater(keys, values, comparer, 0, middle);
			SwapIfGreater(keys, values, comparer, 0, hi);
			SwapIfGreater(keys, values, comparer, middle, hi);

			TKey pivot = keys[middle];
			Swap(keys, values, middle, hi - 1);

			int left = 0;
			int right = hi - 1;
			while (left < right)
			{
				while (comparer.Compare(keys[++left], pivot) < 0) { }
				while (comparer.Compare(pivot, keys[--right]) < 0) { }

				if (left >= right) break;
				Swap(keys, values, left, right);
			}

			if (left != hi - 1) Swap(keys, values, left, hi - 1);
			return left;
		}

		private static void HeapSort<TComparer>(Span<TKey> keys, Span<TValue> values, TComparer comparer) where TComparer : struct, IComparer<TKey>
		{
			int n = keys.Length;
			for (int i = n >> 1; i >= 1; --i) DownHeap(keys, values, i, n, comparer);

			for (int i = n; i > 1; --i)
			{
				Swap(keys, values, 0, i - 1);
				DownHeap(keys, values, 1, i - 1, comparer);
			}
		}

		private static void DownHeap<TComparer>(Span<TKey> keys, Span<TValue> values, int i, int n, TComparer comparer) where TComparer : struct, IComparer<TKey>
		{
			TKey d = keys[i - 1];
			TValue dValue = values[i - 1];
			while (i <= n >> 1)
			{
				int child = 2 * i;
				if (child < n && comparer.Compare(keys[child - 1], keys[child]) < 0) ++child;
				if (!(comparer.Compare(d, keys[child - 1]) < 0)) break;

				keys[i - 1] = keys[child - 1];
				values[i - 1] = values[child - 1];
				i = child;
			}
			keys[i - 1] = d;
			values[i - 1] = dValue;
		}

		private static void InsertionSort<TComparer>(Span<TKey> keys, Span<TValue> values, TComparer comparer) where TComparer : struct, IComparer<TKey>
		{
			for (int i = 0; i < keys.Length - 1; ++i)
			{
				TKey t = keys[i + 1];
				TValue tValue = values[i + 1];

				int j = i;
				while (j >= 0 && comparer.Compare(t, keys[j]) < 0)
				{
					keys[j + 1] = keys[j];
					values[j + 1] = values[j];
					--j;
				}
				keys[j + 1] = t;
				values[j + 1] = tValue;
			}
		}

		private static void SwapIfGreater<TComparer>(Span<TKey> keys, Span<TValue> values, TComparer comparer, int i, int j) where TComparer : struct, IComparer<TKey>
		{
			if (comparer.Compare(keys[i], keys[j]) > 0) Swap(keys, values, i, j);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static void Swap(Span<TKey> keys, Span<TValue> values, int i, int j)
		{
			TKey key = keys[i];
			keys[i] = keys[j];
			keys[j] = key;

			TValue value = values[i];
			values[i] = values[j];
			values[j] = value;
		}
	}
}
