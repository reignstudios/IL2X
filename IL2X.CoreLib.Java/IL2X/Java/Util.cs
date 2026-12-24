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
}
