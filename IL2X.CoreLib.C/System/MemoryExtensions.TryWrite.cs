using System.Runtime.CompilerServices;
using System.Text;

namespace System
{
	public static partial class MemoryExtensions
	{
		/// <summary>
		/// Writes an interpolated string ($"...") into the characters. False when they are too few; what was
		/// written until then stays in them, and charsWritten is 0.
		/// </summary>
		public static bool TryWrite(this Span<char> destination, [InterpolatedStringHandlerArgument("destination")] ref TryWriteInterpolatedStringHandler handler, out int charsWritten)
		{
			if (handler.Succeeded)
			{
				charsWritten = handler.Position;
				return true;
			}

			charsWritten = 0;
			return false;
		}

		/// <summary>Writes an interpolated string ($"...") into the characters; the values are formatted with the provider.</summary>
		public static bool TryWrite(this Span<char> destination, IFormatProvider? provider, [InterpolatedStringHandlerArgument("destination", "provider")] ref TryWriteInterpolatedStringHandler handler, out int charsWritten) =>
			TryWrite(destination, ref handler, out charsWritten);

		/// <summary>
		/// Writes the parts of an interpolated string into a span of characters; the C# compiler generates
		/// the calls for <see cref="TryWrite(Span{char}, ref TryWriteInterpolatedStringHandler, out int)"/>.
		/// Every Append method returns false when the part did not fit, and the compiler then leaves the rest out.
		///
		/// Deviations from .NET: a value is formatted to a string first and then copied, where .NET lets an
		/// ISpanFormattable write into the span; see <see cref="DefaultInterpolatedStringHandler"/> for how
		/// values are formatted. A value that does not fit leaves the span as it was, where .NET may have
		/// written the start of it.
		/// </summary>
		[InterpolatedStringHandler]
		public ref struct TryWriteInterpolatedStringHandler
		{
			private readonly Span<char> _destination;
			private readonly IFormatProvider? _provider;
			private int _position;
			private bool _success;

			public TryWriteInterpolatedStringHandler(int literalLength, int formattedCount, Span<char> destination, out bool shouldAppend)
			{
				_destination = destination;
				_provider = null;
				_position = 0;

				// the literal parts alone must fit, or nothing is written
				_success = shouldAppend = destination.Length >= literalLength;
			}

			public TryWriteInterpolatedStringHandler(int literalLength, int formattedCount, Span<char> destination, IFormatProvider? provider, out bool shouldAppend)
			{
				_destination = destination;
				_provider = provider;
				_position = 0;
				_success = shouldAppend = destination.Length >= literalLength;
			}

			internal bool Succeeded => _success;

			internal int Position => _position;

			public bool AppendLiteral(string value) => Append(value.AsSpan());

			public bool AppendFormatted<T>(T value) => Append(ValueFormatter.Format(value, null, _provider).AsSpan());

			public bool AppendFormatted<T>(T value, string? format) => Append(ValueFormatter.Format(value, format, _provider).AsSpan());

			/// <summary>Pads the value with spaces to a minimum width: on the left for a positive alignment, on the right for a negative one.</summary>
			public bool AppendFormatted<T>(T value, int alignment) => AppendAligned(ValueFormatter.Format(value, null, _provider).AsSpan(), alignment);

			public bool AppendFormatted<T>(T value, int alignment, string? format) => AppendAligned(ValueFormatter.Format(value, format, _provider).AsSpan(), alignment);

			public bool AppendFormatted(scoped ReadOnlySpan<char> value) => Append(value);

			/// <summary>Characters have no formats, so the format is ignored like in .NET.</summary>
			public bool AppendFormatted(scoped ReadOnlySpan<char> value, int alignment = 0, string? format = null) => AppendAligned(value, alignment);

			public bool AppendFormatted(string? value) => Append(value.AsSpan());

			/// <summary>Strings have no formats, so the format is ignored like in .NET.</summary>
			public bool AppendFormatted(string? value, int alignment = 0, string? format = null) => AppendAligned(value.AsSpan(), alignment);

			public bool AppendFormatted(object? value, int alignment = 0, string? format = null) => AppendAligned(ValueFormatter.Format(value, format, _provider).AsSpan(), alignment);

			private bool Append(scoped ReadOnlySpan<char> value)
			{
				if (value.Length > _destination.Length - _position)
				{
					_success = false;
					return false;
				}

				value.CopyTo(_destination.Slice(_position));
				_position += value.Length;
				return true;
			}

			private bool AppendAligned(scoped ReadOnlySpan<char> value, int alignment)
			{
				int padding = (alignment < 0 ? -alignment : alignment) - value.Length;
				if (padding <= 0) return Append(value);

				if (value.Length + padding > _destination.Length - _position)
				{
					_success = false;
					return false;
				}

				if (alignment > 0)
				{
					_destination.Slice(_position, padding).Fill(' ');
					_position += padding;
				}

				value.CopyTo(_destination.Slice(_position));
				_position += value.Length;

				if (alignment < 0)
				{
					_destination.Slice(_position, padding).Fill(' ');
					_position += padding;
				}
				return true;
			}
		}
	}
}
