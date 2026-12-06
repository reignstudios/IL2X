namespace System.Globalization
{
	/// <summary>
	/// How numbers are written.
	///
	/// Deviation from .NET: only the invariant culture exists. Every instance describes it and cannot be
	/// changed (the properties have no setters), and number formatting and parsing always use these values
	/// whatever provider is passed to them.
	/// </summary>
	public sealed class NumberFormatInfo : IFormatProvider
	{
		private static NumberFormatInfo? s_invariantInfo;

		public NumberFormatInfo()
		{
		}

		// Created on first use. Two threads may both create one; the instances have no state, so either will do.
		public static NumberFormatInfo InvariantInfo => s_invariantInfo ??= new NumberFormatInfo();

		/// <summary>The invariant format: there is no current culture other than the invariant one.</summary>
		public static NumberFormatInfo CurrentInfo => InvariantInfo;

		/// <summary>
		/// The number format of a provider.
		/// Deviation from .NET: the provider is not asked (see <see cref="IFormatProvider"/>); the result is always the invariant format.
		/// </summary>
		public static NumberFormatInfo GetInstance(IFormatProvider? formatProvider)
		{
			return formatProvider is NumberFormatInfo info ? info : InvariantInfo;
		}

		public bool IsReadOnly => true;

		public int CurrencyDecimalDigits => 2;
		public string CurrencyDecimalSeparator => ".";
		public string CurrencyGroupSeparator => ",";
		public int[] CurrencyGroupSizes => new int[] { 3 };
		public int CurrencyNegativePattern => 0;
		public int CurrencyPositivePattern => 0;
		public string CurrencySymbol => "\u00A4";

		public string NaNSymbol => "NaN";
		public string NegativeInfinitySymbol => "-Infinity";
		public string PositiveInfinitySymbol => "Infinity";
		public string NegativeSign => "-";
		public string PositiveSign => "+";

		public int NumberDecimalDigits => 2;
		public string NumberDecimalSeparator => ".";
		public string NumberGroupSeparator => ",";
		public int[] NumberGroupSizes => new int[] { 3 };
		public int NumberNegativePattern => 1;

		public int PercentDecimalDigits => 2;
		public string PercentDecimalSeparator => ".";
		public string PercentGroupSeparator => ",";
		public int[] PercentGroupSizes => new int[] { 3 };
		public int PercentNegativePattern => 0;
		public int PercentPositivePattern => 0;
		public string PercentSymbol => "%";
		public string PerMilleSymbol => "\u2030";

		public string[] NativeDigits => new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };

		/// <summary>Deviation from .NET: always null, because type objects do not exist at run time.</summary>
		public object? GetFormat(Type? formatType) => null;

		public object Clone() => new NumberFormatInfo();

		public static NumberFormatInfo ReadOnly(NumberFormatInfo nfi)
		{
			if (nfi == null) throw new ArgumentNullException("nfi");
			return nfi;
		}
	}
}
