using System;

// Unsafe code: pointers to locals, fields, arrays and strings, pointer arithmetic and casts.
internal unsafe struct Header
{
	public int Length;
	public short Kind;
	public byte Flags;
	public Header* Next;
}

internal unsafe class Buffer
{
	public int[] Data = new int[8];
	public int Marker = 5;
	public long Wide = 0x0102030405060708L;
}

internal static unsafe class Program
{
	private static int s_static = 11;

	private static void Fill(int* destination, int count, int value)
	{
		for (int i = 0; i < count; ++i) destination[i] = value + i;
	}

	private static int Sum(int* start, int* end)
	{
		int sum = 0;
		for (int* cursor = start; cursor < end; ++cursor) sum += *cursor;
		return sum;
	}

	private static void Swap(int* left, int* right)
	{
		int temp = *left;
		*left = *right;
		*right = temp;
	}

	private static int Length(char* text)
	{
		char* cursor = text;
		while (*cursor != '\0') ++cursor;
		return (int)(cursor - text);
	}

	private static void Copy(void* destination, void* source, int byteCount)
	{
		byte* to = (byte*)destination;
		byte* from = (byte*)source;
		while (byteCount-- > 0) *to++ = *from++;
	}

	private static int Chain(Header* header)
	{
		int total = 0;
		for (; header != null; header = header->Next) total += header->Length * header->Kind + header->Flags;
		return total;
	}

	private static int Main()
	{
		// locals
		int a = 1;
		int b = 2;
		int* pointer = &a;
		*pointer += 10;
		Swap(&a, &b);
		Console.WriteLine(a * 100 + b);

		int copied = 0;
		Copy(&copied, &a, sizeof(int));
		Console.WriteLine(copied == a);

		// arrays
		int[] numbers = new int[10];
		fixed (int* first = numbers)
		{
			Fill(first, numbers.Length, 5);
			Console.WriteLine(Sum(first, first + numbers.Length));
			int* middle = first + 5;
			Console.WriteLine(*middle + middle[-1] + middle[1]);
			Console.WriteLine(middle - first);
			Console.WriteLine(middle > first && first + 10 >= middle);
			Swap(first, first + 9);
		}
		Console.WriteLine(numbers[0] * 100 + numbers[9]);

		fixed (int* third = &numbers[3])
		{
			*third = 1000;
			third[1] = 2000;
		}
		Console.WriteLine(numbers[3] + numbers[4]);

		// differently sized elements seen through pointers
		byte[] bytes = new byte[8];
		fixed (byte* raw = bytes)
		{
			short* shorts = (short*)raw;
			shorts[1] = 0x0102;
			uint* words = (uint*)(raw + 4);
			*words = 0xAABBCCDD;
			Console.WriteLine(raw[2] + raw[3]);
			Console.WriteLine(raw[4] + raw[5] + raw[6] + raw[7]);
			Console.WriteLine(*(ushort*)(raw + 2));
		}

		// strings
		string text = "pointer";
		fixed (char* chars = text)
		{
			Console.WriteLine(Length(chars));
			Console.WriteLine(chars[2]);
			Console.WriteLine(new string(chars + 3));
			Console.WriteLine(new string(chars, 1, 3));
		}

		// fields of objects and structs, statics
		Buffer buffer = new Buffer();
		fixed (int* marker = &buffer.Marker)
		{
			*marker *= 4;
		}
		fixed (long* widePointer = &buffer.Wide)
		{
			byte* part = (byte*)widePointer;
			int low = part[0] + part[7];
			Console.WriteLine(low);
		}
		fixed (int* data = buffer.Data)
		{
			Fill(data + 2, 3, buffer.Marker);
		}
		Console.WriteLine(buffer.Data[2] + buffer.Data[3] + buffer.Data[4] + buffer.Data[5]);

		fixed (int* value = &s_static)
		{
			*value += 31;
		}
		Console.WriteLine(s_static);

		Header tail = new Header { Length = 3, Kind = 2, Flags = 1 };
		Header head = new Header { Length = 5, Kind = -1, Flags = 200, Next = &tail };
		Header* headPointer = &head;
		headPointer->Length++;
		(*headPointer).Kind -= 1;
		Console.WriteLine(Chain(headPointer));
		Console.WriteLine(headPointer->Next->Next == null);

		// sizes and conversions
		Console.WriteLine(sizeof(byte) + sizeof(short) * 10 + sizeof(int) * 100 + sizeof(long) * 1000);
		Console.WriteLine(sizeof(char) + sizeof(double) * 10 + sizeof(float) * 100 + sizeof(bool) * 1000);
		Console.WriteLine(sizeof(nint) == sizeof(void*));
		Console.WriteLine(sizeof(Header) >= sizeof(int) + sizeof(short) + sizeof(byte) + sizeof(void*));

		void* opaque = &a;
		int* back = (int*)opaque;
		Console.WriteLine(*back == a);
		nint address = (nint)opaque;
		Console.WriteLine((int*)address == back);
		Console.WriteLine(opaque != null);
		int* nothing = null;
		Console.WriteLine(nothing == null);

		return *back + b;
	}
}
