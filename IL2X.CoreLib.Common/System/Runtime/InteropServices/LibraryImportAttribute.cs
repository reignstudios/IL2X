namespace System.Runtime.InteropServices
{
	/// <summary>How the strings of a <see cref="LibraryImportAttribute"/> method are passed to native code.</summary>
	public enum StringMarshalling
	{
		/// <summary>By the type named with <see cref="LibraryImportAttribute.StringMarshallingCustomType"/>.</summary>
		Custom = 0,
		Utf8,
		Utf16
	}

	/// <summary>
	/// Marks a static partial method as a function of a native library whose marshalling code the C# compiler
	/// writes (the LibraryImport source generator of the .NET SDK). What reaches IL2X is that code and an
	/// inner [DllImport] method with arguments that need no conversion; the attribute itself is a declaration only.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
	public sealed class LibraryImportAttribute : Attribute
	{
		public LibraryImportAttribute(string libraryName) { LibraryName = libraryName; }

		public string LibraryName { get; }
		public string? EntryPoint { get; set; }
		public StringMarshalling StringMarshalling { get; set; }
		public Type? StringMarshallingCustomType { get; set; }
		public bool SetLastError { get; set; }
	}
}
