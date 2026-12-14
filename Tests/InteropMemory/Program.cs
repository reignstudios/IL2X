using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

// Memory that is allocated on one side of a native call and released on the other. That only works when both
// sides use the same allocator, and on Windows there are several: what the marshalling of P/Invoke hands over
// and Marshal.AllocCoTaskMem is memory of the COM task allocator (CoTaskMemAlloc / CoTaskMemFree),
// Marshal.AllocHGlobal is LocalAlloc / LocalFree, NativeMemory is malloc / free of the C runtime, and its
// aligned blocks are _aligned_malloc / _aligned_free.
//
// The native library (MemoryNative.c, part of the program like the one of Tests/NativeLibrary) uses exactly
// those functions, and watches the task allocator to tell whether the program did: see the comment there.
// A program that releases with another function, or does not release at all, prints False where True is
// expected or does not get to the end.
// ExpectedOutput.txt is what the same program prints when it runs on .NET with the library as a DLL.

[UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
internal delegate string TextFunction(int number);

// text native code may keep, release and replace
[StructLayout(LayoutKind.Sequential)]
internal struct Entry
{
	public int Id;
	[MarshalAs(UnmanagedType.LPWStr)] public string? Name;
	[MarshalAs(UnmanagedType.LPStr)] public string? Note;
}

/// <summary>The library through [DllImport].</summary>
internal static class Classic
{
	private const string Library = "MemoryNative";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_watch();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void memory_unwatch();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_noted(int index);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_is_task_block(IntPtr block);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_was_released(IntPtr block);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int memory_outstanding();

	// a string as the result: copied, and released by the marshalling
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
	internal static extern string memory_text_utf16(int number);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	[return: MarshalAs(UnmanagedType.LPUTF8Str)]
	internal static extern string memory_text_utf8(int number);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "memory_text_utf8")]
	internal static extern string memory_text_ansi(int number);

	// the same text as an address: the program releases it itself
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "memory_text_utf16")]
	internal static extern IntPtr memory_text_pointer(int number);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_text_function();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_task_block(int size);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_take_task_block(IntPtr block);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int memory_entry_read(Entry entry);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int memory_entry_rename(ref Entry entry);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "memory_entry_rename")]
	internal static extern int memory_entry_rename_at(IntPtr entry);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int memory_entry_length(IntPtr entry);

	// an array of text: every text is a copy the library may release and replace
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
	internal static extern int memory_texts_read(string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int memory_texts_replace([In, Out] string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "memory_texts_replace")]
	internal static extern int memory_texts_store([Out] string?[] texts, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_local_block(int size);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_local_handle(int size);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_local_handle_released(IntPtr handle);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_take_local(IntPtr block, int size);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_heap_block(int size);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int memory_take_heap(IntPtr block);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memory_aligned_block(int size, int alignment);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern bool memory_take_aligned(IntPtr block, int size, int alignment);
}

/// <summary>The library through [LibraryImport]: the marshallers of the core library release what it returns.</summary>
internal static partial class Generated
{
	private const string Library = "MemoryNative";

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial string? memory_text_utf16(int number);

	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf8)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial string? memory_text_utf8(int number);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	[return: MarshalUsing(CountElementName = "count")]
	internal static partial int[] memory_numbers(int count);

	[LibraryImport(Library)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial void memory_numbers_out(int count, [MarshalUsing(CountElementName = "count")] out int[] numbers);

	// the copy of the text is one the library may release, and the program releases what the library stored
	[LibraryImport(Library, StringMarshalling = StringMarshalling.Utf16)]
	[UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
	internal static partial int memory_text_replace(ref string text);
}

internal static unsafe class Program
{
	/// <summary>Whether a block the library handed out or was given was released through the task allocator (0: the last one).</summary>
	private static bool Released(int index = 0) => Classic.memory_was_released(Classic.memory_noted(index));

	/// <summary>Only on Windows there is something to watch; elsewhere the library answers that every block was released.</summary>
	private static bool Watched => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

	private static string Join(int[] values)
	{
		string text = "";
		for (int i = 0; i < values.Length; ++i) text += (i == 0 ? "" : " ") + values[i];
		return text;
	}

	// ---- the library allocates, the program releases ----

	private static void Results()
	{
		string wide = Classic.memory_text_utf16(1);
		bool wideReleased = Released();
		string narrow = Classic.memory_text_utf8(2);
		bool narrowReleased = Released();
		string ansi = Classic.memory_text_ansi(3);
		bool ansiReleased = Released();
		Console.WriteLine("string results: " + wide + ", " + narrow + ", " + ansi + "; released: " + wideReleased + " " + narrowReleased + " " + ansiReleased);

		TextFunction function = Marshal.GetDelegateForFunctionPointer<TextFunction>(Classic.memory_text_function());
		string called = function(4);
		Console.WriteLine("string result of a delegate: " + called + "; released: " + Released());

		string? generatedWide = Generated.memory_text_utf16(5);
		wideReleased = Released();
		string? generatedNarrow = Generated.memory_text_utf8(6);
		narrowReleased = Released();
		Console.WriteLine("string results, generated: " + generatedWide + ", " + generatedNarrow + "; released: " + wideReleased + " " + narrowReleased);

		int[] numbers = Generated.memory_numbers(4);
		bool numbersReleased = Released();
		Generated.memory_numbers_out(3, out int[] tens);
		Console.WriteLine("array results, generated: " + Join(numbers) + ", " + Join(tens) + "; released: " + numbersReleased + " " + Released());

		string text = "to be replaced";
		int length = Generated.memory_text_replace(ref text);
		Console.WriteLine("text the library replaced, generated: " + length + ", " + text + "; released: " + Released());

		// what the program takes as an address is the program's to release
		IntPtr block = Classic.memory_task_block(64);
		byte content = Marshal.ReadByte(block, 63);
		bool before = Watched && Released();
		Marshal.FreeCoTaskMem(block);
		Console.WriteLine("block of the library: " + content + "; released: " + before + " " + Released());

		IntPtr pointer = Classic.memory_text_pointer(7);
		string? read = Marshal.PtrToStringUni(pointer);
		Marshal.ZeroFreeCoTaskMemUnicode(pointer);
		Console.WriteLine("text of the library: " + read + "; released: " + Released());

		// a size of 0 releases the block on Windows; elsewhere there is a block to release afterwards
		block = Classic.memory_task_block(16);
		Marshal.FreeCoTaskMem(Marshal.ReAllocCoTaskMem(block, 0));
		Console.WriteLine("block of the library resized to nothing; released: " + Released());
	}

	// ---- the program allocates, the library releases ----

	private static void Arguments()
	{
		IntPtr block = Marshal.AllocCoTaskMem(100);
		bool known = Classic.memory_is_task_block(block);
		Marshal.WriteInt32(block, 96, 0x12345678);
		block = Marshal.ReAllocCoTaskMem(block, 5000);
		int kept = Marshal.ReadInt32(block, 96);
		bool stillKnown = Classic.memory_is_task_block(block);
		Console.WriteLine("block of the program: " + known + " " + stillKnown + " " + (kept == 0x12345678) + "; taken: " + Classic.memory_take_task_block(block));

		block = Marshal.ReAllocCoTaskMem(IntPtr.Zero, 10);
		Console.WriteLine("block of the program, from nothing; taken: " + Classic.memory_take_task_block(block));

		bool unicode = Classic.memory_take_task_block(Marshal.StringToCoTaskMemUni("unicode"));
		bool utf8 = Classic.memory_take_task_block(Marshal.StringToCoTaskMemUTF8("utf8"));
		bool ansi = Classic.memory_take_task_block(Marshal.StringToCoTaskMemAnsi("ansi"));
		bool auto = Classic.memory_take_task_block(Marshal.StringToCoTaskMemAuto("auto"));
		Console.WriteLine("text of the program; taken: " + unicode + " " + utf8 + " " + ansi + " " + auto);
	}

	// ---- text in structures: allocated by one side, replaced by the other, released by whoever has it last ----

	private static void Structures()
	{
		var entry = new Entry { Id = 7, Name = "first name", Note = "first note" };
		int known = Classic.memory_entry_read(entry);
		Console.WriteLine("structure by value: " + known + " texts of the task allocator; released: " + Released(0) + " " + Released(1));

		int replaced = Classic.memory_entry_rename(ref entry);
		Console.WriteLine("structure by reference: " + replaced + " texts replaced, " + entry.Id + ", " + entry.Name + ", " + entry.Note + "; released: " + Released(0) + " " + Released(1));

		IntPtr memory = Marshal.AllocHGlobal(Marshal.SizeOf<Entry>());
		Marshal.StructureToPtr(entry, memory, false);
		int length = Classic.memory_entry_length(memory);
		replaced = Classic.memory_entry_rename_at(memory);
		Entry copy = Marshal.PtrToStructure<Entry>(memory);
		bool before = Watched && (Released(0) || Released(1));
		Marshal.DestroyStructure<Entry>(memory);
		Console.WriteLine("structure in native memory: " + length + ", " + replaced + " texts replaced, " + copy.Id + ", " + copy.Name + ", " + copy.Note
			+ "; released: " + before + " " + Released(0) + " " + Released(1));
		Marshal.FreeHGlobal(memory);
	}

	// ---- arrays of text: the same, for every text of the array ----

	private static string Join(string?[] values)
	{
		string text = "";
		for (int i = 0; i < values.Length; ++i) text += (i == 0 ? "" : "|") + (values[i] ?? "(null)");
		return text;
	}

	private static void Texts()
	{
		string?[] texts = new string?[3];
		texts[0] = "first";
		texts[1] = "second";
		int known = Classic.memory_texts_read(texts, texts.Length);
		Console.WriteLine("array of text: " + known + " texts of the task allocator; released: " + Released(0) + " " + Released(1));

		// the library released the texts of the program, and the program releases the texts of the library
		texts[1] = null;
		texts[2] = "third";
		int replaced = Classic.memory_texts_replace(texts, texts.Length);
		Console.WriteLine("array of text the library replaced: " + replaced + ", " + Join(texts) + "; released: " + Released(0) + " " + Released(1));

		// nothing goes in: the library finds no text and stores its own
		string?[] stored = new string?[3];
		stored[1] = "never seen";
		replaced = Classic.memory_texts_store(stored, stored.Length);
		Console.WriteLine("array of text the library stored: " + replaced + ", " + Join(stored) + "; released: " + Released(0) + " " + Released(1));
	}

	// ---- local memory ----

	private static void Local()
	{
		IntPtr block = Marshal.AllocHGlobal(100);
		Marshal.WriteByte(block, 99, 1);
		bool taken = Classic.memory_take_local(block, 100);
		bool unicode = Classic.memory_take_local(Marshal.StringToHGlobalUni("local"), 12);
		bool ansi = Classic.memory_take_local(Marshal.StringToHGlobalAnsi("local"), 6);
		bool auto = Classic.memory_take_local(Marshal.StringToHGlobalAuto("local"), 6);
		Console.WriteLine("local memory of the program; taken: " + taken + " " + unicode + " " + ansi + " " + auto);

		block = Classic.memory_local_block(32);
		block = Marshal.ReAllocHGlobal(block, new IntPtr(5000));
		byte kept = Marshal.ReadByte(block, 31);
		Marshal.WriteByte(block, 4999, 1);
		Marshal.FreeHGlobal(block);

		// a handle is not the address of a block: only the function for local memory can release it
		IntPtr handle = Classic.memory_local_handle(32);
		Marshal.FreeHGlobal(handle);
		Console.WriteLine("local memory of the library: " + kept + "; handle released: " + Classic.memory_local_handle_released(handle));

		IntPtr fresh = Marshal.ReAllocHGlobal(IntPtr.Zero, new IntPtr(16));
		Marshal.WriteByte(fresh, 15, 1);
		Marshal.FreeHGlobal(fresh);
		Marshal.ZeroFreeGlobalAllocUnicode(Marshal.StringToHGlobalUni("secret"));
		Marshal.ZeroFreeGlobalAllocAnsi(Marshal.StringToHGlobalAnsi("secret"));

		// Windows uses small numbers where it takes addresses otherwise; they are not memory
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			Marshal.FreeHGlobal(new IntPtr(1234));
			Marshal.FreeCoTaskMem(new IntPtr(1234));
		}
		Marshal.FreeHGlobal(IntPtr.Zero);
		Marshal.FreeCoTaskMem(IntPtr.Zero);
		Console.WriteLine("local memory: resized from nothing, zeroed, and nothing released for values that are no addresses");
	}

	// ---- the C heap ----

	private static void Heap()
	{
		byte* block = (byte*)NativeMemory.Alloc(100);
		block[0] = 42;
		int first = Classic.memory_take_heap((IntPtr)block);

		block = (byte*)Classic.memory_heap_block(64);
		byte content = block[63];
		block = (byte*)NativeMemory.Realloc(block, 4000);
		content += block[63];
		NativeMemory.Free(block);
		Console.WriteLine("C heap: " + first + " " + content);

		// aligned blocks are the same on both sides on Windows only, in .NET as well
		bool taken = true, resized = true;
		content = 0x5A;
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			taken = Classic.memory_take_aligned((IntPtr)NativeMemory.AlignedAlloc(100, 64), 100, 64);

			block = (byte*)Classic.memory_aligned_block(100, 128);
			content = block[99];
			block = (byte*)NativeMemory.AlignedRealloc(block, 3000, 128);
			resized = block[99] == content && Classic.memory_take_aligned((IntPtr)block, 3000, 128);

			block = (byte*)Classic.memory_aligned_block(48, 32);
			NativeMemory.AlignedFree(block);
		}
		Console.WriteLine("aligned blocks: " + taken + " " + content + " " + resized);
	}

	private static int Main()
	{
		Console.WriteLine("watching the task allocator: " + Classic.memory_watch());
		Results();
		Arguments();
		Structures();
		Texts();
		Local();
		Heap();
		Console.WriteLine("blocks of the library that were not released: " + Classic.memory_outstanding());
		Classic.memory_unwatch();
		return 17;
	}
}
