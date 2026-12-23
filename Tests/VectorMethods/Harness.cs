using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

#pragma warning disable CS8500 // pointers to generic types: the vectors only hold primitive values

// The loops that give a method of one vector type every part of the test numbers and compare its results with the plain
// ones. The five parts are the same text with the name of the vector type replaced; Vector<T> has no methods that return
// two vectors, no Shuffle and no methods of its own for memory, so it has no checks of those.
internal static partial class Program
{
	// ---- Vector64<T> ----

	private static void Check164<T>(string name, T[] values, T[] expected, Func<Vector64<T>, Vector64<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector64<T>.Count <= values.Length; at += Vector64<T>.Count)
		{
			Vector64<T> got = method(Vector64.Create(values, at));
			for (int i = 0; i < Vector64<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector64." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check264<T>(string name, T[] left, T[] right, T[] expected, Func<Vector64<T>, Vector64<T>, Vector64<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector64<T>.Count <= left.Length; at += Vector64<T>.Count)
		{
			Vector64<T> got = method(Vector64.Create(left, at), Vector64.Create(right, at));
			for (int i = 0; i < Vector64<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector64." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check364<T>(string name, T[] first, T[] second, T[] third, T[] expected, Func<Vector64<T>, Vector64<T>, Vector64<T>, Vector64<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector64<T>.Count <= first.Length; at += Vector64<T>.Count)
		{
			Vector64<T> got = method(Vector64.Create(first, at), Vector64.Create(second, at), Vector64.Create(third, at));
			for (int i = 0; i < Vector64<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector64." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method whose result has elements of another type, as many as the operand has.</summary>
	private static void Convert64<TFrom, TTo>(string name, TFrom[] values, TTo[] expected, Func<Vector64<TFrom>, Vector64<TTo>> method)
	{
		for (int at = 0; at + Vector64<TFrom>.Count <= values.Length; at += Vector64<TFrom>.Count)
		{
			Vector64<TTo> got = method(Vector64.Create(values, at));
			for (int i = 0; i < Vector64<TFrom>.Count; i++)
			{
				if (Same(got[i], expected[at + i], Bitwise)) continue;
				Fail("Vector64." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method that makes one vector of the elements of two, each with half as many bits.</summary>
	private static void Narrow64<TWide, TNarrow>(string name, TWide[] lower, TWide[] upper, TNarrow[] expectedLower, TNarrow[] expectedUpper, Func<Vector64<TWide>, Vector64<TWide>, Vector64<TNarrow>> method)
	{
		int count = Vector64<TWide>.Count;
		for (int at = 0; at + count <= lower.Length; at += count)
		{
			Vector64<TNarrow> got = method(Vector64.Create(lower, at), Vector64.Create(upper, at));
			for (int i = 0; i < count; i++)
			{
				if (Same(got[i], expectedLower[at + i], Number) && Same(got[i + count], expectedUpper[at + i], Number)) continue;
				Fail("Vector64." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The two methods that make a vector of one half of the elements of another, each with twice as many bits.</summary>
	private static void Widen64<TNarrow, TWide>(string name, TNarrow[] values, TWide[] expected, Func<Vector64<TNarrow>, Vector64<TWide>> lower, Func<Vector64<TNarrow>, Vector64<TWide>> upper)
	{
		int count = Vector64<TWide>.Count;
		for (int at = 0; at + 2 * count <= values.Length; at += 2 * count)
		{
			Vector64<TNarrow> source = Vector64.Create(values, at);
			Vector64<TWide> gotLower = lower(source), gotUpper = upper(source);
			for (int i = 0; i < count; i++)
			{
				if (Same(gotLower[i], expected[at + i], Number) && Same(gotUpper[i], expected[at + count + i], Number)) continue;
				Fail("Vector64." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A vector whose elements follow from their index.</summary>
	private static void Sequence64<T>(string name, Vector64<T> got, Func<int, T> plain, int how = Bitwise)
	{
		for (int i = 0; i < Vector64<T>.Count; i++)
		{
			if (Same(got[i], plain(i), how)) continue;
			Fail("Vector64." + name + " at " + i.ToString());
			return;
		}
	}

	/// <summary>The methods that look for a value among the elements, and for elements with all bits set.</summary>
	private static void Search64<T>(string type, T[] values)
	{
		int count = Vector64<T>.Count;
		T ones = FromBits<T>(-1);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector64<T> vector = Vector64.Create(values, at);

			// every element of the vector is looked for, and one more number
			for (int k = 0; k <= count; k++)
			{
				T value = k < count ? values[at + k] : FromBits<T>(0x55);
				int found = 0, first = -1, last = -1;
				for (int i = 0; i < count; i++)
				{
					if (!AreEqual(values[at + i], value)) continue;
					found++;
					if (first < 0) first = i;
					last = i;
				}
				if (Vector64.Count(vector, value) != found) Fail("Vector64.Count<" + type + "> at " + (at + k).ToString());
				if (Vector64.IndexOf(vector, value) != first) Fail("Vector64.IndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector64.LastIndexOf(vector, value) != last) Fail("Vector64.LastIndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector64.All(vector, value) != (found == count)) Fail("Vector64.All<" + type + "> at " + (at + k).ToString());
				if (Vector64.Any(vector, value) != (found > 0)) Fail("Vector64.Any<" + type + "> at " + (at + k).ToString());
				if (Vector64.None(vector, value) != (found == 0)) Fail("Vector64.None<" + type + "> at " + (at + k).ToString());
			}
		}

		// all bits set in no element, in every third, in the last one, in all but the first, in all
		T[] some = new T[count];
		for (int pattern = 0; pattern < 5; pattern++)
		{
			int found = 0, first = -1, last = -1;
			for (int i = 0; i < count; i++)
			{
				bool set = pattern == 1 ? i % 3 == 1 : pattern == 2 ? i == count - 1 : pattern == 3 ? i > 0 : pattern == 4;
				some[i] = set ? ones : values[20 + i % 40];
				if (Bits(some[i]) != Bits(ones)) continue;
				found++;
				if (first < 0) first = i;
				last = i;
			}
			Vector64<T> vector = Vector64.Create(some, 0);
			if (Vector64.CountWhereAllBitsSet(vector) != found) Fail("Vector64.CountWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector64.IndexOfWhereAllBitsSet(vector) != first) Fail("Vector64.IndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector64.LastIndexOfWhereAllBitsSet(vector) != last) Fail("Vector64.LastIndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector64.AllWhereAllBitsSet(vector) != (found == count)) Fail("Vector64.AllWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector64.AnyWhereAllBitsSet(vector) != (found > 0)) Fail("Vector64.AnyWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector64.NoneWhereAllBitsSet(vector) != (found == 0)) Fail("Vector64.NoneWhereAllBitsSet<" + type + "> " + pattern.ToString());
		}
	}

	/// <summary>The methods that put the elements of one or two vectors into another order.</summary>
	private static void Order64<T>(string type, T[] left, T[] right)
	{
		int count = Vector64<T>.Count, half = count / 2;
		for (int at = 0; at + count <= left.Length; at += count)
		{
			Vector64<T> a = Vector64.Create(left, at), b = Vector64.Create(right, at);
			Vector64<T> reverse = Vector64.Reverse(a), zipLower = Vector64.ZipLower(a, b), zipUpper = Vector64.ZipUpper(a, b), unzipEven = Vector64.UnzipEven(a, b), unzipOdd = Vector64.UnzipOdd(a, b);
			var zip = Vector64.Zip(a, b);
			var unzip = Vector64.Unzip(a, b);
			bool right1 = true, right2 = true, right3 = true, right4 = true;
			for (int i = 0; i < count; i++)
			{
				if (Bits(reverse[i]) != Bits(left[at + count - 1 - i])) right1 = false;

				T lower = (i & 1) == 0 ? left[at + i / 2] : right[at + i / 2];
				T upper = (i & 1) == 0 ? left[at + half + i / 2] : right[at + half + i / 2];
				if (Bits(zipLower[i]) != Bits(lower) || Bits(zipUpper[i]) != Bits(upper)) right2 = false;
				if (Bits(zip.Lower[i]) != Bits(lower) || Bits(zip.Upper[i]) != Bits(upper)) right2 = false;

				// a vector of one element has an even element and no odd one
				T even = 2 * i < count ? left[at + 2 * i] : right[at + 2 * i - count];
				T odd = count == 1 ? FromBits<T>(0) : 2 * i + 1 < count ? left[at + 2 * i + 1] : right[at + 2 * i + 1 - count];
				if (Bits(unzipEven[i]) != Bits(even) || Bits(unzipOdd[i]) != Bits(odd)) right3 = false;
				if (Bits(unzip.Even[i]) != Bits(even) || Bits(unzip.Odd[i]) != Bits(odd)) right3 = false;
			}
			if (count > 1)
			{
				Vector64<T> lowerLower = Vector64.ConcatLowerLower(a, b), lowerUpper = Vector64.ConcatLowerUpper(a, b), upperLower = Vector64.ConcatUpperLower(a, b), upperUpper = Vector64.ConcatUpperUpper(a, b);
				for (int i = 0; i < count; i++)
				{
					if (Bits(lowerLower[i]) != Bits(i < half ? left[at + i] : right[at + i - half])) right4 = false;
					if (Bits(lowerUpper[i]) != Bits(i < half ? left[at + i] : right[at + i])) right4 = false;
					if (Bits(upperLower[i]) != Bits(i < half ? left[at + half + i] : right[at + i - half])) right4 = false;
					if (Bits(upperUpper[i]) != Bits(i < half ? left[at + half + i] : right[at + i])) right4 = false;
				}
			}
			if (!right1) Fail("Vector64.Reverse<" + type + "> at " + at.ToString());
			if (!right2) Fail("Vector64.Zip<" + type + "> at " + at.ToString());
			if (!right3) Fail("Vector64.Unzip<" + type + "> at " + at.ToString());
			if (!right4) Fail("Vector64.Concat<" + type + "> at " + at.ToString());
		}
	}

	/// <summary>Shuffle and ShuffleNative with indices inside the vector, where the two are the same.</summary>
	private static void Shuffle64<T, TIndex>(string type, T[] values, Func<Vector64<T>, Vector64<TIndex>, Vector64<T>> shuffle, Func<Vector64<T>, Vector64<TIndex>, Vector64<T>> native)
	{
		int count = Vector64<T>.Count;
		TIndex[] order = new TIndex[count];
		for (int i = 0; i < count; i++) order[i] = FromBits<TIndex>((i * 3 + 1) % count);
		Vector64<TIndex> indices = Vector64.Create(order, 0);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector64<T> vector = Vector64.Create(values, at), got = shuffle(vector, indices), gotNative = native(vector, indices);
			for (int i = 0; i < count; i++)
			{
				T expected = values[at + (i * 3 + 1) % count];
				if (Bits(got[i]) == Bits(expected) && Bits(gotNative[i]) == Bits(expected)) continue;
				Fail("Vector64.ShuffleNative<" + type + "> at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The loads and stores that tell the processor to keep the memory out of its cache: here they are the aligned ones.</summary>
	private static unsafe void NonTemporal64<T>(string type, T[] values)
	{
		int count = Vector64<T>.Count;
		byte* memory = (byte*)NativeMemory.AlignedAlloc(256, 64);
		for (int i = 0; i < 256; i++) memory[i] = 0;
		Vector64<T> vector = Vector64.Create(values, 24 % (65 - count));
		vector.StoreAlignedNonTemporal((T*)memory);
		Vector64<T> got = Vector64.LoadAlignedNonTemporal((T*)memory);
		for (int i = 0; i < count; i++)
		{
			if (Bits(got[i]) == Bits(vector[i]) && Bits(((T*)memory)[i]) == Bits(vector[i])) continue;
			Fail("Vector64.LoadAlignedNonTemporal<" + type + ">");
			break;
		}
		for (int i = count * sizeof(T); i < 256; i++)
		{
			if (memory[i] == 0) continue;
			Fail("Vector64.StoreAlignedNonTemporal<" + type + "> wrote behind the vector");
			break;
		}
		NativeMemory.AlignedFree(memory);
	}

	// ---- Vector128<T> ----

	private static void Check1128<T>(string name, T[] values, T[] expected, Func<Vector128<T>, Vector128<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector128<T>.Count <= values.Length; at += Vector128<T>.Count)
		{
			Vector128<T> got = method(Vector128.Create(values, at));
			for (int i = 0; i < Vector128<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector128." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check2128<T>(string name, T[] left, T[] right, T[] expected, Func<Vector128<T>, Vector128<T>, Vector128<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector128<T>.Count <= left.Length; at += Vector128<T>.Count)
		{
			Vector128<T> got = method(Vector128.Create(left, at), Vector128.Create(right, at));
			for (int i = 0; i < Vector128<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector128." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check3128<T>(string name, T[] first, T[] second, T[] third, T[] expected, Func<Vector128<T>, Vector128<T>, Vector128<T>, Vector128<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector128<T>.Count <= first.Length; at += Vector128<T>.Count)
		{
			Vector128<T> got = method(Vector128.Create(first, at), Vector128.Create(second, at), Vector128.Create(third, at));
			for (int i = 0; i < Vector128<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector128." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method whose result has elements of another type, as many as the operand has.</summary>
	private static void Convert128<TFrom, TTo>(string name, TFrom[] values, TTo[] expected, Func<Vector128<TFrom>, Vector128<TTo>> method)
	{
		for (int at = 0; at + Vector128<TFrom>.Count <= values.Length; at += Vector128<TFrom>.Count)
		{
			Vector128<TTo> got = method(Vector128.Create(values, at));
			for (int i = 0; i < Vector128<TFrom>.Count; i++)
			{
				if (Same(got[i], expected[at + i], Bitwise)) continue;
				Fail("Vector128." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method that makes one vector of the elements of two, each with half as many bits.</summary>
	private static void Narrow128<TWide, TNarrow>(string name, TWide[] lower, TWide[] upper, TNarrow[] expectedLower, TNarrow[] expectedUpper, Func<Vector128<TWide>, Vector128<TWide>, Vector128<TNarrow>> method)
	{
		int count = Vector128<TWide>.Count;
		for (int at = 0; at + count <= lower.Length; at += count)
		{
			Vector128<TNarrow> got = method(Vector128.Create(lower, at), Vector128.Create(upper, at));
			for (int i = 0; i < count; i++)
			{
				if (Same(got[i], expectedLower[at + i], Number) && Same(got[i + count], expectedUpper[at + i], Number)) continue;
				Fail("Vector128." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The two methods that make a vector of one half of the elements of another, each with twice as many bits.</summary>
	private static void Widen128<TNarrow, TWide>(string name, TNarrow[] values, TWide[] expected, Func<Vector128<TNarrow>, Vector128<TWide>> lower, Func<Vector128<TNarrow>, Vector128<TWide>> upper)
	{
		int count = Vector128<TWide>.Count;
		for (int at = 0; at + 2 * count <= values.Length; at += 2 * count)
		{
			Vector128<TNarrow> source = Vector128.Create(values, at);
			Vector128<TWide> gotLower = lower(source), gotUpper = upper(source);
			for (int i = 0; i < count; i++)
			{
				if (Same(gotLower[i], expected[at + i], Number) && Same(gotUpper[i], expected[at + count + i], Number)) continue;
				Fail("Vector128." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A vector whose elements follow from their index.</summary>
	private static void Sequence128<T>(string name, Vector128<T> got, Func<int, T> plain, int how = Bitwise)
	{
		for (int i = 0; i < Vector128<T>.Count; i++)
		{
			if (Same(got[i], plain(i), how)) continue;
			Fail("Vector128." + name + " at " + i.ToString());
			return;
		}
	}

	/// <summary>The methods that look for a value among the elements, and for elements with all bits set.</summary>
	private static void Search128<T>(string type, T[] values)
	{
		int count = Vector128<T>.Count;
		T ones = FromBits<T>(-1);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector128<T> vector = Vector128.Create(values, at);

			// every element of the vector is looked for, and one more number
			for (int k = 0; k <= count; k++)
			{
				T value = k < count ? values[at + k] : FromBits<T>(0x55);
				int found = 0, first = -1, last = -1;
				for (int i = 0; i < count; i++)
				{
					if (!AreEqual(values[at + i], value)) continue;
					found++;
					if (first < 0) first = i;
					last = i;
				}
				if (Vector128.Count(vector, value) != found) Fail("Vector128.Count<" + type + "> at " + (at + k).ToString());
				if (Vector128.IndexOf(vector, value) != first) Fail("Vector128.IndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector128.LastIndexOf(vector, value) != last) Fail("Vector128.LastIndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector128.All(vector, value) != (found == count)) Fail("Vector128.All<" + type + "> at " + (at + k).ToString());
				if (Vector128.Any(vector, value) != (found > 0)) Fail("Vector128.Any<" + type + "> at " + (at + k).ToString());
				if (Vector128.None(vector, value) != (found == 0)) Fail("Vector128.None<" + type + "> at " + (at + k).ToString());
			}
		}

		// all bits set in no element, in every third, in the last one, in all but the first, in all
		T[] some = new T[count];
		for (int pattern = 0; pattern < 5; pattern++)
		{
			int found = 0, first = -1, last = -1;
			for (int i = 0; i < count; i++)
			{
				bool set = pattern == 1 ? i % 3 == 1 : pattern == 2 ? i == count - 1 : pattern == 3 ? i > 0 : pattern == 4;
				some[i] = set ? ones : values[20 + i % 40];
				if (Bits(some[i]) != Bits(ones)) continue;
				found++;
				if (first < 0) first = i;
				last = i;
			}
			Vector128<T> vector = Vector128.Create(some, 0);
			if (Vector128.CountWhereAllBitsSet(vector) != found) Fail("Vector128.CountWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector128.IndexOfWhereAllBitsSet(vector) != first) Fail("Vector128.IndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector128.LastIndexOfWhereAllBitsSet(vector) != last) Fail("Vector128.LastIndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector128.AllWhereAllBitsSet(vector) != (found == count)) Fail("Vector128.AllWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector128.AnyWhereAllBitsSet(vector) != (found > 0)) Fail("Vector128.AnyWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector128.NoneWhereAllBitsSet(vector) != (found == 0)) Fail("Vector128.NoneWhereAllBitsSet<" + type + "> " + pattern.ToString());
		}
	}

	/// <summary>The methods that put the elements of one or two vectors into another order.</summary>
	private static void Order128<T>(string type, T[] left, T[] right)
	{
		int count = Vector128<T>.Count, half = count / 2;
		for (int at = 0; at + count <= left.Length; at += count)
		{
			Vector128<T> a = Vector128.Create(left, at), b = Vector128.Create(right, at);
			Vector128<T> reverse = Vector128.Reverse(a), zipLower = Vector128.ZipLower(a, b), zipUpper = Vector128.ZipUpper(a, b), unzipEven = Vector128.UnzipEven(a, b), unzipOdd = Vector128.UnzipOdd(a, b);
			var zip = Vector128.Zip(a, b);
			var unzip = Vector128.Unzip(a, b);
			bool right1 = true, right2 = true, right3 = true, right4 = true;
			for (int i = 0; i < count; i++)
			{
				if (Bits(reverse[i]) != Bits(left[at + count - 1 - i])) right1 = false;

				T lower = (i & 1) == 0 ? left[at + i / 2] : right[at + i / 2];
				T upper = (i & 1) == 0 ? left[at + half + i / 2] : right[at + half + i / 2];
				if (Bits(zipLower[i]) != Bits(lower) || Bits(zipUpper[i]) != Bits(upper)) right2 = false;
				if (Bits(zip.Lower[i]) != Bits(lower) || Bits(zip.Upper[i]) != Bits(upper)) right2 = false;

				// a vector of one element has an even element and no odd one
				T even = 2 * i < count ? left[at + 2 * i] : right[at + 2 * i - count];
				T odd = count == 1 ? FromBits<T>(0) : 2 * i + 1 < count ? left[at + 2 * i + 1] : right[at + 2 * i + 1 - count];
				if (Bits(unzipEven[i]) != Bits(even) || Bits(unzipOdd[i]) != Bits(odd)) right3 = false;
				if (Bits(unzip.Even[i]) != Bits(even) || Bits(unzip.Odd[i]) != Bits(odd)) right3 = false;
			}
			if (count > 1)
			{
				Vector128<T> lowerLower = Vector128.ConcatLowerLower(a, b), lowerUpper = Vector128.ConcatLowerUpper(a, b), upperLower = Vector128.ConcatUpperLower(a, b), upperUpper = Vector128.ConcatUpperUpper(a, b);
				for (int i = 0; i < count; i++)
				{
					if (Bits(lowerLower[i]) != Bits(i < half ? left[at + i] : right[at + i - half])) right4 = false;
					if (Bits(lowerUpper[i]) != Bits(i < half ? left[at + i] : right[at + i])) right4 = false;
					if (Bits(upperLower[i]) != Bits(i < half ? left[at + half + i] : right[at + i - half])) right4 = false;
					if (Bits(upperUpper[i]) != Bits(i < half ? left[at + half + i] : right[at + i])) right4 = false;
				}
			}
			if (!right1) Fail("Vector128.Reverse<" + type + "> at " + at.ToString());
			if (!right2) Fail("Vector128.Zip<" + type + "> at " + at.ToString());
			if (!right3) Fail("Vector128.Unzip<" + type + "> at " + at.ToString());
			if (!right4) Fail("Vector128.Concat<" + type + "> at " + at.ToString());
		}
	}

	/// <summary>Shuffle and ShuffleNative with indices inside the vector, where the two are the same.</summary>
	private static void Shuffle128<T, TIndex>(string type, T[] values, Func<Vector128<T>, Vector128<TIndex>, Vector128<T>> shuffle, Func<Vector128<T>, Vector128<TIndex>, Vector128<T>> native)
	{
		int count = Vector128<T>.Count;
		TIndex[] order = new TIndex[count];
		for (int i = 0; i < count; i++) order[i] = FromBits<TIndex>((i * 3 + 1) % count);
		Vector128<TIndex> indices = Vector128.Create(order, 0);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector128<T> vector = Vector128.Create(values, at), got = shuffle(vector, indices), gotNative = native(vector, indices);
			for (int i = 0; i < count; i++)
			{
				T expected = values[at + (i * 3 + 1) % count];
				if (Bits(got[i]) == Bits(expected) && Bits(gotNative[i]) == Bits(expected)) continue;
				Fail("Vector128.ShuffleNative<" + type + "> at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The loads and stores that tell the processor to keep the memory out of its cache: here they are the aligned ones.</summary>
	private static unsafe void NonTemporal128<T>(string type, T[] values)
	{
		int count = Vector128<T>.Count;
		byte* memory = (byte*)NativeMemory.AlignedAlloc(256, 64);
		for (int i = 0; i < 256; i++) memory[i] = 0;
		Vector128<T> vector = Vector128.Create(values, 24 % (65 - count));
		vector.StoreAlignedNonTemporal((T*)memory);
		Vector128<T> got = Vector128.LoadAlignedNonTemporal((T*)memory);
		for (int i = 0; i < count; i++)
		{
			if (Bits(got[i]) == Bits(vector[i]) && Bits(((T*)memory)[i]) == Bits(vector[i])) continue;
			Fail("Vector128.LoadAlignedNonTemporal<" + type + ">");
			break;
		}
		for (int i = count * sizeof(T); i < 256; i++)
		{
			if (memory[i] == 0) continue;
			Fail("Vector128.StoreAlignedNonTemporal<" + type + "> wrote behind the vector");
			break;
		}
		NativeMemory.AlignedFree(memory);
	}

	// ---- Vector256<T> ----

	private static void Check1256<T>(string name, T[] values, T[] expected, Func<Vector256<T>, Vector256<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector256<T>.Count <= values.Length; at += Vector256<T>.Count)
		{
			Vector256<T> got = method(Vector256.Create(values, at));
			for (int i = 0; i < Vector256<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector256." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check2256<T>(string name, T[] left, T[] right, T[] expected, Func<Vector256<T>, Vector256<T>, Vector256<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector256<T>.Count <= left.Length; at += Vector256<T>.Count)
		{
			Vector256<T> got = method(Vector256.Create(left, at), Vector256.Create(right, at));
			for (int i = 0; i < Vector256<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector256." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check3256<T>(string name, T[] first, T[] second, T[] third, T[] expected, Func<Vector256<T>, Vector256<T>, Vector256<T>, Vector256<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector256<T>.Count <= first.Length; at += Vector256<T>.Count)
		{
			Vector256<T> got = method(Vector256.Create(first, at), Vector256.Create(second, at), Vector256.Create(third, at));
			for (int i = 0; i < Vector256<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector256." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method whose result has elements of another type, as many as the operand has.</summary>
	private static void Convert256<TFrom, TTo>(string name, TFrom[] values, TTo[] expected, Func<Vector256<TFrom>, Vector256<TTo>> method)
	{
		for (int at = 0; at + Vector256<TFrom>.Count <= values.Length; at += Vector256<TFrom>.Count)
		{
			Vector256<TTo> got = method(Vector256.Create(values, at));
			for (int i = 0; i < Vector256<TFrom>.Count; i++)
			{
				if (Same(got[i], expected[at + i], Bitwise)) continue;
				Fail("Vector256." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method that makes one vector of the elements of two, each with half as many bits.</summary>
	private static void Narrow256<TWide, TNarrow>(string name, TWide[] lower, TWide[] upper, TNarrow[] expectedLower, TNarrow[] expectedUpper, Func<Vector256<TWide>, Vector256<TWide>, Vector256<TNarrow>> method)
	{
		int count = Vector256<TWide>.Count;
		for (int at = 0; at + count <= lower.Length; at += count)
		{
			Vector256<TNarrow> got = method(Vector256.Create(lower, at), Vector256.Create(upper, at));
			for (int i = 0; i < count; i++)
			{
				if (Same(got[i], expectedLower[at + i], Number) && Same(got[i + count], expectedUpper[at + i], Number)) continue;
				Fail("Vector256." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The two methods that make a vector of one half of the elements of another, each with twice as many bits.</summary>
	private static void Widen256<TNarrow, TWide>(string name, TNarrow[] values, TWide[] expected, Func<Vector256<TNarrow>, Vector256<TWide>> lower, Func<Vector256<TNarrow>, Vector256<TWide>> upper)
	{
		int count = Vector256<TWide>.Count;
		for (int at = 0; at + 2 * count <= values.Length; at += 2 * count)
		{
			Vector256<TNarrow> source = Vector256.Create(values, at);
			Vector256<TWide> gotLower = lower(source), gotUpper = upper(source);
			for (int i = 0; i < count; i++)
			{
				if (Same(gotLower[i], expected[at + i], Number) && Same(gotUpper[i], expected[at + count + i], Number)) continue;
				Fail("Vector256." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A vector whose elements follow from their index.</summary>
	private static void Sequence256<T>(string name, Vector256<T> got, Func<int, T> plain, int how = Bitwise)
	{
		for (int i = 0; i < Vector256<T>.Count; i++)
		{
			if (Same(got[i], plain(i), how)) continue;
			Fail("Vector256." + name + " at " + i.ToString());
			return;
		}
	}

	/// <summary>The methods that look for a value among the elements, and for elements with all bits set.</summary>
	private static void Search256<T>(string type, T[] values)
	{
		int count = Vector256<T>.Count;
		T ones = FromBits<T>(-1);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector256<T> vector = Vector256.Create(values, at);

			// every element of the vector is looked for, and one more number
			for (int k = 0; k <= count; k++)
			{
				T value = k < count ? values[at + k] : FromBits<T>(0x55);
				int found = 0, first = -1, last = -1;
				for (int i = 0; i < count; i++)
				{
					if (!AreEqual(values[at + i], value)) continue;
					found++;
					if (first < 0) first = i;
					last = i;
				}
				if (Vector256.Count(vector, value) != found) Fail("Vector256.Count<" + type + "> at " + (at + k).ToString());
				if (Vector256.IndexOf(vector, value) != first) Fail("Vector256.IndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector256.LastIndexOf(vector, value) != last) Fail("Vector256.LastIndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector256.All(vector, value) != (found == count)) Fail("Vector256.All<" + type + "> at " + (at + k).ToString());
				if (Vector256.Any(vector, value) != (found > 0)) Fail("Vector256.Any<" + type + "> at " + (at + k).ToString());
				if (Vector256.None(vector, value) != (found == 0)) Fail("Vector256.None<" + type + "> at " + (at + k).ToString());
			}
		}

		// all bits set in no element, in every third, in the last one, in all but the first, in all
		T[] some = new T[count];
		for (int pattern = 0; pattern < 5; pattern++)
		{
			int found = 0, first = -1, last = -1;
			for (int i = 0; i < count; i++)
			{
				bool set = pattern == 1 ? i % 3 == 1 : pattern == 2 ? i == count - 1 : pattern == 3 ? i > 0 : pattern == 4;
				some[i] = set ? ones : values[20 + i % 40];
				if (Bits(some[i]) != Bits(ones)) continue;
				found++;
				if (first < 0) first = i;
				last = i;
			}
			Vector256<T> vector = Vector256.Create(some, 0);
			if (Vector256.CountWhereAllBitsSet(vector) != found) Fail("Vector256.CountWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector256.IndexOfWhereAllBitsSet(vector) != first) Fail("Vector256.IndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector256.LastIndexOfWhereAllBitsSet(vector) != last) Fail("Vector256.LastIndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector256.AllWhereAllBitsSet(vector) != (found == count)) Fail("Vector256.AllWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector256.AnyWhereAllBitsSet(vector) != (found > 0)) Fail("Vector256.AnyWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector256.NoneWhereAllBitsSet(vector) != (found == 0)) Fail("Vector256.NoneWhereAllBitsSet<" + type + "> " + pattern.ToString());
		}
	}

	/// <summary>The methods that put the elements of one or two vectors into another order.</summary>
	private static void Order256<T>(string type, T[] left, T[] right)
	{
		int count = Vector256<T>.Count, half = count / 2;
		for (int at = 0; at + count <= left.Length; at += count)
		{
			Vector256<T> a = Vector256.Create(left, at), b = Vector256.Create(right, at);
			Vector256<T> reverse = Vector256.Reverse(a), zipLower = Vector256.ZipLower(a, b), zipUpper = Vector256.ZipUpper(a, b), unzipEven = Vector256.UnzipEven(a, b), unzipOdd = Vector256.UnzipOdd(a, b);
			var zip = Vector256.Zip(a, b);
			var unzip = Vector256.Unzip(a, b);
			bool right1 = true, right2 = true, right3 = true, right4 = true;
			for (int i = 0; i < count; i++)
			{
				if (Bits(reverse[i]) != Bits(left[at + count - 1 - i])) right1 = false;

				T lower = (i & 1) == 0 ? left[at + i / 2] : right[at + i / 2];
				T upper = (i & 1) == 0 ? left[at + half + i / 2] : right[at + half + i / 2];
				if (Bits(zipLower[i]) != Bits(lower) || Bits(zipUpper[i]) != Bits(upper)) right2 = false;
				if (Bits(zip.Lower[i]) != Bits(lower) || Bits(zip.Upper[i]) != Bits(upper)) right2 = false;

				// a vector of one element has an even element and no odd one
				T even = 2 * i < count ? left[at + 2 * i] : right[at + 2 * i - count];
				T odd = count == 1 ? FromBits<T>(0) : 2 * i + 1 < count ? left[at + 2 * i + 1] : right[at + 2 * i + 1 - count];
				if (Bits(unzipEven[i]) != Bits(even) || Bits(unzipOdd[i]) != Bits(odd)) right3 = false;
				if (Bits(unzip.Even[i]) != Bits(even) || Bits(unzip.Odd[i]) != Bits(odd)) right3 = false;
			}
			if (count > 1)
			{
				Vector256<T> lowerLower = Vector256.ConcatLowerLower(a, b), lowerUpper = Vector256.ConcatLowerUpper(a, b), upperLower = Vector256.ConcatUpperLower(a, b), upperUpper = Vector256.ConcatUpperUpper(a, b);
				for (int i = 0; i < count; i++)
				{
					if (Bits(lowerLower[i]) != Bits(i < half ? left[at + i] : right[at + i - half])) right4 = false;
					if (Bits(lowerUpper[i]) != Bits(i < half ? left[at + i] : right[at + i])) right4 = false;
					if (Bits(upperLower[i]) != Bits(i < half ? left[at + half + i] : right[at + i - half])) right4 = false;
					if (Bits(upperUpper[i]) != Bits(i < half ? left[at + half + i] : right[at + i])) right4 = false;
				}
			}
			if (!right1) Fail("Vector256.Reverse<" + type + "> at " + at.ToString());
			if (!right2) Fail("Vector256.Zip<" + type + "> at " + at.ToString());
			if (!right3) Fail("Vector256.Unzip<" + type + "> at " + at.ToString());
			if (!right4) Fail("Vector256.Concat<" + type + "> at " + at.ToString());
		}
	}

	/// <summary>Shuffle and ShuffleNative with indices inside the vector, where the two are the same.</summary>
	private static void Shuffle256<T, TIndex>(string type, T[] values, Func<Vector256<T>, Vector256<TIndex>, Vector256<T>> shuffle, Func<Vector256<T>, Vector256<TIndex>, Vector256<T>> native)
	{
		int count = Vector256<T>.Count;
		TIndex[] order = new TIndex[count];
		for (int i = 0; i < count; i++) order[i] = FromBits<TIndex>((i * 3 + 1) % count);
		Vector256<TIndex> indices = Vector256.Create(order, 0);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector256<T> vector = Vector256.Create(values, at), got = shuffle(vector, indices), gotNative = native(vector, indices);
			for (int i = 0; i < count; i++)
			{
				T expected = values[at + (i * 3 + 1) % count];
				if (Bits(got[i]) == Bits(expected) && Bits(gotNative[i]) == Bits(expected)) continue;
				Fail("Vector256.ShuffleNative<" + type + "> at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The loads and stores that tell the processor to keep the memory out of its cache: here they are the aligned ones.</summary>
	private static unsafe void NonTemporal256<T>(string type, T[] values)
	{
		int count = Vector256<T>.Count;
		byte* memory = (byte*)NativeMemory.AlignedAlloc(256, 64);
		for (int i = 0; i < 256; i++) memory[i] = 0;
		Vector256<T> vector = Vector256.Create(values, 24 % (65 - count));
		vector.StoreAlignedNonTemporal((T*)memory);
		Vector256<T> got = Vector256.LoadAlignedNonTemporal((T*)memory);
		for (int i = 0; i < count; i++)
		{
			if (Bits(got[i]) == Bits(vector[i]) && Bits(((T*)memory)[i]) == Bits(vector[i])) continue;
			Fail("Vector256.LoadAlignedNonTemporal<" + type + ">");
			break;
		}
		for (int i = count * sizeof(T); i < 256; i++)
		{
			if (memory[i] == 0) continue;
			Fail("Vector256.StoreAlignedNonTemporal<" + type + "> wrote behind the vector");
			break;
		}
		NativeMemory.AlignedFree(memory);
	}

	// ---- Vector512<T> ----

	private static void Check1512<T>(string name, T[] values, T[] expected, Func<Vector512<T>, Vector512<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector512<T>.Count <= values.Length; at += Vector512<T>.Count)
		{
			Vector512<T> got = method(Vector512.Create(values, at));
			for (int i = 0; i < Vector512<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector512." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check2512<T>(string name, T[] left, T[] right, T[] expected, Func<Vector512<T>, Vector512<T>, Vector512<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector512<T>.Count <= left.Length; at += Vector512<T>.Count)
		{
			Vector512<T> got = method(Vector512.Create(left, at), Vector512.Create(right, at));
			for (int i = 0; i < Vector512<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector512." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check3512<T>(string name, T[] first, T[] second, T[] third, T[] expected, Func<Vector512<T>, Vector512<T>, Vector512<T>, Vector512<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector512<T>.Count <= first.Length; at += Vector512<T>.Count)
		{
			Vector512<T> got = method(Vector512.Create(first, at), Vector512.Create(second, at), Vector512.Create(third, at));
			for (int i = 0; i < Vector512<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector512." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method whose result has elements of another type, as many as the operand has.</summary>
	private static void Convert512<TFrom, TTo>(string name, TFrom[] values, TTo[] expected, Func<Vector512<TFrom>, Vector512<TTo>> method)
	{
		for (int at = 0; at + Vector512<TFrom>.Count <= values.Length; at += Vector512<TFrom>.Count)
		{
			Vector512<TTo> got = method(Vector512.Create(values, at));
			for (int i = 0; i < Vector512<TFrom>.Count; i++)
			{
				if (Same(got[i], expected[at + i], Bitwise)) continue;
				Fail("Vector512." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method that makes one vector of the elements of two, each with half as many bits.</summary>
	private static void Narrow512<TWide, TNarrow>(string name, TWide[] lower, TWide[] upper, TNarrow[] expectedLower, TNarrow[] expectedUpper, Func<Vector512<TWide>, Vector512<TWide>, Vector512<TNarrow>> method)
	{
		int count = Vector512<TWide>.Count;
		for (int at = 0; at + count <= lower.Length; at += count)
		{
			Vector512<TNarrow> got = method(Vector512.Create(lower, at), Vector512.Create(upper, at));
			for (int i = 0; i < count; i++)
			{
				if (Same(got[i], expectedLower[at + i], Number) && Same(got[i + count], expectedUpper[at + i], Number)) continue;
				Fail("Vector512." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The two methods that make a vector of one half of the elements of another, each with twice as many bits.</summary>
	private static void Widen512<TNarrow, TWide>(string name, TNarrow[] values, TWide[] expected, Func<Vector512<TNarrow>, Vector512<TWide>> lower, Func<Vector512<TNarrow>, Vector512<TWide>> upper)
	{
		int count = Vector512<TWide>.Count;
		for (int at = 0; at + 2 * count <= values.Length; at += 2 * count)
		{
			Vector512<TNarrow> source = Vector512.Create(values, at);
			Vector512<TWide> gotLower = lower(source), gotUpper = upper(source);
			for (int i = 0; i < count; i++)
			{
				if (Same(gotLower[i], expected[at + i], Number) && Same(gotUpper[i], expected[at + count + i], Number)) continue;
				Fail("Vector512." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A vector whose elements follow from their index.</summary>
	private static void Sequence512<T>(string name, Vector512<T> got, Func<int, T> plain, int how = Bitwise)
	{
		for (int i = 0; i < Vector512<T>.Count; i++)
		{
			if (Same(got[i], plain(i), how)) continue;
			Fail("Vector512." + name + " at " + i.ToString());
			return;
		}
	}

	/// <summary>The methods that look for a value among the elements, and for elements with all bits set.</summary>
	private static void Search512<T>(string type, T[] values)
	{
		int count = Vector512<T>.Count;
		T ones = FromBits<T>(-1);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector512<T> vector = Vector512.Create(values, at);

			// every element of the vector is looked for, and one more number
			for (int k = 0; k <= count; k++)
			{
				T value = k < count ? values[at + k] : FromBits<T>(0x55);
				int found = 0, first = -1, last = -1;
				for (int i = 0; i < count; i++)
				{
					if (!AreEqual(values[at + i], value)) continue;
					found++;
					if (first < 0) first = i;
					last = i;
				}
				if (Vector512.Count(vector, value) != found) Fail("Vector512.Count<" + type + "> at " + (at + k).ToString());
				if (Vector512.IndexOf(vector, value) != first) Fail("Vector512.IndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector512.LastIndexOf(vector, value) != last) Fail("Vector512.LastIndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector512.All(vector, value) != (found == count)) Fail("Vector512.All<" + type + "> at " + (at + k).ToString());
				if (Vector512.Any(vector, value) != (found > 0)) Fail("Vector512.Any<" + type + "> at " + (at + k).ToString());
				if (Vector512.None(vector, value) != (found == 0)) Fail("Vector512.None<" + type + "> at " + (at + k).ToString());
			}
		}

		// all bits set in no element, in every third, in the last one, in all but the first, in all
		T[] some = new T[count];
		for (int pattern = 0; pattern < 5; pattern++)
		{
			int found = 0, first = -1, last = -1;
			for (int i = 0; i < count; i++)
			{
				bool set = pattern == 1 ? i % 3 == 1 : pattern == 2 ? i == count - 1 : pattern == 3 ? i > 0 : pattern == 4;
				some[i] = set ? ones : values[20 + i % 40];
				if (Bits(some[i]) != Bits(ones)) continue;
				found++;
				if (first < 0) first = i;
				last = i;
			}
			Vector512<T> vector = Vector512.Create(some, 0);
			if (Vector512.CountWhereAllBitsSet(vector) != found) Fail("Vector512.CountWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector512.IndexOfWhereAllBitsSet(vector) != first) Fail("Vector512.IndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector512.LastIndexOfWhereAllBitsSet(vector) != last) Fail("Vector512.LastIndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector512.AllWhereAllBitsSet(vector) != (found == count)) Fail("Vector512.AllWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector512.AnyWhereAllBitsSet(vector) != (found > 0)) Fail("Vector512.AnyWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector512.NoneWhereAllBitsSet(vector) != (found == 0)) Fail("Vector512.NoneWhereAllBitsSet<" + type + "> " + pattern.ToString());
		}
	}

	/// <summary>The methods that put the elements of one or two vectors into another order.</summary>
	private static void Order512<T>(string type, T[] left, T[] right)
	{
		int count = Vector512<T>.Count, half = count / 2;
		for (int at = 0; at + count <= left.Length; at += count)
		{
			Vector512<T> a = Vector512.Create(left, at), b = Vector512.Create(right, at);
			Vector512<T> reverse = Vector512.Reverse(a), zipLower = Vector512.ZipLower(a, b), zipUpper = Vector512.ZipUpper(a, b), unzipEven = Vector512.UnzipEven(a, b), unzipOdd = Vector512.UnzipOdd(a, b);
			var zip = Vector512.Zip(a, b);
			var unzip = Vector512.Unzip(a, b);
			bool right1 = true, right2 = true, right3 = true, right4 = true;
			for (int i = 0; i < count; i++)
			{
				if (Bits(reverse[i]) != Bits(left[at + count - 1 - i])) right1 = false;

				T lower = (i & 1) == 0 ? left[at + i / 2] : right[at + i / 2];
				T upper = (i & 1) == 0 ? left[at + half + i / 2] : right[at + half + i / 2];
				if (Bits(zipLower[i]) != Bits(lower) || Bits(zipUpper[i]) != Bits(upper)) right2 = false;
				if (Bits(zip.Lower[i]) != Bits(lower) || Bits(zip.Upper[i]) != Bits(upper)) right2 = false;

				// a vector of one element has an even element and no odd one
				T even = 2 * i < count ? left[at + 2 * i] : right[at + 2 * i - count];
				T odd = count == 1 ? FromBits<T>(0) : 2 * i + 1 < count ? left[at + 2 * i + 1] : right[at + 2 * i + 1 - count];
				if (Bits(unzipEven[i]) != Bits(even) || Bits(unzipOdd[i]) != Bits(odd)) right3 = false;
				if (Bits(unzip.Even[i]) != Bits(even) || Bits(unzip.Odd[i]) != Bits(odd)) right3 = false;
			}
			if (count > 1)
			{
				Vector512<T> lowerLower = Vector512.ConcatLowerLower(a, b), lowerUpper = Vector512.ConcatLowerUpper(a, b), upperLower = Vector512.ConcatUpperLower(a, b), upperUpper = Vector512.ConcatUpperUpper(a, b);
				for (int i = 0; i < count; i++)
				{
					if (Bits(lowerLower[i]) != Bits(i < half ? left[at + i] : right[at + i - half])) right4 = false;
					if (Bits(lowerUpper[i]) != Bits(i < half ? left[at + i] : right[at + i])) right4 = false;
					if (Bits(upperLower[i]) != Bits(i < half ? left[at + half + i] : right[at + i - half])) right4 = false;
					if (Bits(upperUpper[i]) != Bits(i < half ? left[at + half + i] : right[at + i])) right4 = false;
				}
			}
			if (!right1) Fail("Vector512.Reverse<" + type + "> at " + at.ToString());
			if (!right2) Fail("Vector512.Zip<" + type + "> at " + at.ToString());
			if (!right3) Fail("Vector512.Unzip<" + type + "> at " + at.ToString());
			if (!right4) Fail("Vector512.Concat<" + type + "> at " + at.ToString());
		}
	}

	/// <summary>Shuffle and ShuffleNative with indices inside the vector, where the two are the same.</summary>
	private static void Shuffle512<T, TIndex>(string type, T[] values, Func<Vector512<T>, Vector512<TIndex>, Vector512<T>> shuffle, Func<Vector512<T>, Vector512<TIndex>, Vector512<T>> native)
	{
		int count = Vector512<T>.Count;
		TIndex[] order = new TIndex[count];
		for (int i = 0; i < count; i++) order[i] = FromBits<TIndex>((i * 3 + 1) % count);
		Vector512<TIndex> indices = Vector512.Create(order, 0);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector512<T> vector = Vector512.Create(values, at), got = shuffle(vector, indices), gotNative = native(vector, indices);
			for (int i = 0; i < count; i++)
			{
				T expected = values[at + (i * 3 + 1) % count];
				if (Bits(got[i]) == Bits(expected) && Bits(gotNative[i]) == Bits(expected)) continue;
				Fail("Vector512.ShuffleNative<" + type + "> at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>The loads and stores that tell the processor to keep the memory out of its cache: here they are the aligned ones.</summary>
	private static unsafe void NonTemporal512<T>(string type, T[] values)
	{
		int count = Vector512<T>.Count;
		byte* memory = (byte*)NativeMemory.AlignedAlloc(256, 64);
		for (int i = 0; i < 256; i++) memory[i] = 0;
		Vector512<T> vector = Vector512.Create(values, 24 % (65 - count));
		vector.StoreAlignedNonTemporal((T*)memory);
		Vector512<T> got = Vector512.LoadAlignedNonTemporal((T*)memory);
		for (int i = 0; i < count; i++)
		{
			if (Bits(got[i]) == Bits(vector[i]) && Bits(((T*)memory)[i]) == Bits(vector[i])) continue;
			Fail("Vector512.LoadAlignedNonTemporal<" + type + ">");
			break;
		}
		for (int i = count * sizeof(T); i < 256; i++)
		{
			if (memory[i] == 0) continue;
			Fail("Vector512.StoreAlignedNonTemporal<" + type + "> wrote behind the vector");
			break;
		}
		NativeMemory.AlignedFree(memory);
	}

	// ---- Vector<T> ----

	private static void Check1N<T>(string name, T[] values, T[] expected, Func<Vector<T>, Vector<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector<T>.Count <= values.Length; at += Vector<T>.Count)
		{
			Vector<T> got = method(new Vector<T>(values, at));
			for (int i = 0; i < Vector<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check2N<T>(string name, T[] left, T[] right, T[] expected, Func<Vector<T>, Vector<T>, Vector<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector<T>.Count <= left.Length; at += Vector<T>.Count)
		{
			Vector<T> got = method(new Vector<T>(left, at), new Vector<T>(right, at));
			for (int i = 0; i < Vector<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	private static void Check3N<T>(string name, T[] first, T[] second, T[] third, T[] expected, Func<Vector<T>, Vector<T>, Vector<T>, Vector<T>> method, int how = Bitwise)
	{
		for (int at = 0; at + Vector<T>.Count <= first.Length; at += Vector<T>.Count)
		{
			Vector<T> got = method(new Vector<T>(first, at), new Vector<T>(second, at), new Vector<T>(third, at));
			for (int i = 0; i < Vector<T>.Count; i++)
			{
				if (Same(got[i], expected[at + i], how)) continue;
				Fail("Vector." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A method whose result has elements of another type, as many as the operand has.</summary>
	private static void ConvertN<TFrom, TTo>(string name, TFrom[] values, TTo[] expected, Func<Vector<TFrom>, Vector<TTo>> method)
	{
		for (int at = 0; at + Vector<TFrom>.Count <= values.Length; at += Vector<TFrom>.Count)
		{
			Vector<TTo> got = method(new Vector<TFrom>(values, at));
			for (int i = 0; i < Vector<TFrom>.Count; i++)
			{
				if (Same(got[i], expected[at + i], Bitwise)) continue;
				Fail("Vector." + name + " at " + (at + i).ToString());
				return;
			}
		}
	}

	/// <summary>A vector whose elements follow from their index.</summary>
	private static void SequenceN<T>(string name, Vector<T> got, Func<int, T> plain, int how = Bitwise)
	{
		for (int i = 0; i < Vector<T>.Count; i++)
		{
			if (Same(got[i], plain(i), how)) continue;
			Fail("Vector." + name + " at " + i.ToString());
			return;
		}
	}

	/// <summary>The methods that look for a value among the elements, and for elements with all bits set.</summary>
	private static void SearchN<T>(string type, T[] values)
	{
		int count = Vector<T>.Count;
		T ones = FromBits<T>(-1);
		for (int at = 0; at + count <= values.Length; at += count)
		{
			Vector<T> vector = new Vector<T>(values, at);

			// every element of the vector is looked for, and one more number
			for (int k = 0; k <= count; k++)
			{
				T value = k < count ? values[at + k] : FromBits<T>(0x55);
				int found = 0, first = -1, last = -1;
				for (int i = 0; i < count; i++)
				{
					if (!AreEqual(values[at + i], value)) continue;
					found++;
					if (first < 0) first = i;
					last = i;
				}
				if (Vector.Count(vector, value) != found) Fail("Vector.Count<" + type + "> at " + (at + k).ToString());
				if (Vector.IndexOf(vector, value) != first) Fail("Vector.IndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector.LastIndexOf(vector, value) != last) Fail("Vector.LastIndexOf<" + type + "> at " + (at + k).ToString());
				if (Vector.All(vector, value) != (found == count)) Fail("Vector.All<" + type + "> at " + (at + k).ToString());
				if (Vector.Any(vector, value) != (found > 0)) Fail("Vector.Any<" + type + "> at " + (at + k).ToString());
				if (Vector.None(vector, value) != (found == 0)) Fail("Vector.None<" + type + "> at " + (at + k).ToString());
			}
		}

		// all bits set in no element, in every third, in the last one, in all but the first, in all
		T[] some = new T[count];
		for (int pattern = 0; pattern < 5; pattern++)
		{
			int found = 0, first = -1, last = -1;
			for (int i = 0; i < count; i++)
			{
				bool set = pattern == 1 ? i % 3 == 1 : pattern == 2 ? i == count - 1 : pattern == 3 ? i > 0 : pattern == 4;
				some[i] = set ? ones : values[20 + i % 40];
				if (Bits(some[i]) != Bits(ones)) continue;
				found++;
				if (first < 0) first = i;
				last = i;
			}
			Vector<T> vector = new Vector<T>(some, 0);
			if (Vector.CountWhereAllBitsSet(vector) != found) Fail("Vector.CountWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector.IndexOfWhereAllBitsSet(vector) != first) Fail("Vector.IndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector.LastIndexOfWhereAllBitsSet(vector) != last) Fail("Vector.LastIndexOfWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector.AllWhereAllBitsSet(vector) != (found == count)) Fail("Vector.AllWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector.AnyWhereAllBitsSet(vector) != (found > 0)) Fail("Vector.AnyWhereAllBitsSet<" + type + "> " + pattern.ToString());
			if (Vector.NoneWhereAllBitsSet(vector) != (found == 0)) Fail("Vector.NoneWhereAllBitsSet<" + type + "> " + pattern.ToString());
		}
	}

	/// <summary>The methods that put the elements of one or two vectors into another order.</summary>
	private static void OrderN<T>(string type, T[] left, T[] right)
	{
		int count = Vector<T>.Count, half = count / 2;
		for (int at = 0; at + count <= left.Length; at += count)
		{
			Vector<T> a = new Vector<T>(left, at), b = new Vector<T>(right, at);
			Vector<T> reverse = Vector.Reverse(a), zipLower = Vector.ZipLower(a, b), zipUpper = Vector.ZipUpper(a, b), unzipEven = Vector.UnzipEven(a, b), unzipOdd = Vector.UnzipOdd(a, b);
			bool right1 = true, right2 = true, right3 = true, right4 = true;
			for (int i = 0; i < count; i++)
			{
				if (Bits(reverse[i]) != Bits(left[at + count - 1 - i])) right1 = false;

				T lower = (i & 1) == 0 ? left[at + i / 2] : right[at + i / 2];
				T upper = (i & 1) == 0 ? left[at + half + i / 2] : right[at + half + i / 2];
				if (Bits(zipLower[i]) != Bits(lower) || Bits(zipUpper[i]) != Bits(upper)) right2 = false;

				// a vector of one element has an even element and no odd one
				T even = 2 * i < count ? left[at + 2 * i] : right[at + 2 * i - count];
				T odd = count == 1 ? FromBits<T>(0) : 2 * i + 1 < count ? left[at + 2 * i + 1] : right[at + 2 * i + 1 - count];
				if (Bits(unzipEven[i]) != Bits(even) || Bits(unzipOdd[i]) != Bits(odd)) right3 = false;
			}
			if (count > 1)
			{
				Vector<T> lowerLower = Vector.ConcatLowerLower(a, b), lowerUpper = Vector.ConcatLowerUpper(a, b), upperLower = Vector.ConcatUpperLower(a, b), upperUpper = Vector.ConcatUpperUpper(a, b);
				for (int i = 0; i < count; i++)
				{
					if (Bits(lowerLower[i]) != Bits(i < half ? left[at + i] : right[at + i - half])) right4 = false;
					if (Bits(lowerUpper[i]) != Bits(i < half ? left[at + i] : right[at + i])) right4 = false;
					if (Bits(upperLower[i]) != Bits(i < half ? left[at + half + i] : right[at + i - half])) right4 = false;
					if (Bits(upperUpper[i]) != Bits(i < half ? left[at + half + i] : right[at + i])) right4 = false;
				}
			}
			if (!right1) Fail("Vector.Reverse<" + type + "> at " + at.ToString());
			if (!right2) Fail("Vector.Zip<" + type + "> at " + at.ToString());
			if (!right3) Fail("Vector.Unzip<" + type + "> at " + at.ToString());
			if (!right4) Fail("Vector.Concat<" + type + "> at " + at.ToString());
		}
	}
}
