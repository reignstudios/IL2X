namespace System
{
	/// <summary>
	/// Source of formatting information.
	///
	/// Deviation from .NET: IL2X has no <see cref="Type"/> objects at run time, so the core library never calls
	/// <see cref="GetFormat"/>. The only providers that are understood are the ones of the core library itself
	/// (<see cref="System.Globalization.CultureInfo"/> and <see cref="System.Globalization.NumberFormatInfo"/>),
	/// which all describe the invariant culture; any other provider is accepted and ignored.
	/// </summary>
	public interface IFormatProvider
	{
		object? GetFormat(Type? formatType);
	}

	/// <summary>A value that can be converted to text with a format string.</summary>
	public interface IFormattable
	{
		string ToString(string? format, IFormatProvider? formatProvider);
	}

	/// <summary>A value that can write its text into a span of characters.</summary>
	public interface ISpanFormattable : IFormattable
	{
		bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
	}

	/// <summary>
	/// Formats values on behalf of a format provider.
	/// Deviation from .NET: declared for source compatibility; composite formatting never asks a provider for one
	/// (see <see cref="IFormatProvider"/>).
	/// </summary>
	public interface ICustomFormatter
	{
		string Format(string? format, object? arg, IFormatProvider? formatProvider);
	}
}
