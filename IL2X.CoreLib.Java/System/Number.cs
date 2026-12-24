using IL2X;
using System.Text;

namespace System
{
	/// <summary>Numbers as text where the JVM writes them in another form than .NET.</summary>
	internal static class Number
	{
		[NativeExtern(NativeTarget.Java, "java/lang/Double.toString(D)Ljava/lang/String;")]
		private static extern string JavaText(double value);

		[NativeExtern(NativeTarget.Java, "java/lang/Float.toString(F)Ljava/lang/String;")]
		private static extern string JavaText(float value);

		[NativeExtern(NativeTarget.Java, "java/lang/Double.parseDouble(Ljava/lang/String;)D")]
		private static extern double JavaDouble(string text);

		[NativeExtern(NativeTarget.Java, "java/lang/Float.parseFloat(Ljava/lang/String;)F")]
		private static extern float JavaSingle(string text);

		/// <summary>What double.ToString() gives: the shortest digits that read back as the same number.</summary>
		internal static string Format(double value)
		{
			if (value != value) return "NaN";
			if (value == double.PositiveInfinity) return "Infinity";
			if (value == double.NegativeInfinity) return "-Infinity";
			return Layout(Shortest(JavaText(value), value, false), 17);
		}

		internal static string Format(float value)
		{
			if (value != value) return "NaN";
			if (value == float.PositiveInfinity) return "Infinity";
			if (value == float.NegativeInfinity) return "-Infinity";
			return Layout(Shortest(JavaText(value), value, true), 9);
		}

		/// <summary>
		/// The JVM writes at least two digits ("4.9E-324" for the smallest double), also where one digit
		/// reads back as the same number ("5E-324", which is what .NET writes): the text with one digit
		/// when it does.
		/// </summary>
		private static string Shortest(string text, double value, bool single)
		{
			int start = text[0] == '-' ? 1 : 0;
			int mark = text.IndexOf('E');
			if (mark != start + 3 || text[start + 1] != '.' || text[start + 2] == '0') return text;

			// "d.dE<n>": the nearer one of the digit below and the digit above first
			int digit = text[start] - '0';
			int nearer = text[start + 2] >= '5' ? 1 : 0;
			string sign = text.Substring(0, start), power = text.Substring(mark);
			for (int attempt = 0; attempt != 2; ++attempt)
			{
				int rounded = digit + (attempt == 0 ? nearer : 1 - nearer);
				string shorter = rounded == 10
					? sign + "1.0E" + NextPower(text.Substring(mark + 1))
					: sign + (char)('0' + rounded) + ".0" + power;
				bool same = single ? JavaSingle(shorter) == (float)value : JavaDouble(shorter) == value;
				if (same) return shorter;
			}
			return text;
		}

		private static string NextPower(string power)
		{
			bool down = power[0] == '-';
			int number = 0;
			for (int at = down ? 1 : 0; at < power.Length; ++at) number = number * 10 + (power[at] - '0');
			if (down) number = -number;
			return (number + 1).ToString();
		}

		/// <summary>
		/// The digits the JVM found, laid out as .NET does it: no ".0" behind a whole number, and with an
		/// exponent ("1E+15", "1.5E-05") when the number has more places in front of the point than digits
		/// (at least <paramref name="precision"/>) or more than four zeros behind it. The text of the JVM is
		/// "1.0", "123.45", "1.0E10" or "1.5E-5", with a sign in front.
		/// </summary>
		private static string Layout(string text, int precision)
		{
			bool negative = text[0] == '-';
			int start = negative ? 1 : 0;
			int point = text.IndexOf('.');
			int mark = text.IndexOf('E');
			int end = mark < 0 ? text.Length : mark;

			int exponent = 0;
			if (mark >= 0)
			{
				int at = mark + 1;
				bool down = text[at] == '-';
				if (down) ++at;
				for (; at < text.Length; ++at) exponent = exponent * 10 + (text[at] - '0');
				if (down) exponent = -exponent;
			}

			// the number is 0.<digits> times ten to the power of scale
			string digits = text.Substring(start, point - start) + text.Substring(point + 1, end - point - 1);
			int scale = point - start + exponent;

			int first = 0;
			while (first < digits.Length && digits[first] == '0') ++first;
			if (first == digits.Length) return negative ? "-0" : "0";
			int last = digits.Length;
			while (digits[last - 1] == '0') --last;
			digits = digits.Substring(first, last - first);
			scale -= first;

			var result = new StringBuilder();
			if (negative) result.Append('-');

			int most = digits.Length > precision ? digits.Length : precision;
			if (scale > most || scale < -3)
			{
				result.Append(digits[0]);
				if (digits.Length > 1) result.Append('.').Append(digits, 1, digits.Length - 1);
				int power = scale - 1;
				result.Append('E').Append(power < 0 ? '-' : '+');
				if (power < 0) power = -power;
				if (power < 10) result.Append('0');
				result.Append(power);
			}
			else if (scale <= 0)
			{
				result.Append("0.").Append('0', -scale).Append(digits);
			}
			else if (scale >= digits.Length)
			{
				result.Append(digits).Append('0', scale - digits.Length);
			}
			else
			{
				result.Append(digits, 0, scale).Append('.').Append(digits, scale, digits.Length - scale);
			}
			return result.ToString();
		}
	}
}
