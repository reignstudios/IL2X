using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System
{
	/// <summary>
	/// A position in a sequence, counted from its start or from its end (what ^1 is in C#).
	/// The value is one int: positions from the end are stored as their complement.
	/// </summary>
	public readonly struct Index : IEquatable<Index>
	{
		private readonly int _value;

		public Index(int value, bool fromEnd = false)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			_value = fromEnd ? ~value : value;
		}

		private Index(int value)
		{
			_value = value;
		}

		/// <summary>The first element.</summary>
		public static Index Start => new Index(0);

		/// <summary>The position after the last element.</summary>
		public static Index End => new Index(~0);

		public static Index FromStart(int value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return new Index(value);
		}

		public static Index FromEnd(int value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return new Index(~value);
		}

		/// <summary>The number the index was made with, whichever end it counts from.</summary>
		public int Value => _value < 0 ? ~_value : _value;

		public bool IsFromEnd => _value < 0;

		/// <summary>The position counted from the start of a sequence of the given length. Not checked against the length.</summary>
		public int GetOffset(int length)
		{
			int offset = _value;
			if (IsFromEnd) offset += length + 1;
			return offset;
		}

		public override bool Equals([NotNullWhen(true)] object? value) => value is Index index && _value == index._value;

		public bool Equals(Index other) => _value == other._value;

		public override int GetHashCode() => _value;

		public static implicit operator Index(int value) => FromStart(value);

		public override string ToString() => IsFromEnd ? "^" + ((uint)Value).ToString() : ((uint)Value).ToString();
	}

	/// <summary>A part of a sequence: from an index up to, and without, another (what 1..^1 is in C#).</summary>
	public readonly struct Range : IEquatable<Range>
	{
		public Range(Index start, Index end)
		{
			Start = start;
			End = end;
		}

		/// <summary>The first element of the part.</summary>
		public Index Start { get; }

		/// <summary>The position after the last element of the part.</summary>
		public Index End { get; }

		public static Range StartAt(Index start) => new Range(start, Index.End);

		public static Range EndAt(Index end) => new Range(Index.Start, end);

		public static Range All => new Range(Index.Start, Index.End);

		/// <summary>Where the part starts in a sequence of the given length, and how long it is. Throws when it does not fit.</summary>
		public (int Offset, int Length) GetOffsetAndLength(int length)
		{
			int start = Start.GetOffset(length);
			int end = End.GetOffset(length);
			if ((uint)end > (uint)length || (uint)start > (uint)end) throw new ArgumentOutOfRangeException("length");
			return (start, end - start);
		}

		public override bool Equals([NotNullWhen(true)] object? value) => value is Range range && range.Start.Equals(Start) && range.End.Equals(End);

		public bool Equals(Range other) => other.Start.Equals(Start) && other.End.Equals(End);

		public override int GetHashCode() => Start.GetHashCode() * 31 + End.GetHashCode();

		public override string ToString() => Start.ToString() + ".." + End.ToString();
	}
}
