namespace IL2X.Java.Lang
{
	// Classes of java.lang, as far as the core library uses them (see JavaClassAttribute).

	/// <summary><c>java.lang.System</c>.</summary>
	internal static class JavaSystem
	{
		[NativeExtern(NativeTarget.Java, "java/lang/System.exit")]
		internal static extern void Exit(int status);

		[NativeExtern(NativeTarget.Java, "java/lang/System.lineSeparator")]
		internal static extern string LineSeparator();

		[NativeExtern(NativeTarget.Java, "java/lang/System.nanoTime")]
		internal static extern long NanoTime();

		[NativeExtern(NativeTarget.Java, "java/lang/System.currentTimeMillis")]
		internal static extern long CurrentTimeMillis();
	}

	/// <summary><c>java.lang.Class</c>: what the JVM knows of the class of an object.</summary>
	[JavaClass("java/lang/Class")]
	internal sealed class Class
	{
		private Class() { }

		[NativeExtern(NativeTarget.Java, "virtual java/lang/Object.getClass")]
		internal static extern Class Of(object value);

		/// <summary>The name with dots (<c>System.Exception</c>): for a type that is not generic and not nested, its .NET name.</summary>
		[NativeExtern(NativeTarget.Java, "getName")]
		internal extern string GetName();
	}

	/// <summary><c>java.lang.Float</c> and <c>java.lang.Double</c>: the bits of floating point numbers.</summary>
	internal static class JavaNumbers
	{
		[NativeExtern(NativeTarget.Java, "java/lang/Float.intBitsToFloat")]
		internal static extern float Int32BitsToSingle(int bits);

		[NativeExtern(NativeTarget.Java, "java/lang/Float.floatToRawIntBits")]
		internal static extern int SingleToInt32Bits(float value);

		[NativeExtern(NativeTarget.Java, "java/lang/Double.longBitsToDouble")]
		internal static extern double Int64BitsToDouble(long bits);

		[NativeExtern(NativeTarget.Java, "java/lang/Double.doubleToRawLongBits")]
		internal static extern long DoubleToInt64Bits(double value);
	}
}
