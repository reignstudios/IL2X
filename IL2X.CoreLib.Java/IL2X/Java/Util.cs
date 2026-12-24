namespace IL2X.Java.Util
{
	// Classes of java.util, as far as the core library uses them (see JavaClassAttribute).

	/// <summary><c>java.util.HashMap</c>: objects by a key, found through <c>hashCode</c> and <c>equals</c> of the key.</summary>
	[JavaClass("java/util/HashMap")]
	internal sealed class HashMap
	{
		internal HashMap() { }

		[NativeExtern(NativeTarget.Java, "put")]
		internal extern object? Put(object key, object? value);

		[NativeExtern(NativeTarget.Java, "get")]
		internal extern object? Get(object key);
	}

	/// <summary><c>java.util.TimeZone</c>: the time zone of the system.</summary>
	[JavaClass("java/util/TimeZone")]
	internal sealed class TimeZone
	{
		private TimeZone() { }

		[NativeExtern(NativeTarget.Java, "java/util/TimeZone.getDefault")]
		internal static extern TimeZone GetDefault();

		/// <summary>The milliseconds local time is ahead of UTC at a time given in milliseconds since 1970.</summary>
		[NativeExtern(NativeTarget.Java, "getOffset(J)I")]
		internal extern int GetOffset(long milliseconds);

		[NativeExtern(NativeTarget.Java, "getID")]
		internal extern string GetId();
	}
}
