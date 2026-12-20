using System.Collections.Generic;
using System.Collections.ObjectModel;
using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Base of all arrays: the single dimensional T[] and the multi-dimensional T[,], T[,,], ...
	/// The length and element storage live in the native array header, not in managed fields.
	///
	/// An array of T implements IList&lt;T&gt;, IReadOnlyList&lt;T&gt; and IList with the methods of
	/// IL2X.Runtime.SZArrayHelper&lt;T&gt;.
	///
	/// A multi-dimensional array has the lengths of its dimensions between the header and the elements, which
	/// are stored in row major order (the last index varies fastest); Length is the number of all elements.
	/// The members that take one index or a range of indices (Copy, Clear, Buffer.BlockCopy) see such an array
	/// as that flat sequence of elements, as in .NET.
	///
	/// Deviations from .NET: every dimension of an array starts at index 0, arrays with other lower bounds
	/// cannot be created. CreateInstance creates the array types the program contains, see Array.CreateInstance.cs.
	///
	/// Every array is a non generic IList, see Array.Collections.cs. A multi-dimensional array implements it
	/// with the methods of IL2X.Runtime.MDArrayHelper&lt;T&gt;, and none of the generic collection interfaces.
	///
	/// GetValue and SetValue are in Array.Values.cs.
	///
	/// Deviation from .NET: of the other members that need to box or unbox elements of an unknown type only
	/// Sort exists (the non generic IndexOf and BinarySearch do not); use the generic ones.
	/// </summary>
	public abstract partial class Array : ICloneable, System.Collections.IList
	{
		public extern int Length
		{
			[RuntimeIntrinsic(RuntimeIntrinsics.ArrayLength)]
			get;
		}

		public long LongLength => Length;

		/// <summary>The number of dimensions: 1 for T[], 2 for T[,], ...</summary>
		public int Rank => MultiDimArrayNative.Rank(this);

		/// <summary>The largest number of elements an array can have in .NET; collections stop growing there.</summary>
		public static int MaxLength => 0x7FFFFFC7;

		public int GetLength(int dimension)
		{
			int length = MultiDimArrayNative.DimensionLength(this, dimension);
			if (length < 0) throw new IndexOutOfRangeException();
			return length;
		}

		public long GetLongLength(int dimension) => GetLength(dimension);

		/// <summary>The first index of a dimension: always 0 (deviation from .NET: arrays have no other lower bounds).</summary>
		public int GetLowerBound(int dimension)
		{
			if (MultiDimArrayNative.DimensionLength(this, dimension) < 0) throw new IndexOutOfRangeException();
			return 0;
		}

		public int GetUpperBound(int dimension)
		{
			return GetLength(dimension) - 1;
		}

		/// <summary>An array without elements. Every call returns the same array for the same element type.</summary>
		public static T[] Empty<T>() => EmptyArray<T>.Value;

		/// <summary>A new array of the same type with the same elements (references are copied, not the objects behind them).</summary>
		public object Clone() => RuntimeNative.ArrayClone(this);

		/// <summary>A read only list over the array; changes of the array show through it.</summary>
		public static ReadOnlyCollection<T> AsReadOnly<T>(T[] array)
		{
			if (array == null) throw new ArgumentNullException("array");
			return new ReadOnlyCollection<T>(array);
		}

		// ---- copying and clearing ----

		public static void Copy(Array sourceArray, Array destinationArray, int length)
		{
			Copy(sourceArray, 0, destinationArray, 0, length);
		}

		/// <summary>
		/// Copies a range of elements; overlapping ranges are handled.
		/// References can be copied into an array of anything the elements are (array covariance), and into an
		/// array of something more derived when every element that is copied is of that type
		/// (InvalidCastException otherwise, before anything is copied).
		/// Deviation from .NET: values are not boxed, unboxed or widened; their element types must match exactly.
		/// </summary>
		public static void Copy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length)
		{
			if (sourceArray == null) throw new ArgumentNullException("sourceArray");
			if (destinationArray == null) throw new ArgumentNullException("destinationArray");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (sourceIndex < 0 || sourceIndex > sourceArray.Length - length) throw new ArgumentOutOfRangeException("sourceIndex");
			if (destinationIndex < 0 || destinationIndex > destinationArray.Length - length) throw new ArgumentOutOfRangeException("destinationIndex");
			if (!RuntimeNative.ArrayCopy(sourceArray, sourceIndex, destinationArray, destinationIndex, length))
			{
				if (sourceArray.Rank != destinationArray.Rank) throw new RankException();
				throw new ArrayTypeMismatchException();
			}
		}

		public static void Copy(Array sourceArray, Array destinationArray, long length)
		{
			if (length < 0 || length > int.MaxValue) throw new ArgumentOutOfRangeException("length");
			Copy(sourceArray, 0, destinationArray, 0, (int)length);
		}

		public static void Copy(Array sourceArray, long sourceIndex, Array destinationArray, long destinationIndex, long length)
		{
			if (sourceIndex < 0 || sourceIndex > int.MaxValue) throw new ArgumentOutOfRangeException("sourceIndex");
			if (destinationIndex < 0 || destinationIndex > int.MaxValue) throw new ArgumentOutOfRangeException("destinationIndex");
			if (length < 0 || length > int.MaxValue) throw new ArgumentOutOfRangeException("length");
			Copy(sourceArray, (int)sourceIndex, destinationArray, (int)destinationIndex, (int)length);
		}

		/// <summary>
		/// Copies a range of elements. Deviation from .NET: the same as Copy, which never converts elements here
		/// and so cannot fail half way.
		/// </summary>
		public static void ConstrainedCopy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length)
		{
			Copy(sourceArray, sourceIndex, destinationArray, destinationIndex, length);
		}

		/// <summary>Copies all elements into another array of the same type, starting at the given index.</summary>
		public void CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Rank != 1) throw new ArgumentException("Only single dimensional arrays are supported for the requested action.");
			Copy(this, 0, array, index, Length);
		}

		public static void Clear(Array array)
		{
			if (array == null) throw new ArgumentNullException("array");
			RuntimeNative.ArrayClear(array, 0, array.Length);
		}

		public static void Clear(Array array, int index, int length)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0 || length < 0 || index > array.Length - length) throw new IndexOutOfRangeException();
			RuntimeNative.ArrayClear(array, index, length);
		}

		public static void Resize<T>([System.Diagnostics.CodeAnalysis.NotNull] ref T[]? array, int newSize)
		{
			if (newSize < 0) throw new ArgumentOutOfRangeException("newSize");

			T[]? oldArray = array;
			if (oldArray == null)
			{
				array = new T[newSize];
				return;
			}

			if (oldArray.Length != newSize)
			{
				T[] newArray = new T[newSize];
				Copy(oldArray, 0, newArray, 0, oldArray.Length > newSize ? newSize : oldArray.Length);
				oldArray = newArray;
			}
			array = oldArray;
		}

		public static void Fill<T>(T[] array, T value)
		{
			if (array == null) throw new ArgumentNullException("array");
			for (int i = 0; i < array.Length; ++i) array[i] = value;
		}

		public static void Fill<T>(T[] array, T value, int startIndex, int count)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((uint)startIndex > (uint)array.Length) throw new ArgumentOutOfRangeException("startIndex");
			if ((uint)count > (uint)(array.Length - startIndex)) throw new ArgumentOutOfRangeException("count");

			int end = startIndex + count;
			for (int i = startIndex; i < end; ++i) array[i] = value;
		}

		// ---- reversing ----

		public static void Reverse<T>(T[] array)
		{
			if (array == null) throw new ArgumentNullException("array");
			Reverse(array, 0, array.Length);
		}

		public static void Reverse<T>(T[] array, int index, int length)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			int left = index;
			int right = index + length - 1;
			while (left < right)
			{
				T temp = array[left];
				array[left] = array[right];
				array[right] = temp;
				++left;
				--right;
			}
		}

		public static void Reverse(Array array)
		{
			if (array == null) throw new ArgumentNullException("array");
			Reverse(array, 0, array.Length);
		}

		/// <summary>
		/// Reverses a range of an array of any element type. The elements are moved by the native runtime, one
		/// by one out of a copy of the array, because their type is not known here; prefer the generic overload.
		/// </summary>
		public static void Reverse(Array array, int index, int length)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Rank != 1) throw new RankException("Only single dimension arrays are supported here.");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			if (length <= 1) return;

			Array source = RuntimeNative.ArrayClone(array);
			int last = index + length - 1;
			for (int i = 0; i < length; ++i) RuntimeNative.ArrayCopy(source, index + i, array, last - i, 1);
		}

		// ---- searching ----

		public static int IndexOf<T>(T[] array, T value)
		{
			if (array == null) throw new ArgumentNullException("array");
			return IndexOf(array, value, 0, array.Length);
		}

		public static int IndexOf<T>(T[] array, T value, int startIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			return IndexOf(array, value, startIndex, array.Length - startIndex);
		}

		/// <summary>The index of the first element in the range that equals the value by the default comparer of T, or -1.</summary>
		public static int IndexOf<T>(T[] array, T value, int startIndex, int count)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((uint)startIndex > (uint)array.Length) throw new ArgumentOutOfRangeException("startIndex");
			if ((uint)count > (uint)(array.Length - startIndex)) throw new ArgumentOutOfRangeException("count");

			int end = startIndex + count;
			for (int i = startIndex; i < end; ++i)
			{
				if (ComparerHelpers.DefaultEquals(array[i], value)) return i;
			}
			return -1;
		}

		public static int LastIndexOf<T>(T[] array, T value)
		{
			if (array == null) throw new ArgumentNullException("array");
			return LastIndexOf(array, value, array.Length - 1, array.Length);
		}

		public static int LastIndexOf<T>(T[] array, T value, int startIndex)
		{
			if (array == null) throw new ArgumentNullException("array");

			// if the array is empty and startIndex is 0, the count has to be 0 as well
			return LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);
		}

		/// <summary>Searches backwards: count elements, starting at startIndex.</summary>
		public static int LastIndexOf<T>(T[] array, T value, int startIndex, int count)
		{
			if (array == null) throw new ArgumentNullException("array");

			if (array.Length == 0)
			{
				// as in .NET, -1 and 0 are both accepted as the start of a search in an empty array
				if (startIndex != -1 && startIndex != 0) throw new ArgumentOutOfRangeException("startIndex");
				if (count != 0) throw new ArgumentOutOfRangeException("count");
				return -1;
			}

			if ((uint)startIndex >= (uint)array.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException("count");

			int end = startIndex - count + 1;
			for (int i = startIndex; i >= end; --i)
			{
				if (ComparerHelpers.DefaultEquals(array[i], value)) return i;
			}
			return -1;
		}

		public static int BinarySearch<T>(T[] array, T value)
		{
			if (array == null) throw new ArgumentNullException("array");
			return BinarySearch(array, 0, array.Length, value, null);
		}

		public static int BinarySearch<T>(T[] array, T value, IComparer<T>? comparer)
		{
			if (array == null) throw new ArgumentNullException("array");
			return BinarySearch(array, 0, array.Length, value, comparer);
		}

		public static int BinarySearch<T>(T[] array, int index, int length, T value)
		{
			return BinarySearch(array, index, length, value, null);
		}

		/// <summary>
		/// Searches a sorted range. Returns the index of the value, or when it is not there the complement (~) of
		/// the index of the first element that is larger (of the end of the range when there is none).
		/// </summary>
		public static int BinarySearch<T>(T[] array, int index, int length, T value, IComparer<T>? comparer)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			return ArraySortHelper<T>.BinarySearch(array, index, length, value, comparer);
		}

		public static bool Exists<T>(T[] array, Predicate<T> match)
		{
			return FindIndex(array, match) != -1;
		}

		public static T? Find<T>(T[] array, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (match == null) throw new ArgumentNullException("match");

			for (int i = 0; i < array.Length; ++i)
			{
				if (match(array[i])) return array[i];
			}
			return default;
		}

		public static T[] FindAll<T>(T[] array, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (match == null) throw new ArgumentNullException("match");

			List<T> list = new List<T>();
			for (int i = 0; i < array.Length; ++i)
			{
				if (match(array[i])) list.Add(array[i]);
			}
			return list.ToArray();
		}

		public static int FindIndex<T>(T[] array, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			return FindIndex(array, 0, array.Length, match);
		}

		public static int FindIndex<T>(T[] array, int startIndex, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			return FindIndex(array, startIndex, array.Length - startIndex, match);
		}

		public static int FindIndex<T>(T[] array, int startIndex, int count, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (startIndex < 0 || startIndex > array.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (count < 0 || startIndex > array.Length - count) throw new ArgumentOutOfRangeException("count");
			if (match == null) throw new ArgumentNullException("match");

			int end = startIndex + count;
			for (int i = startIndex; i < end; ++i)
			{
				if (match(array[i])) return i;
			}
			return -1;
		}

		public static T? FindLast<T>(T[] array, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (match == null) throw new ArgumentNullException("match");

			for (int i = array.Length - 1; i >= 0; --i)
			{
				if (match(array[i])) return array[i];
			}
			return default;
		}

		public static int FindLastIndex<T>(T[] array, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			return FindLastIndex(array, array.Length - 1, array.Length, match);
		}

		public static int FindLastIndex<T>(T[] array, int startIndex, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			return FindLastIndex(array, startIndex, startIndex + 1, match);
		}

		/// <summary>Searches backwards: count elements, starting at startIndex.</summary>
		public static int FindLastIndex<T>(T[] array, int startIndex, int count, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (match == null) throw new ArgumentNullException("match");

			if (array.Length == 0)
			{
				// -1 is the only start of a search in an empty array
				if (startIndex != -1) throw new ArgumentOutOfRangeException("startIndex");
			}
			else if (startIndex < 0 || startIndex >= array.Length)
			{
				throw new ArgumentOutOfRangeException("startIndex");
			}
			if (count < 0 || startIndex - count + 1 < 0) throw new ArgumentOutOfRangeException("count");

			int end = startIndex - count;
			for (int i = startIndex; i > end; --i)
			{
				if (match(array[i])) return i;
			}
			return -1;
		}

		public static bool TrueForAll<T>(T[] array, Predicate<T> match)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (match == null) throw new ArgumentNullException("match");

			for (int i = 0; i < array.Length; ++i)
			{
				if (!match(array[i])) return false;
			}
			return true;
		}

		public static void ForEach<T>(T[] array, Action<T> action)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (action == null) throw new ArgumentNullException("action");

			for (int i = 0; i < array.Length; ++i) action(array[i]);
		}

		public static TOutput[] ConvertAll<TInput, TOutput>(TInput[] array, Converter<TInput, TOutput> converter)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (converter == null) throw new ArgumentNullException("converter");

			TOutput[] result = new TOutput[array.Length];
			for (int i = 0; i < array.Length; ++i) result[i] = converter(array[i]);
			return result;
		}

		// ---- sorting ----
		// The sort is not stable; see ArraySortHelper for how its results relate to those of .NET.

		public static void Sort<T>(T[] array)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Length > 1) ArraySortHelper<T>.Sort(new Span<T>(array), (IComparer<T>?)null);
		}

		public static void Sort<T>(T[] array, IComparer<T>? comparer)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Length > 1) ArraySortHelper<T>.Sort(new Span<T>(array), comparer);
		}

		public static void Sort<T>(T[] array, Comparison<T> comparison)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (comparison == null) throw new ArgumentNullException("comparison");
			if (array.Length > 1) ArraySortHelper<T>.Sort(new Span<T>(array), comparison);
		}

		public static void Sort<T>(T[] array, int index, int length)
		{
			Sort(array, index, length, null);
		}

		public static void Sort<T>(T[] array, int index, int length, IComparer<T>? comparer)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			if (length > 1) ArraySortHelper<T>.Sort(new Span<T>(array, index, length), comparer);
		}

		// The sorts of arrays whose element type is not known where they are sorted. The elements are taken
		// out as objects (which boxes values), sorted, and put back.

		public static void Sort(Array array)
		{
			if (array == null) throw new ArgumentNullException("array");
			Sort(array, 0, array.Length, null);
		}

		public static void Sort(Array array, System.Collections.IComparer? comparer)
		{
			if (array == null) throw new ArgumentNullException("array");
			Sort(array, 0, array.Length, comparer);
		}

		public static void Sort(Array array, int index, int length)
		{
			Sort(array, index, length, null);
		}

		/// <summary>Sorts a part of a one-dimensional array in the order of the comparer; without one, in the order of IComparable.</summary>
		public static void Sort(Array array, int index, int length, System.Collections.IComparer? comparer)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array.Rank != 1) throw new RankException("Only single dimension arrays are supported here.");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (array.Length - index < length) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			if (length < 2) return;

			var values = new object?[length];
			for (int i = 0; i != length; ++i) values[i] = array.GetValue(index + i);
			ArraySortHelper<object?>.Sort(new Span<object?>(values), new ObjectComparer(comparer));
			for (int i = 0; i != length; ++i) array.SetValue(values[i], index + i);
		}

		/// <summary>Compares objects with a comparer that is not generic, or as IComparable without one; null comes first.</summary>
		private sealed class ObjectComparer : IComparer<object?>
		{
			private readonly System.Collections.IComparer? _comparer;

			internal ObjectComparer(System.Collections.IComparer? comparer)
			{
				_comparer = comparer;
			}

			public int Compare(object? x, object? y)
			{
				if (_comparer != null) return _comparer.Compare(x, y);
				if (x == y) return 0;
				if (x == null) return -1;
				if (y == null) return 1;
				if (x is IComparable comparable) return comparable.CompareTo(y);
				throw new InvalidOperationException("Failed to compare two elements in the array.", new ArgumentException("At least one object must implement IComparable."));
			}
		}

		/// <summary>Sorts the keys and moves the item at the index of every key along with it.</summary>
		public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items)
		{
			if (keys == null) throw new ArgumentNullException("keys");
			Sort(keys, items, 0, keys.Length, null);
		}

		public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items, IComparer<TKey>? comparer)
		{
			if (keys == null) throw new ArgumentNullException("keys");
			Sort(keys, items, 0, keys.Length, comparer);
		}

		public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items, int index, int length)
		{
			Sort(keys, items, index, length, null);
		}

		public static void Sort<TKey, TValue>(TKey[] keys, TValue[]? items, int index, int length, IComparer<TKey>? comparer)
		{
			if (keys == null) throw new ArgumentNullException("keys");
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (keys.Length - index < length || (items != null && index > items.Length - length))
			{
				throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			}

			if (length <= 1) return;
			if (items == null)
			{
				Sort(keys, index, length, comparer);
				return;
			}
			ArraySortHelper<TKey, TValue>.Sort(new Span<TKey>(keys, index, length), new Span<TValue>(items, index, length), comparer);
		}
	}

	internal static class EmptyArray<T>
	{
		internal static readonly T[] Value = new T[0];
	}
}
