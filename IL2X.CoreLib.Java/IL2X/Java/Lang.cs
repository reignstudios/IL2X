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

		/// <summary>The class with a name as <see cref="GetName"/> gives it. Throws when the jar has no such class.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/Class.forName(Ljava/lang/String;)Ljava/lang/Class;")]
		internal static extern Class ForName(string name);

		/// <summary>A new object of the class, made with the constructor of Java that takes nothing.</summary>
		[NativeExtern(NativeTarget.Java, "newInstance()Ljava/lang/Object;")]
		internal extern object NewInstance();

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

	[JavaClass("java/lang/IllegalMonitorStateException")]
	internal sealed class IllegalMonitorStateException { private IllegalMonitorStateException() { } }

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

	/// <summary><c>java.lang.Runnable</c>: what a thread of Java runs. A class of the program that implements it is one to Java.</summary>
	[JavaClass("java/lang/Runnable")]
	internal interface Runnable
	{
		[NativeExtern(NativeTarget.Java, "run")]
		void Run();
	}

	/// <summary><c>java.lang.Thread</c>.</summary>
	[JavaClass("java/lang/Thread")]
	internal sealed class JavaThread
	{
		private JavaThread() { }

		/// <summary>A thread that runs the object when it is started. A stack size of 0 leaves the size to the JVM.</summary>
		[NativeExtern(NativeTarget.Java, "new java/lang/Thread(Ljava/lang/ThreadGroup;Ljava/lang/Runnable;Ljava/lang/String;J)V")]
		internal static extern JavaThread Create(object? group, Runnable run, string name, long stackSize);

		[NativeExtern(NativeTarget.Java, "java/lang/Thread.currentThread")]
		internal static extern JavaThread Current();

		[NativeExtern(NativeTarget.Java, "java/lang/Thread.yield")]
		internal static extern void Yield();

		/// <summary>0 does not wait at all here (the sleep of Java takes it that way too).</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/Thread.sleep(J)V")]
		internal static extern void Sleep(long milliseconds);

		/// <summary>The calling thread holds the monitor of the object.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/Thread.holdsLock(Ljava/lang/Object;)Z")]
		internal static extern bool HoldsLock(object value);

		[NativeExtern(NativeTarget.Java, "start")]
		internal extern void Start();

		/// <summary>Waits until the thread has ended; 0 waits without a limit.</summary>
		[NativeExtern(NativeTarget.Java, "join(J)V")]
		internal extern void Join(long milliseconds);

		[NativeExtern(NativeTarget.Java, "isAlive")]
		internal extern bool IsAlive();

		/// <summary>A daemon thread does not keep the JVM running. Only before the thread is started.</summary>
		[NativeExtern(NativeTarget.Java, "setDaemon")]
		internal extern void SetDaemon(bool daemon);

		[NativeExtern(NativeTarget.Java, "setName")]
		internal extern void SetName(string name);
	}

	/// <summary><c>java.lang.ThreadLocal</c>: a value every thread has its own of; null until a thread sets it.</summary>
	[JavaClass("java/lang/ThreadLocal")]
	internal sealed class JavaThreadLocal
	{
		private JavaThreadLocal() { }

		[NativeExtern(NativeTarget.Java, "new java/lang/ThreadLocal")]
		internal static extern JavaThreadLocal Create();

		[NativeExtern(NativeTarget.Java, "get()Ljava/lang/Object;")]
		internal extern object? Get();

		[NativeExtern(NativeTarget.Java, "set(Ljava/lang/Object;)V")]
		internal extern void Set(object? value);

		[NativeExtern(NativeTarget.Java, "remove")]
		internal extern void Remove();
	}

	/// <summary>The monitor every object of Java has, beyond taking it and giving it back (System.Threading.Monitor).</summary>
	internal static class JavaMonitor
	{
		/// <summary>Gives the monitor up and waits until the object is notified or the time is over; 0 waits without a limit.</summary>
		[NativeExtern(NativeTarget.Java, "virtual java/lang/Object.wait(J)V")]
		internal static extern void Wait(object value, long milliseconds);

		[NativeExtern(NativeTarget.Java, "virtual java/lang/Object.notify")]
		internal static extern void Notify(object value);

		[NativeExtern(NativeTarget.Java, "virtual java/lang/Object.notifyAll")]
		internal static extern void NotifyAll(object value);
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

		/// <summary>Asks the JVM to collect. With HotSpot the collection is done when the call returns, unless the JVM was told to ignore the call.</summary>
		[NativeExtern(NativeTarget.Java, "gc")]
		internal extern void Collect();

		/// <summary>Runs the <c>finalize</c> methods that are due.</summary>
		[NativeExtern(NativeTarget.Java, "runFinalization")]
		internal extern void RunFinalization();

		[NativeExtern(NativeTarget.Java, "totalMemory")]
		internal extern long TotalMemory();

		[NativeExtern(NativeTarget.Java, "freeMemory")]
		internal extern long FreeMemory();
	}

	/// <summary>What the JVM says about its threads (<c>java.lang.management.ThreadMXBean</c>).</summary>
	internal static class JavaManagement
	{
		[NativeExtern(NativeTarget.Java, "java/lang/management/ManagementFactory.getThreadMXBean()Ljava/lang/management/ThreadMXBean;")]
		internal static extern object Threads();

		/// <summary>
		/// The bytes the calling thread has allocated, or -1 where the JVM does not count them. A method of
		/// the interface HotSpot adds to the one of Java (Java 14), so no object of another JVM is one of it.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "interface com/sun/management/ThreadMXBean.getCurrentThreadAllocatedBytes()J")]
		internal static extern long AllocatedByCurrentThread(object threads);
	}

	internal static class JavaProperties
	{
		/// <summary>An environment variable of the process; null when there is none of the name.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/System.getenv(Ljava/lang/String;)Ljava/lang/String;")]
		internal static extern string? Variable(string name);

		/// <summary>What the JVM is asked about itself (<c>java.lang.management.RuntimeMXBean</c>).</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/management/ManagementFactory.getRuntimeMXBean()Ljava/lang/management/RuntimeMXBean;")]
		internal static extern object Machine();

		/// <summary>The name of the running JVM, which HotSpot makes of the number of the process, an @ and the name of the machine.</summary>
		[NativeExtern(NativeTarget.Java, "interface java/lang/management/RuntimeMXBean.getName()Ljava/lang/String;")]
		internal static extern string MachineName(object machine);

		/// <summary>A property of the JVM, like "user.dir" (the directory the program was started in); null when there is none of the name.</summary>
		[NativeExtern(NativeTarget.Java, "java/lang/System.getProperty(Ljava/lang/String;)Ljava/lang/String;")]
		internal static extern string? Get(string name);
	}
}
