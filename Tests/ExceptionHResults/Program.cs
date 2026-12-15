using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;

// Exception.HResult: the error code native code knows an exception by. Each exception class of .NET has its
// own, which an exception has from the start, a class derived from it has too, and the program can replace.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal sealed class OwnException : Exception
{
}

internal sealed class OwnArgumentException : ArgumentOutOfRangeException
{
}

internal sealed class OwnCodeException : InvalidOperationException
{
	public OwnCodeException()
	{
		HResult = unchecked((int)0x80040201);
	}
}

internal static class Program
{
	private static void Show(Exception e)
	{
		Console.WriteLine("  " + e.GetType().Name + ": " + e.HResult.ToString("X8"));
	}

	private static void Classes()
	{
		Console.WriteLine("Of the class:");
		Show(new Exception());
		Show(new SystemException());
		Show(new ApplicationException());
		Show(new ArgumentException());
		Show(new ArgumentNullException());
		Show(new ArgumentOutOfRangeException());
		Show(new ArithmeticException());
		Show(new DivideByZeroException());
		Show(new OverflowException());
		Show(new ArrayTypeMismatchException());
		Show(new FormatException());
		Show(new IndexOutOfRangeException());
		Show(new InvalidCastException());
		Show(new InvalidOperationException());
		Show(new ObjectDisposedException("name"));
		Show(new NotImplementedException());
		Show(new NotSupportedException());
		Show(new PlatformNotSupportedException());
		Show(new NullReferenceException());
		Show(new OutOfMemoryException());
		Show(new RankException());
		Show(new TimeoutException());
		Show(new UnauthorizedAccessException());
		Show(new KeyNotFoundException());
		Show(new OperationCanceledException());
		Show(new TaskCanceledException());
		Show(new AggregateException());
		Show(new IOException());
		Show(new FileNotFoundException());
		Show(new DirectoryNotFoundException());
		Show(new EndOfStreamException());
		Show(new InvalidDataException());
		Show(new MemberAccessException());
		Show(new FieldAccessException());
		Show(new MissingMemberException());
		Show(new MissingMethodException());
		Show(new TypeLoadException());
		Show(new DllNotFoundException());
		Show(new EntryPointNotFoundException());
		Show(new ExternalException());
		Show(new COMException());
		Show(new SEHException());
		Show(new MarshalDirectiveException());
		Show(new SynchronizationLockException());
		Show(new ThreadStateException());
		Show(new AbandonedMutexException());
		Show(new LockRecursionException());
		Show(new SemaphoreFullException());
		Show(new AmbiguousMatchException());
		Show(new TargetException());
		Show(new TargetInvocationException(new Exception()));
		Show(new TargetParameterCountException());
		Show(new SerializationException());
		Show(new TimeZoneNotFoundException());
		Show(new System.Globalization.CultureNotFoundException());
		Show(new System.Runtime.CompilerServices.SwitchExpressionException());
		Show(new UriFormatException());
	}

	private static void Thrown()
	{
		Console.WriteLine("Thrown by the program itself:");

		int[] array = new int[2];
		object text = "text";
		string? none = null;
		int zero = array[0];
		var actions = new Action[]
		{
			() => array[2] = 1,
			() => Console.WriteLine((Exception)text),
			() => Console.WriteLine(none!.Length),
			() => Console.WriteLine(1 / zero),
			() => Console.WriteLine(checked(int.MaxValue + array.Length)),
			() => int.Parse("x"),
			() => new List<int>().RemoveAt(0),
			() => new Dictionary<string, int>()["missing"].ToString(),
			() => { var stream = new MemoryStream(); stream.Dispose(); stream.WriteByte(1); },
		};
		foreach (Action action in actions)
		{
			try
			{
				action();
				Console.WriteLine("  nothing");
			}
			catch (Exception e)
			{
				Show(e);
			}
		}
	}

	private static void OfTheProgram()
	{
		Console.WriteLine("Of the program:");

		Show(new OwnException());
		Show(new OwnArgumentException());
		Show(new OwnCodeException());

		var changed = new ArgumentException();
		changed.HResult = unchecked((int)0x80004005);
		Show(changed);
		changed.HResult = 5;
		Show(changed);
		changed.HResult = -1;
		Show(changed);

		Console.WriteLine("  for native code: " + Marshal.GetHRForException(new NotImplementedException()).ToString("X8")
			+ ", " + Marshal.GetHRForException(new OwnArgumentException()).ToString("X8")
			+ ", " + Marshal.GetHRForException(new OwnCodeException()).ToString("X8")
			+ ", " + Marshal.GetHRForException(null));
		Console.WriteLine("  with a code: " + new COMException("text", unchecked((int)0x80040154)).HResult.ToString("X8")
			+ ", " + new COMException("text", unchecked((int)0x80040154)).ErrorCode.ToString("X8")
			+ ", " + new ExternalException("text", 3).HResult.ToString("X8"));
	}

	private static void Main()
	{
		Classes();
		Thrown();
		OfTheProgram();
	}
}
