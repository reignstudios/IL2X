using System.Collections.Generic;

namespace System
{
	// Searching, comparing and sorting of spans. On this target a span is an array and a range of it, so
	// these are loops over its elements and the methods of Array.
	public static partial class MemoryExtensions
	{
		private static bool Same<T>(T left, T right) => EqualityComparer<T>.Default.Equals(left, right);

		// ---- comparing ----

		/// <summary>The order of two spans: of their first different elements, or of their lengths when one starts with the other.</summary>
		public static int SequenceCompareTo<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other) where T : IComparable<T>?
		{
			int shared = span.Length < other.Length ? span.Length : other.Length;
			Comparer<T> comparer = Comparer<T>.Default;
			for (int i = 0; i != shared; ++i)
			{
				int order = comparer.Compare(span[i], other[i]);
				if (order != 0) return order;
			}
			return span.Length.CompareTo(other.Length);
		}

		public static int SequenceCompareTo<T>(this Span<T> span, ReadOnlySpan<T> other) where T : IComparable<T>? => SequenceCompareTo((ReadOnlySpan<T>)span, other);

		/// <summary>The elements of both spans are equal by the comparer, or by the default comparer of T when it is null.</summary>
		public static bool SequenceEqual<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> other, IEqualityComparer<T>? comparer)
		{
			if (span.Length != other.Length) return false;
			comparer ??= EqualityComparer<T>.Default;
			for (int i = 0; i != span.Length; ++i)
			{
				if (!comparer.Equals(span[i], other[i])) return false;
			}
			return true;
		}

		public static bool SequenceEqual<T>(this Span<T> span, ReadOnlySpan<T> other, IEqualityComparer<T>? comparer) => SequenceEqual((ReadOnlySpan<T>)span, other, comparer);

		// ---- comparing text ----

		/// <summary>The order of two texts, like String.Compare.</summary>
		public static int CompareTo(this ReadOnlySpan<char> span, ReadOnlySpan<char> other, StringComparison comparisonType) => string.Compare(span.ToString(), other.ToString(), comparisonType);

		public static bool Contains(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => span.ToString().IndexOf(value.ToString(), comparisonType) >= 0;

		/// <summary>Index of the first place where the text of value starts, or -1. An empty value is found at 0.</summary>
		public static int IndexOf(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => span.ToString().IndexOf(value.ToString(), comparisonType);

		public static int LastIndexOf(this ReadOnlySpan<char> span, ReadOnlySpan<char> value, StringComparison comparisonType) => span.ToString().LastIndexOf(value.ToString(), comparisonType);

		// ---- searching ----

		/// <summary>Whether an element equals the value by the comparer, or by the default comparer of T when it is null.</summary>
		public static bool Contains<T>(this ReadOnlySpan<T> span, T value, IEqualityComparer<T>? comparer) => IndexOf(span, value, comparer) >= 0;

		public static int IndexOf<T>(this ReadOnlySpan<T> span, T value, IEqualityComparer<T>? comparer)
		{
			comparer ??= EqualityComparer<T>.Default;
			for (int i = 0; i != span.Length; ++i)
			{
				if (comparer.Equals(span[i], value)) return i;
			}
			return -1;
		}

		public static int LastIndexOf<T>(this ReadOnlySpan<T> span, T value, IEqualityComparer<T>? comparer)
		{
			comparer ??= EqualityComparer<T>.Default;
			for (int i = span.Length - 1; i >= 0; --i)
			{
				if (comparer.Equals(span[i], value)) return i;
			}
			return -1;
		}

		private static bool Follows<T>(ReadOnlySpan<T> span, int start, ReadOnlySpan<T> value)
		{
			for (int i = 0; i != value.Length; ++i)
			{
				if (!Same(span[start + i], value[i])) return false;
			}
			return true;
		}

		/// <summary>Index of the first place where all elements of value follow, or -1. An empty value is found at 0.</summary>
		public static int IndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			for (int start = 0; start <= span.Length - value.Length; ++start)
			{
				if (Follows(span, start, value)) return start;
			}
			return -1;
		}

		public static int IndexOf<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>? => IndexOf((ReadOnlySpan<T>)span, value);

		/// <summary>Index of the last place where all elements of value follow, or -1. An empty value is found at the end.</summary>
		public static int LastIndexOf<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>?
		{
			for (int start = span.Length - value.Length; start >= 0; --start)
			{
				if (Follows(span, start, value)) return start;
			}
			return -1;
		}

		public static int LastIndexOf<T>(this Span<T> span, ReadOnlySpan<T> value) where T : IEquatable<T>? => LastIndexOf((ReadOnlySpan<T>)span, value);

		public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				T element = span[i];
				if (Same(element, value0) || Same(element, value1)) return i;
			}
			return -1;
		}

		public static int IndexOfAny<T>(this Span<T> span, T value0, T value1) where T : IEquatable<T>? => IndexOfAny((ReadOnlySpan<T>)span, value0, value1);

		public static int IndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				T element = span[i];
				if (Same(element, value0) || Same(element, value1) || Same(element, value2)) return i;
			}
			return -1;
		}

		public static int IndexOfAny<T>(this Span<T> span, T value0, T value1, T value2) where T : IEquatable<T>? => IndexOfAny((ReadOnlySpan<T>)span, value0, value1, value2);

		private static bool IsOneOf<T>(T element, ReadOnlySpan<T> values)
		{
			for (int i = 0; i != values.Length; ++i)
			{
				if (Same(element, values[i])) return true;
			}
			return false;
		}

		/// <summary>Index of the first element that is equal to one of the values, or -1.</summary>
		public static int IndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				if (IsOneOf(span[i], values)) return i;
			}
			return -1;
		}

		public static int IndexOfAny<T>(this Span<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>? => IndexOfAny((ReadOnlySpan<T>)span, values);

		public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1) where T : IEquatable<T>?
		{
			for (int i = span.Length - 1; i >= 0; --i)
			{
				T element = span[i];
				if (Same(element, value0) || Same(element, value1)) return i;
			}
			return -1;
		}

		public static int LastIndexOfAny<T>(this Span<T> span, T value0, T value1) where T : IEquatable<T>? => LastIndexOfAny((ReadOnlySpan<T>)span, value0, value1);

		public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, T value0, T value1, T value2) where T : IEquatable<T>?
		{
			for (int i = span.Length - 1; i >= 0; --i)
			{
				T element = span[i];
				if (Same(element, value0) || Same(element, value1) || Same(element, value2)) return i;
			}
			return -1;
		}

		public static int LastIndexOfAny<T>(this Span<T> span, T value0, T value1, T value2) where T : IEquatable<T>? => LastIndexOfAny((ReadOnlySpan<T>)span, value0, value1, value2);

		/// <summary>Index of the last element that is equal to one of the values, or -1.</summary>
		public static int LastIndexOfAny<T>(this ReadOnlySpan<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>?
		{
			for (int i = span.Length - 1; i >= 0; --i)
			{
				if (IsOneOf(span[i], values)) return i;
			}
			return -1;
		}

		public static int LastIndexOfAny<T>(this Span<T> span, ReadOnlySpan<T> values) where T : IEquatable<T>? => LastIndexOfAny((ReadOnlySpan<T>)span, values);

		/// <summary>Index of the first element that is not equal to the value, or -1.</summary>
		public static int IndexOfAnyExcept<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				if (!Same(span[i], value)) return i;
			}
			return -1;
		}

		public static int IndexOfAnyExcept<T>(this Span<T> span, T value) where T : IEquatable<T>? => IndexOfAnyExcept((ReadOnlySpan<T>)span, value);

		/// <summary>The number of elements that are equal to the value.</summary>
		public static int Count<T>(this ReadOnlySpan<T> span, T value) where T : IEquatable<T>?
		{
			int count = 0;
			for (int i = 0; i != span.Length; ++i)
			{
				if (Same(span[i], value)) ++count;
			}
			return count;
		}

		public static int Count<T>(this Span<T> span, T value) where T : IEquatable<T>? => Count((ReadOnlySpan<T>)span, value);

		/// <summary>Replaces every element that is equal to oldValue with newValue.</summary>
		public static void Replace<T>(this Span<T> span, T oldValue, T newValue) where T : IEquatable<T>?
		{
			for (int i = 0; i != span.Length; ++i)
			{
				if (Same(span[i], oldValue)) span[i] = newValue;
			}
		}

		// ---- sorted spans ----

		/// <summary>
		/// Searches a sorted span. Returns the index of an element the value compares equal to, or the complement
		/// (~) of the index of the first element that is larger (of the length when there is none).
		/// </summary>
		public static int BinarySearch<T, TComparable>(this ReadOnlySpan<T> span, TComparable comparable) where TComparable : IComparable<T>
		{
			if (comparable == null) throw new ArgumentNullException("comparable");

			int low = 0;
			int high = span.Length - 1;
			while (low <= high)
			{
				int middle = (int)(((uint)high + (uint)low) >> 1);
				int order = comparable.CompareTo(span[middle]);
				if (order == 0) return middle;
				if (order > 0) low = middle + 1;
				else high = middle - 1;
			}
			return ~low;
		}

		public static int BinarySearch<T, TComparable>(this Span<T> span, TComparable comparable) where TComparable : IComparable<T> => BinarySearch<T, TComparable>((ReadOnlySpan<T>)span, comparable);

		public static int BinarySearch<T>(this ReadOnlySpan<T> span, IComparable<T> comparable) => BinarySearch<T, IComparable<T>>(span, comparable);

		public static int BinarySearch<T>(this Span<T> span, IComparable<T> comparable) => BinarySearch<T, IComparable<T>>((ReadOnlySpan<T>)span, comparable);

		/// <summary>Searches a span that is sorted in the order of the comparer; see <see cref="BinarySearch{T}(ReadOnlySpan{T}, IComparable{T})"/> for the result.</summary>
		public static int BinarySearch<T, TComparer>(this ReadOnlySpan<T> span, T value, TComparer comparer) where TComparer : IComparer<T>
		{
			if (comparer == null) throw new ArgumentNullException("comparer");

			int low = 0;
			int high = span.Length - 1;
			while (low <= high)
			{
				int middle = (int)(((uint)high + (uint)low) >> 1);
				int order = comparer.Compare(value, span[middle]);
				if (order == 0) return middle;
				if (order > 0) low = middle + 1;
				else high = middle - 1;
			}
			return ~low;
		}

		public static int BinarySearch<T, TComparer>(this Span<T> span, T value, TComparer comparer) where TComparer : IComparer<T> => BinarySearch((ReadOnlySpan<T>)span, value, comparer);

		/// <summary>
		/// Sorts the elements in the order Array.Sort uses. Elements that compare as equal may end up in another
		/// order than in .NET (neither sort is stable).
		/// </summary>
		public static void Sort<T>(this Span<T> span)
		{
			if (span.Length > 1) Array.Sort(span._array!, span._start, span.Length);
		}

		public static void Sort<T>(this Span<T> span, Comparison<T> comparison)
		{
			if (comparison == null) throw new ArgumentNullException("comparison");
			if (span.Length > 1) Array.Sort(span._array!, span._start, span.Length, Comparer<T>.Create(comparison));
		}

		/// <summary>Sorts the elements in the order of the comparer; with null in the order <see cref="Sort{T}(Span{T})"/> uses.</summary>
		public static void Sort<T, TComparer>(this Span<T> span, TComparer comparer) where TComparer : IComparer<T>?
		{
			if (span.Length > 1) Array.Sort(span._array!, span._start, span.Length, comparer);
		}
	}
}
