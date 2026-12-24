namespace System.Globalization
{
	/// <summary>
	/// A culture. Deviation from .NET: there is one culture, the invariant one, as on every target of IL2X:
	/// texts are compared by their UTF-16 units and numbers are written the same way everywhere.
	/// </summary>
	public class CultureInfo : IFormatProvider
	{
		private static readonly CultureInfo s_invariant = new CultureInfo();

		private CultureInfo() { }

		public static CultureInfo InvariantCulture => s_invariant;
		public static CultureInfo CurrentCulture => s_invariant;
		public static CultureInfo CurrentUICulture => s_invariant;

		public string Name => "";

		public object? GetFormat(Type? formatType) => null;

		public override string ToString() => "";
	}
}
