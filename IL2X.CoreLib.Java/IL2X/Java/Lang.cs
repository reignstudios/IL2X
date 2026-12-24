namespace IL2X.Java.Lang
{
	// Classes of java.lang, as far as the core library uses them (see JavaClassAttribute).

	/// <summary><c>java.lang.System</c>.</summary>
	internal static class JavaSystem
	{
		[NativeExtern(NativeTarget.Java, "java/lang/System.exit")]
		internal static extern void Exit(int status);

		/// <summary>The standard error stream of the JVM, in the encoding of the system.</summary>
		internal static extern IL2X.Java.IO.PrintStream Error
		{
			[NativeExtern(NativeTarget.Java, "getstatic java/lang/System.err")]
			get;
		}

		[NativeExtern(NativeTarget.Java, "java/lang/System.lineSeparator")]
		internal static extern string LineSeparator();

		[NativeExtern(NativeTarget.Java, "java/lang/System.nanoTime")]
		internal static extern long NanoTime();

		[NativeExtern(NativeTarget.Java, "java/lang/System.currentTimeMillis")]
		internal static extern long CurrentTimeMillis();

		/// <summary>Copies elements between two arrays of the JVM, which may be one array; the ranges may overlap.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/System.arraycopy")]
		internal static extern void ArrayCopy(object source, int sourceIndex, object destination, int destinationIndex, int length);

		/// <summary>The hash code <c>Object.hashCode</c> gives an object whose class does not override it; 0 for null.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/System.identityHashCode")]
		internal static extern int IdentityHashCode(object? value);
	}

	/// <summary><c>java.lang.StringBuilder</c>: text that is put together piece by piece.</summary>
	[JavaClass("java/lang/StringBuilder")]
	internal sealed class JavaStringBuilder
	{
		private JavaStringBuilder() { }

		[NativeExtern(NativeTarget.Java, "new java/lang/StringBuilder")]
		internal static extern JavaStringBuilder Create();

		[NativeExtern(NativeTarget.Java, "append")]
		internal extern JavaStringBuilder Append(string value);

		[NativeExtern(NativeTarget.Java, "append")]
		internal extern JavaStringBuilder Append(char value);

		[NativeExtern(NativeTarget.Java, "append")]
		private extern JavaStringBuilder Append(char[] characters, int offset, int length);

		internal JavaStringBuilder Append(System.ReadOnlySpan<char> span)
		{
			return span.Length == 0 ? this : Append(span._array!, span._start, span.Length);
		}

		internal extern int Length
		{
			[NativeExtern(NativeTarget.Java, "length")]
			get;
		}

		[NativeExtern(NativeTarget.Java, "toString")]
		public extern override string ToString();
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

		[NativeExtern(NativeTarget.Java, "isArray")]
		internal extern bool IsArray();

		[NativeExtern(NativeTarget.Java, "isPrimitive")]
		internal extern bool IsPrimitive();

		[NativeExtern(NativeTarget.Java, "isInterface")]
		internal extern bool IsInterface();

		/// <summary>An object of the other class is one of this class.</summary>
		[NativeExtern(NativeTarget.Java, "isAssignableFrom")]
		internal extern bool IsAssignableFrom(Class other);

		/// <summary>The class of the elements of an array class.</summary>
		[NativeExtern(NativeTarget.Java, "getComponentType")]
		internal extern Class GetComponentType();
	}

	/// <summary><c>java.lang.Throwable</c>: everything the JVM throws. A System.Exception is one (a RuntimeException).</summary>
	[JavaClass("java/lang/Throwable")]
	internal class Throwable
	{
		private protected Throwable() { }

		/// <summary>The name of the class and the message, as Java prints them.</summary>
		[NativeExtern(NativeTarget.Java, "toString")]
		public extern override string ToString();

		[NativeExtern(NativeTarget.Java, "getMessage")]
		internal extern string? GetMessage();

		[NativeExtern(NativeTarget.Java, "getCause")]
		internal extern Throwable? GetCause();

		[NativeExtern(NativeTarget.Java, "getStackTrace")]
		internal extern StackTraceElement[] GetStackTrace();

		[NativeExtern(NativeTarget.Java, "setStackTrace")]
		internal extern void SetStackTrace(StackTraceElement[] trace);

		/// <summary>Writes the exception and where it was thrown to standard error.</summary>
		[NativeExtern(NativeTarget.Java, "printStackTrace()V")]
		internal extern void PrintStackTrace();
	}

	[JavaClass("java/lang/StackTraceElement")]
	internal sealed class StackTraceElement
	{
		private StackTraceElement() { }
	}

	// The classes of what the JVM throws by itself, for the test which one an object is (IL2X.Runtime.JavaExceptions).

	[JavaClass("java/lang/NullPointerException")]
	internal sealed class NullPointerException { private NullPointerException() { } }

	[JavaClass("java/lang/ArithmeticException")]
	internal sealed class JavaArithmeticException { private JavaArithmeticException() { } }

	[JavaClass("java/lang/IndexOutOfBoundsException")]
	internal sealed class IndexOutOfBoundsException { private IndexOutOfBoundsException() { } }

	[JavaClass("java/lang/ClassCastException")]
	internal sealed class ClassCastException { private ClassCastException() { } }

	[JavaClass("java/lang/NegativeArraySizeException")]
	internal sealed class NegativeArraySizeException { private NegativeArraySizeException() { } }

	[JavaClass("java/lang/ArrayStoreException")]
	internal sealed class ArrayStoreException { private ArrayStoreException() { } }

	[JavaClass("java/lang/ExceptionInInitializerError")]
	internal sealed class ExceptionInInitializerError { private ExceptionInInitializerError() { } }

	[JavaClass("java/lang/NoClassDefFoundError")]
	internal sealed class NoClassDefFoundError { private NoClassDefFoundError() { } }

	[JavaClass("java/lang/OutOfMemoryError")]
	internal sealed class OutOfMemoryError { private OutOfMemoryError() { } }

	[JavaClass("java/lang/UnsupportedOperationException")]
	internal sealed class UnsupportedOperationException { private UnsupportedOperationException() { } }

	[JavaClass("java/lang/Exception")]
	internal sealed class JavaException { private JavaException() { } }

	/// <summary><c>java.lang.reflect.Array</c>: arrays whose element type is known only when the program runs.</summary>
	internal static class JavaArray
	{
		/// <summary>A new array with elements of this class, all zero or null.</summary>
		/// <summary>An element as an object of Java (a number in the box Java has for it).</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/reflect/Array.get(Ljava/lang/Object;I)Ljava/lang/Object;")]
		internal static extern object? Get(object array, int index);

		[NativeExtern(NativeTarget.Java, "java/lang/reflect/Array.set(Ljava/lang/Object;ILjava/lang/Object;)V")]
		internal static extern void Set(object array, int index, object? value);

		/// <summary>The number of elements of any array of the JVM.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/reflect/Array.getLength(Ljava/lang/Object;)I")]
		internal static extern int GetLength(object array);

		[NativeExtern(NativeTarget.Java, "java/lang/reflect/Array.newInstance(Ljava/lang/Class;I)Ljava/lang/Object;")]
		internal static extern object NewInstance(Class elementClass, int length);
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

	/// <summary><c>java.lang.Thread</c>.</summary>
	[JavaClass("java/lang/Thread")]
	internal sealed class JavaThread
	{
		private JavaThread() { }

		[NativeExtern(NativeTarget.Java, "java/lang/Thread.yield")]
		internal static extern void Yield();
	}

	/// <summary><c>java.lang.Runtime</c>.</summary>
	[JavaClass("java/lang/Runtime")]
	internal sealed class JavaRuntime
	{
		private JavaRuntime() { }

		[NativeExtern(NativeTarget.Java, "java/lang/Runtime.getRuntime()Ljava/lang/Runtime;")]
		internal static extern JavaRuntime Current();

		[NativeExtern(NativeTarget.Java, "availableProcessors")]
		internal extern int AvailableProcessors();
	}

	internal static class JavaProperties
	{
		/// <summary>An environment variable of the process; null when there is none of the name.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/System.getenv(Ljava/lang/String;)Ljava/lang/String;")]
		internal static extern string? Variable(string name);

		/// <summary>A property of the JVM, like "user.dir" (the directory the program was started in); null when there is none of the name.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/System.getProperty(Ljava/lang/String;)Ljava/lang/String;")]
		internal static extern string? Get(string name);
	}
}
