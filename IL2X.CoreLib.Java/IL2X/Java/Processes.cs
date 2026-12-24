using IL2X;
using IL2X.Java.IO;
using IL2X.Java.Util;

namespace IL2X.Java.Lang
{
	// The classes of java.lang that start and follow other programs, as far as the core library uses them
	// (see JavaClassAttribute).

	/// <summary><c>java.lang.ProcessBuilder</c>: what to start, and how.</summary>
	[JavaClass("java/lang/ProcessBuilder")]
	internal sealed class JavaProcessBuilder
	{
		private JavaProcessBuilder() { }

		/// <summary>The program and its arguments.</summary>
		[NativeExtern(NativeTarget.Java, "new java/lang/ProcessBuilder([Ljava/lang/String;)V")]
		internal static extern JavaProcessBuilder Create(string[] command);

		/// <summary>The directory the program starts in.</summary>
		[NativeExtern(NativeTarget.Java, "directory(Ljava/io/File;)Ljava/lang/ProcessBuilder;")]
		internal extern JavaProcessBuilder Directory(JavaFile directory);

		/// <summary>The program reads and writes what this program reads and writes.</summary>
		[NativeExtern(NativeTarget.Java, "inheritIO()Ljava/lang/ProcessBuilder;")]
		internal extern JavaProcessBuilder InheritIO();

		/// <summary>What the program writes as errors goes where its output goes.</summary>
		[NativeExtern(NativeTarget.Java, "redirectErrorStream(Z)Ljava/lang/ProcessBuilder;")]
		internal extern JavaProcessBuilder RedirectErrorStream(bool redirect);

		/// <summary>Starts the program. Throws <c>java.io.IOException</c> with the error of the system in its message when it cannot.</summary>
		[NativeExtern(NativeTarget.Java, "start()Ljava/lang/Process;")]
		internal extern JavaProcess Start();
	}

	/// <summary><c>java.lang.Process</c>: a program this one started.</summary>
	[JavaClass("java/lang/Process")]
	internal sealed class JavaProcess
	{
		private JavaProcess() { }

		/// <summary>Waits until the program has ended and returns what it returned.</summary>
		[NativeExtern(NativeTarget.Java, "waitFor()I")]
		internal extern int WaitFor();

		/// <summary>Waits until the program has ended, for the given time at most. True when it has ended.</summary>
		[NativeExtern(NativeTarget.Java, "waitFor(JLjava/util/concurrent/TimeUnit;)Z")]
		internal extern bool WaitFor(long time, TimeUnit unit);

		/// <summary>What the program returned. Throws when it still runs.</summary>
		[NativeExtern(NativeTarget.Java, "exitValue()I")]
		internal extern int ExitValue();

		[NativeExtern(NativeTarget.Java, "isAlive()Z")]
		internal extern bool IsAlive();

		/// <summary>Ends the program at once.</summary>
		[NativeExtern(NativeTarget.Java, "destroyForcibly()Ljava/lang/Process;")]
		internal extern JavaProcess DestroyForcibly();

		/// <summary>The number the system gave the process (Java 9).</summary>
		[NativeExtern(NativeTarget.Java, "pid()J")]
		internal extern long Pid();

		/// <summary>What the program writes, unless it was started with <see cref="JavaProcessBuilder.InheritIO"/>.</summary>
		[NativeExtern(NativeTarget.Java, "getInputStream()Ljava/io/InputStream;")]
		internal extern InputStream GetInputStream();
	}
}
