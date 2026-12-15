using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

// Small members of the core library that the code the .NET SDK writes for COM interfaces
// ([GeneratedComInterface]) calls: memory that belongs to a type, a static field at a fixed address and the
// address of a read only reference, the exception for the failure code of an interface method, and the
// marshallers that turn an exception into what a method called by native code returns.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct Table
{
	public void* First;
	public void* Second;
	public int Count;
}

internal unsafe interface IHasTable
{
	// what the generated code of a COM interface has: a table of functions in a static field of an interface,
	// filled by the static constructor, whose address is given to native code
	[FixedAddressValueType]
	public static readonly Table Functions;

	static IHasTable()
	{
		Functions.First = (delegate*<int, int>)&Program.Double;
		Functions.Second = (delegate*<int, int>)&Program.Negate;
		Functions.Count = 2;
	}

	static void* Address => Unsafe.AsPointer(in Functions);
}

internal static unsafe class Program
{
	[FixedAddressValueType]
	private static readonly Guid s_id = new Guid("00020400-0000-0000-C000-000000000046");

	[FixedAddressValueType]
	private static long s_number = 0x1122334455667788;

	internal static int Double(int value) => value * 2;
	internal static int Negate(int value) => -value;

	private static void* AddressOf(in long value) => Unsafe.AsPointer(in value);

	private static void Addresses()
	{
		Console.WriteLine("Addresses:");

		Table* table = (Table*)IHasTable.Address;
		Console.WriteLine("  table: " + table->Count + ", " + ((delegate*<int, int>)table->First)(21) + ", " + ((delegate*<int, int>)table->Second)(21));

		void* id = Unsafe.AsPointer(in s_id);
		void* number = Unsafe.AsPointer(ref s_number);
		for (int i = 0; i < 3; i++)
		{
			var garbage = new object[1000];
			for (int j = 0; j < garbage.Length; j++) garbage[j] = new byte[100];
			GC.Collect();
		}
		Console.WriteLine("  stay where they are: " + (id == Unsafe.AsPointer(in s_id)) + ", " + (number == AddressOf(in s_number))
			+ ", " + (table == IHasTable.Address));
		Console.WriteLine("  through the address: " + *(Guid*)id + ", " + (*(long*)number).ToString("X"));

		// a read only reference to a local and to an element
		long local = 5;
		ref readonly long reference = ref local;
		*(long*)Unsafe.AsPointer(in reference) = 6;
		int[] array = { 1, 2, 3 };
		fixed (int* first = array)
		{
			ref readonly int second = ref array[1];
			Console.WriteLine("  local: " + local + ", element: " + ((int*)Unsafe.AsPointer(in second) - first));
		}
	}

	private static void TypeMemory()
	{
		Console.WriteLine("Memory of a type:");

		byte* memory = (byte*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(Program), 4096);
		int notZero = 0;
		for (int i = 0; i < 4096; i++)
		{
			if (memory[i] != 0) notZero++;
			memory[i] = (byte)i;
		}
		byte* more = (byte*)RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(Table), 24);
		for (int i = 0; i < 24; i++)
		{
			if (more[i] != 0) notZero++;
		}
		Console.WriteLine("  allocated: " + (memory != null) + ", another block: " + (more != null && more != memory)
			+ ", bytes that are not zero: " + notZero + ", kept: " + (memory[4095] == 255));

		try
		{
			RuntimeHelpers.AllocateTypeAssociatedMemory(typeof(Program), -1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("  negative size: ArgumentOutOfRangeException");
		}
	}

	private static void FailureCodes()
	{
		Console.WriteLine("Failure codes of an interface method:");

		Guid iid = s_id;
		foreach (int code in new[] { 0, 1, unchecked((int)0x80004001), unchecked((int)0x80004002), unchecked((int)0x80004003),
			unchecked((int)0x80004005), unchecked((int)0x80070057), unchecked((int)0x8007000E), unchecked((int)0x80131509), unchecked((int)0x80040154) })
		{
			string thrown = "nothing";
			try
			{
				Marshal.ThrowExceptionForHR(code, in iid, IntPtr.Zero);
			}
			catch (Exception e)
			{
				thrown = e.GetType().Name + " " + e.HResult.ToString("X8");
			}
			Exception? exception = Marshal.GetExceptionForHR(code, in iid, IntPtr.Zero);
			Console.WriteLine("  " + code.ToString("X8") + ": " + thrown + ", " + (exception == null ? "null" : exception.GetType().Name));
		}
	}

	private static void Exceptions()
	{
		Console.WriteLine("Exceptions as results:");

		Exception[] exceptions =
		{
			new ArgumentException("a"), new NotImplementedException(), new InvalidCastException(), new InvalidOperationException(),
			new COMException("c", unchecked((int)0x80040154)), new Exception("e"), new OutOfMemoryException()
		};
		foreach (Exception e in exceptions)
		{
			Console.WriteLine("  " + e.GetType().Name + ": "
				+ ExceptionAsHResultMarshaller<int>.ConvertToUnmanaged(e).ToString("X8")
				+ " " + ExceptionAsHResultMarshaller<uint>.ConvertToUnmanaged(e).ToString("X8")
				+ " " + ExceptionAsHResultMarshaller<long>.ConvertToUnmanaged(e).ToString("X")
				+ " " + ExceptionAsHResultMarshaller<short>.ConvertToUnmanaged(e).ToString("X")
				+ " " + ExceptionAsHResultMarshaller<ushort>.ConvertToUnmanaged(e).ToString("X")
				+ " " + ExceptionAsHResultMarshaller<byte>.ConvertToUnmanaged(e).ToString("X")
				+ " " + (ExceptionAsHResultMarshaller<nint>.ConvertToUnmanaged(e) == e.HResult)
				+ " " + ExceptionAsHResultMarshaller<double>.ConvertToUnmanaged(e)
				+ " " + ExceptionAsHResultMarshaller<float>.ConvertToUnmanaged(e));
		}

		Exception any = exceptions[0];
		Console.WriteLine("  default: " + ExceptionAsDefaultMarshaller<int>.ConvertToUnmanaged(any) + ", " + ExceptionAsDefaultMarshaller<double>.ConvertToUnmanaged(any)
			+ ", " + (ExceptionAsDefaultMarshaller<nint>.ConvertToUnmanaged(any) == 0) + ", " + ExceptionAsDefaultMarshaller<Guid>.ConvertToUnmanaged(any));
		Console.WriteLine("  not a number: " + double.IsNaN(ExceptionAsNaNMarshaller<double>.ConvertToUnmanaged(any)) + ", " + float.IsNaN(ExceptionAsNaNMarshaller<float>.ConvertToUnmanaged(any)));
		ExceptionAsVoidMarshaller.ConvertToUnmanaged(any);
		Console.WriteLine("  nothing: done");
	}

	private static void Main()
	{
		Addresses();
		TypeMemory();
		FailureCodes();
		Exceptions();
	}
}
