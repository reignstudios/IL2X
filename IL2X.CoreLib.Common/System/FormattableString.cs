using System.Globalization;

namespace System
{
	/// <summary>
	/// An interpolated string that has not been formatted yet: its format and its arguments, for code that
	/// wants to choose the culture (what C# makes of $"..." where a FormattableString is asked for).
	/// </summary>
	public abstract class FormattableString : IFormattable
	{
		/// <summary>The composite format: the text with {0}, {1}, ... where the arguments go.</summary>
		public abstract string Format { get; }

		public abstract int ArgumentCount { get; }

		/// <summary>The arguments; the array is the one the string was made with.</summary>
		public abstract object?[] GetArguments();

		public abstract object? GetArgument(int index);

		public abstract string ToString(IFormatProvider? formatProvider);

		string IFormattable.ToString(string? ignored, IFormatProvider? formatProvider) => ToString(formatProvider);

		/// <summary>The string formatted with the invariant culture.</summary>
		public static string Invariant(FormattableString formattable)
		{
			if (formattable == null) throw new ArgumentNullException("formattable");
			return formattable.ToString(CultureInfo.InvariantCulture);
		}

		/// <summary>The string formatted with the current culture.</summary>
		public static string CurrentCulture(FormattableString formattable)
		{
			if (formattable == null) throw new ArgumentNullException("formattable");
			return formattable.ToString(CultureInfo.CurrentCulture);
		}

		public override string ToString() => ToString(CultureInfo.CurrentCulture);
	}
}

namespace System.Runtime.CompilerServices
{
	/// <summary>Makes the FormattableString of an interpolated string; called by code the C# compiler generates.</summary>
	public static class FormattableStringFactory
	{
		public static FormattableString Create(string format, params object?[] arguments)
		{
			if (format == null) throw new ArgumentNullException("format");
			if (arguments == null) throw new ArgumentNullException("arguments");
			return new ConcreteFormattableString(format, arguments);
		}

		private sealed class ConcreteFormattableString : FormattableString
		{
			private readonly string _format;
			private readonly object?[] _arguments;

			internal ConcreteFormattableString(string format, object?[] arguments)
			{
				_format = format;
				_arguments = arguments;
			}

			public override string Format => _format;
			public override int ArgumentCount => _arguments.Length;
			public override object?[] GetArguments() => _arguments;
			public override object? GetArgument(int index) => _arguments[index];
			public override string ToString(IFormatProvider? formatProvider) => string.Format(formatProvider, _format, _arguments);
		}
	}
}
