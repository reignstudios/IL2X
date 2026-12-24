using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Reading the texts the compiler writes into the jar about the types and members of a program (the
	/// classes <c>IL2X/Types</c> and <c>IL2X/Reflection</c>): lists with a separator, and numbers.
	/// </summary>
	internal static class TableText
	{
		internal static readonly string[] NoTexts = new string[0];
		internal static readonly int[] NoNumbers = new int[0];

		/// <summary>The parts of a list; none for an empty text.</summary>
		internal static string[] Split(string text, char separator)
		{
			if (text.Length == 0) return NoTexts;
			int count = 1;
			for (int i = 0; i != text.Length; ++i)
			{
				if (text[i] == separator) ++count;
			}

			string[] parts = new string[count];
			int start = 0;
			for (int i = 0; i != count; ++i)
			{
				int end = text.IndexOf(separator, start);
				if (end < 0) end = text.Length;
				parts[i] = text.Substring(start, end - start);
				start = end + 1;
			}
			return parts;
		}

		/// <summary>A number written with decimal digits; 0 for an empty text.</summary>
		internal static long Long(string text)
		{
			if (text.Length == 0) return 0;
			bool negative = text[0] == '-';
			long value = 0;
			for (int i = negative ? 1 : 0; i != text.Length; ++i) value = value * 10 - (text[i] - '0');
			return negative ? value : -value;
		}

		internal static int Int(string text) => (int)Long(text);

		/// <summary>The numbers of a list with commas.</summary>
		internal static int[] Ints(string list)
		{
			if (list.Length == 0) return NoNumbers;
			string[] parts = Split(list, ',');
			int[] numbers = new int[parts.Length];
			for (int i = 0; i != parts.Length; ++i) numbers[i] = Int(parts[i]);
			return numbers;
		}
	}
}
