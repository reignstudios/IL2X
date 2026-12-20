using System.Text;
using IL2X.Runtime;

namespace System.Runtime.CompilerServices
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
	public sealed class InterpolatedStringHandlerAttribute : Attribute
	{
	}

	/// <summary>Names the arguments of a method that are passed on to the constructor of an interpolated string handler.</summary>
	[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
	public sealed class InterpolatedStringHandlerArgumentAttribute : Attribute
	{
		public InterpolatedStringHandlerArgumentAttribute(string argument)
		{
			Arguments = new string[] { argument };
		}

		public InterpolatedStringHandlerArgumentAttribute(params string[] arguments)
		{
			Arguments = arguments;
		}

		public string[] Arguments { get; }
	}

	/// <summary>
	/// Builds the string of an interpolated string expression ($"..."); the C# compiler generates the calls.
	///
	/// Deviations from .NET:
	/// - A value is formatted by IFormattable.ToString(format, provider) when its type implements the interface,
	///   like in .NET, and by ToString() otherwise; ISpanFormattable is not used. The numeric types are
	///   formatted without boxing, other value types are boxed for the test for the interface.
	/// - Format providers are passed on but ignored by the types of this library, and a provider is never asked
	///   for an ICustomFormatter, see IFormatProvider.
	/// - The buffer is a plain array instead of one rented from a pool, and an initial buffer is not used.
	/// </summary>
	[InterpolatedStringHandler]
	public unsafe ref struct DefaultInterpolatedStringHandler
	{
		// what a formatted value is expected to need, like in .NET
		private const int GuessedLengthPerHole = 11;
		private const int MinimumCapacity = 32;

		private char[] _chars;
		private int _length;
		private readonly IFormatProvider? _provider;

		public DefaultInterpolatedStringHandler(int literalLength, int formattedCount)
		{
			int capacity = literalLength + formattedCount * GuessedLengthPerHole;
			_chars = new char[capacity < MinimumCapacity ? MinimumCapacity : capacity];
			_length = 0;
			_provider = null;
		}

		public DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider? provider)
		{
			int capacity = literalLength + formattedCount * GuessedLengthPerHole;
			_chars = new char[capacity < MinimumCapacity ? MinimumCapacity : capacity];
			_length = 0;
			_provider = provider;
		}

		public DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider? provider, Span<char> initialBuffer)
		{
			int capacity = literalLength + formattedCount * GuessedLengthPerHole;
			_chars = new char[capacity < MinimumCapacity ? MinimumCapacity : capacity];
			_length = 0;
			_provider = provider;
		}

		public override string ToString() => new string(_chars, 0, _length);

		/// <summary>The built string. The handler is empty afterwards.</summary>
		public string ToStringAndClear()
		{
			string result = new string(_chars, 0, _length);
			_length = 0;
			return result;
		}

		public void AppendLiteral(string value)
		{
			if (value == null) return;
			AppendCharacters(value.AsSpan());
		}

		public void AppendFormatted(string? value)
		{
			if (value != null) AppendLiteral(value);
		}

		public void AppendFormatted<T>(T value)
		{
			string? text = ValueFormatter.Format(value, null, _provider);
			if (text != null) AppendLiteral(text);
		}

		public void AppendFormatted<T>(T value, string? format)
		{
			string? text = ValueFormatter.Format(value, format, _provider);
			if (text != null) AppendLiteral(text);
		}

		/// <summary>Pads the value with spaces to a minimum width: on the left for a positive alignment, on the right for a negative one.</summary>
		public void AppendFormatted<T>(T value, int alignment)
		{
			AppendAligned(ValueFormatter.Format(value, null, _provider).AsSpan(), alignment);
		}

		public void AppendFormatted<T>(T value, int alignment, string? format)
		{
			AppendAligned(ValueFormatter.Format(value, format, _provider).AsSpan(), alignment);
		}

		/// <summary>Strings have no formats, so the format is ignored like in .NET.</summary>
		public void AppendFormatted(string? value, int alignment = 0, string? format = null)
		{
			AppendAligned(value.AsSpan(), alignment);
		}

		public void AppendFormatted(object? value, int alignment = 0, string? format = null)
		{
			AppendAligned(ValueFormatter.Format(value, format, _provider).AsSpan(), alignment);
		}

		public void AppendFormatted(scoped ReadOnlySpan<char> value)
		{
			AppendCharacters(value);
		}

		/// <summary>Characters have no formats, so the format is ignored like in .NET.</summary>
		public void AppendFormatted(scoped ReadOnlySpan<char> value, int alignment = 0, string? format = null)
		{
			AppendAligned(value, alignment);
		}

		// Not an overload of AppendFormatted on purpose: among those, C# prefers the generic one for a string
		// with an alignment, which is the method that needs this one.
		private void AppendAligned(scoped ReadOnlySpan<char> value, int alignment)
		{
			int padding = (alignment < 0 ? -alignment : alignment) - value.Length;

			if (alignment > 0 && padding > 0) AppendSpaces(padding);
			AppendCharacters(value);
			if (alignment < 0 && padding > 0) AppendSpaces(padding);
		}

		private void AppendCharacters(scoped ReadOnlySpan<char> value)
		{
			int length = value.Length;
			if (length == 0) return;

			if (length > _chars.Length - _length) Grow(length);
			fixed (char* source = value)
			fixed (char* destination = &_chars[_length])
			{
				RuntimeNative.MemoryCopy(destination, source, (nuint)length * sizeof(char));
			}
			_length += length;
		}

		private void AppendSpaces(int count)
		{
			if (count > _chars.Length - _length) Grow(count);
			for (int i = 0; i != count; ++i) _chars[_length + i] = ' ';
			_length += count;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private void Grow(int additional)
		{
			int needed = _length + additional;
			int capacity = _chars.Length * 2;
			char[] chars = new char[capacity < needed ? needed : capacity];
			Array.Copy(_chars, 0, chars, 0, _length);
			_chars = chars;
		}
	}
}
