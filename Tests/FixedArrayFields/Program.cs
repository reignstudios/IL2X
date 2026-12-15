using System;
using System.Runtime.InteropServices;

// Arrays embedded in structures ([MarshalAs(UnmanagedType.ByValArray, SizeConst = n)]): in native memory the
// elements are part of the structure, in managed memory the field is a reference to an array.

[StructLayout(LayoutKind.Sequential)]
internal struct Rectangle
{
	public int Left;
	public int Top;
	public int Right;
	public int Bottom;
}

// like PAINTSTRUCT of Windows
[StructLayout(LayoutKind.Sequential)]
internal struct Paint
{
	public IntPtr Handle;
	public bool Erase;
	public Rectangle Area;
	public bool Restore;
	public bool Update;
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Reserved;
}

// like NCCALCSIZE_PARAMS of Windows
[StructLayout(LayoutKind.Sequential)]
internal struct Sizes
{
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public Rectangle[] Rectangles;
	public IntPtr Position;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct Packed
{
	public byte Kind;
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public double[] Values;
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)] public short[] Codes;
	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 4)] public string Tag;
}

[StructLayout(LayoutKind.Sequential)]
internal class Holder
{
	public int Count;
	[MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)] public uint[] Items = new uint[4];
	public Sizes Inner;
}

internal static class Windows
{
	[DllImport("msvcrt", CallingConvention = CallingConvention.Cdecl, EntryPoint = "memcpy")]
	public static extern IntPtr Copy(out Paint destination, ref Paint source, UIntPtr size);

	[DllImport("msvcrt", CallingConvention = CallingConvention.Cdecl, EntryPoint = "memcpy")]
	public static extern IntPtr Copy(IntPtr destination, ref Sizes source, UIntPtr size);
}

internal static class Others
{
	[DllImport("libc", CallingConvention = CallingConvention.Cdecl, EntryPoint = "memcpy")]
	public static extern IntPtr Copy(out Paint destination, ref Paint source, UIntPtr size);

	[DllImport("libc", CallingConvention = CallingConvention.Cdecl, EntryPoint = "memcpy")]
	public static extern IntPtr Copy(IntPtr destination, ref Sizes source, UIntPtr size);
}

internal static unsafe class Program
{
	private static void Main()
	{
		Console.WriteLine("sizes: " + (Marshal.SizeOf<Sizes>() - IntPtr.Size) + " " + Marshal.SizeOf<Packed>());

		// written to native memory and read back
		var sizes = new Sizes { Rectangles = new Rectangle[3], Position = 77 };
		for (int i = 0; i != 3; ++i) sizes.Rectangles[i] = new Rectangle { Left = i, Top = i * 10, Right = i * 100, Bottom = i * 1000 };
		IntPtr memory = Marshal.AllocHGlobal(Marshal.SizeOf<Sizes>());
		Marshal.StructureToPtr(sizes, memory, false);

		// the elements follow each other at the start of the structure
		int* numbers = (int*)memory;
		Console.Write("native:");
		for (int i = 0; i != 12; ++i) Console.Write(" " + numbers[i]);
		Console.WriteLine();
		numbers[5] = -5;

		Sizes read = Marshal.PtrToStructure<Sizes>(memory);
		Console.WriteLine("read: " + read.Rectangles.Length + " " + Text(read.Rectangles) + " " + read.Position + ", another array: " + !ReferenceEquals(read.Rectangles, sizes.Rectangles));

		// a longer array gives its first elements, no array gives zeros, a shorter one is refused
		sizes.Rectangles = new Rectangle[5];
		sizes.Rectangles[2].Left = 3;
		sizes.Rectangles[3].Left = 4;
		Marshal.StructureToPtr(sizes, memory, false);
		read = Marshal.PtrToStructure<Sizes>(memory);
		Console.WriteLine("longer: " + read.Rectangles.Length + " " + Text(read.Rectangles));

		sizes.Rectangles = null!;
		Marshal.StructureToPtr(sizes, memory, false);
		read = Marshal.PtrToStructure<Sizes>(memory);
		Console.WriteLine("none: " + read.Rectangles.Length + " " + Text(read.Rectangles) + " " + read.Position);

		sizes.Rectangles = new Rectangle[2];
		try
		{
			Marshal.StructureToPtr(sizes, memory, false);
			Console.WriteLine("shorter: no exception");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("shorter: ArgumentException");
		}
		Marshal.FreeHGlobal(memory);

		// with a packing, other elements and text
		var packed = new Packed { Kind = 9, Values = new[] { 1.5, -2.25, 1e10 }, Codes = new short[] { 1, -2, 3, -4, 5 }, Tag = "tag" };
		memory = Marshal.AllocHGlobal(Marshal.SizeOf<Packed>());
		Marshal.StructureToPtr(packed, memory, false);
		byte* bytes = (byte*)memory;
		Console.WriteLine("packed: " + bytes[0] + " " + *(double*)(bytes + 9) + " " + *(short*)(bytes + 25 + 8));
		Packed unpacked = Marshal.PtrToStructure<Packed>(memory);
		Console.WriteLine("unpacked: " + unpacked.Kind + " " + string.Join(" ", unpacked.Values) + " | " + string.Join(" ", unpacked.Codes) + " | " + unpacked.Tag);
		Marshal.FreeHGlobal(memory);

		// a class with a layout, and a structure with an array inside it
		var holder = new Holder { Count = 2 };
		holder.Items[0] = 10;
		holder.Items[3] = uint.MaxValue;
		holder.Inner.Rectangles = new Rectangle[3];
		holder.Inner.Rectangles[1].Bottom = 8;
		memory = Marshal.AllocHGlobal(Marshal.SizeOf<Holder>());
		Marshal.StructureToPtr(holder, memory, false);
		Holder other = Marshal.PtrToStructure<Holder>(memory)!;
		Console.WriteLine("class: " + other.Count + " " + string.Join(" ", other.Items) + " | " + Text(other.Inner.Rectangles));
		Marshal.FreeHGlobal(memory);

		// as arguments of native functions
		var paint = new Paint { Handle = 5, Erase = true, Area = new Rectangle { Left = 1, Top = 2, Right = 3, Bottom = 4 }, Update = true, Reserved = new byte[32] };
		for (int i = 0; i != 32; ++i) paint.Reserved[i] = (byte)(i * 3);
		Paint copy;
		UIntPtr size = (UIntPtr)Marshal.SizeOf<Paint>();
		if (OperatingSystem.IsWindows()) Windows.Copy(out copy, ref paint, size);
		else Others.Copy(out copy, ref paint, size);
		Console.WriteLine("copied: " + copy.Handle + " " + copy.Erase + " " + copy.Area.Right + " " + copy.Restore + " " + copy.Update + " " + copy.Reserved.Length
			+ " " + copy.Reserved[1] + " " + copy.Reserved[31]);

		sizes.Rectangles = new Rectangle[3];
		sizes.Rectangles[2].Top = 6;
		sizes.Position = 12;
		memory = Marshal.AllocHGlobal(Marshal.SizeOf<Sizes>());
		size = (UIntPtr)Marshal.SizeOf<Sizes>();
		if (OperatingSystem.IsWindows()) Windows.Copy(memory, ref sizes, size);
		else Others.Copy(memory, ref sizes, size);
		Console.WriteLine("through a pointer: " + ((int*)memory)[9] + " " + Marshal.PtrToStructure<Sizes>(memory).Position);
		Marshal.FreeHGlobal(memory);
	}

	private static string Text(Rectangle[] rectangles)
	{
		string text = "";
		foreach (Rectangle rectangle in rectangles) text += "[" + rectangle.Left + " " + rectangle.Top + " " + rectangle.Right + " " + rectangle.Bottom + "]";
		return text;
	}
}
