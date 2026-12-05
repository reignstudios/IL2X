namespace System
{
	// The types behind C# tuples: (int, string) is ValueTuple<int, string>.
	// Deviation from .NET: only the fields the language needs are provided; tuples do not implement
	// the comparison interfaces and Equals compares the elements with their own Equals methods.

	public struct ValueTuple<T1>
	{
		public T1 Item1;

		public ValueTuple(T1 item1)
		{
			Item1 = item1;
		}
	}

	public struct ValueTuple<T1, T2>
	{
		public T1 Item1;
		public T2 Item2;

		public ValueTuple(T1 item1, T2 item2)
		{
			Item1 = item1;
			Item2 = item2;
		}

		public override bool Equals(object? obj)
		{
			return obj is ValueTuple<T1, T2> other && ValueTuple.ElementEquals(Item1, other.Item1) && ValueTuple.ElementEquals(Item2, other.Item2);
		}

		public override int GetHashCode() => ValueTuple.Combine(ValueTuple.ElementHash(Item1), ValueTuple.ElementHash(Item2));
	}

	public struct ValueTuple<T1, T2, T3>
	{
		public T1 Item1;
		public T2 Item2;
		public T3 Item3;

		public ValueTuple(T1 item1, T2 item2, T3 item3)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
		}

		public override bool Equals(object? obj)
		{
			return obj is ValueTuple<T1, T2, T3> other && ValueTuple.ElementEquals(Item1, other.Item1) && ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3);
		}

		public override int GetHashCode()
		{
			return ValueTuple.Combine(ValueTuple.Combine(ValueTuple.ElementHash(Item1), ValueTuple.ElementHash(Item2)), ValueTuple.ElementHash(Item3));
		}
	}

	public struct ValueTuple<T1, T2, T3, T4>
	{
		public T1 Item1;
		public T2 Item2;
		public T3 Item3;
		public T4 Item4;

		public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
			Item4 = item4;
		}

		public override bool Equals(object? obj)
		{
			return obj is ValueTuple<T1, T2, T3, T4> other && ValueTuple.ElementEquals(Item1, other.Item1) && ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3) && ValueTuple.ElementEquals(Item4, other.Item4);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.Combine(ValueTuple.ElementHash(Item1), ValueTuple.ElementHash(Item2));
			return ValueTuple.Combine(ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3)), ValueTuple.ElementHash(Item4));
		}
	}

	/// <summary>Helpers shared by the tuple types.</summary>
	public struct ValueTuple
	{
		internal static bool ElementEquals<T>(T left, T right)
		{
			if (left == null) return right == null;
			return left.Equals(right);
		}

		internal static int ElementHash<T>(T value) => value == null ? 0 : value.GetHashCode();

		internal static int Combine(int left, int right) => (left * 31) ^ right;
	}
}
