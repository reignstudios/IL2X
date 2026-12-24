using System.Text;

namespace System.Runtime.CompilerServices
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
	public sealed class InterpolatedStringHandlerAttribute : Attribute
	{
	}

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
	/// What the C# compiler builds an interpolated string with (<c>$"..."</c>): the parts are appended to a
	/// <c>java.lang.StringBuilder</c>.
	/// </summary>
	[InterpolatedStringHandler]
	public ref struct DefaultInterpolatedStringHandler
	{
		private readonly StringBuilder _text;
		private readonly IFormatProvider? _provider;

		public DefaultInterpolatedStringHandler(int literalLength, int formattedCount)
		{
			_text = new StringBuilder();
			_provider = null;
		}

		public DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider? provider)
		{
			_text = new StringBuilder();
			_provider = provider;
		}

		public DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider? provider, Span<char> initialBuffer)
		{
			_text = new StringBuilder();
			_provider = provider;
		}

		public override string ToString() => _text.ToString();

		public string ToStringAndClear()
		{
			string result = _text.ToString();
			_text.Clear();
			return result;
		}

		public void AppendLiteral(string value) => _text.Append(value);

		public void AppendFormatted(string? value) => _text.Append(value);

		public void AppendFormatted<T>(T value) => _text.Append(Format(value, null));

		public void AppendFormatted<T>(T value, string? format) => _text.Append(Format(value, format));

		public void AppendFormatted<T>(T value, int alignment) => AppendAligned(Format(value, null), alignment);

		public void AppendFormatted<T>(T value, int alignment, string? format) => AppendAligned(Format(value, format), alignment);

		public void AppendFormatted(string? value, int alignment = 0, string? format = null) => AppendAligned(value, alignment);

		public void AppendFormatted(object? value, int alignment = 0, string? format = null) => AppendAligned(Format(value, format), alignment);

		public void AppendFormatted(scoped ReadOnlySpan<char> value) => _text.Append(value);

		public void AppendFormatted(scoped ReadOnlySpan<char> value, int alignment = 0, string? format = null)
		{
			int padding = (alignment < 0 ? -alignment : alignment) - value.Length;
			if (alignment > 0 && padding > 0) _text.Append(' ', padding);
			_text.Append(value);
			if (alignment < 0 && padding > 0) _text.Append(' ', padding);
		}

		private string? Format<T>(T value, string? format)
		{
			if (value is IFormattable formattable) return formattable.ToString(format, _provider);
			return value?.ToString();
		}

		// Not an overload of AppendFormatted on purpose: among those, C# prefers the generic one for a string
		// with an alignment, which is the method that needs this one.
		private void AppendAligned(string? value, int alignment)
		{
			int padding = (alignment < 0 ? -alignment : alignment) - (value == null ? 0 : value.Length);
			if (alignment > 0 && padding > 0) _text.Append(' ', padding);
			_text.Append(value);
			if (alignment < 0 && padding > 0) _text.Append(' ', padding);
		}
	}
}
