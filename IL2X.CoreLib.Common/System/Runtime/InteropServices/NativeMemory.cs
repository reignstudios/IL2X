using IL2X.Runtime;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Memory of the C heap (il2x_memory.c). Like in .NET the garbage collector does not manage this memory and
	/// does not look into it: it stays allocated until it is freed, and a reference to a managed object that is
	/// only stored there does not keep the object alive.
	///
	/// Like in .NET the blocks are those of the C runtime, so native code that is linked into the program can
	/// release them and allocate them: malloc and free, and on Windows _aligned_malloc and _aligned_free for
	/// aligned blocks. As in .NET, aligned blocks must only be passed to the Aligned methods and other blocks
	/// never.
	///
	/// Deviation from .NET outside of Windows: aligned blocks are ordinary blocks of the C heap with the
	/// aligned address somewhere inside (C89 has no aligned allocation), so they cost up to alignment + 2
	/// pointers of extra memory each, and native code cannot release them with free.
	/// </summary>
	public static unsafe class NativeMemory
	{
		/// <summary>Allocates a block that is not initialized. A block of 0 bytes is a valid block of its own.</summary>
		public static void* Alloc(nuint byteCount)
		{
			void* result = InteropNative.Alloc(byteCount);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return result;
		}

		public static void* Alloc(nuint elementCount, nuint elementSize) => Alloc(ByteCount(elementCount, elementSize));

		/// <summary>Allocates a block that is zeroed.</summary>
		public static void* AllocZeroed(nuint byteCount) => AllocZeroed(byteCount, 1);

		public static void* AllocZeroed(nuint elementCount, nuint elementSize)
		{
			void* result = InteropNative.AllocZeroed(elementCount, elementSize);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return result;
		}

		/// <summary>
		/// Changes the size of a block, which may move; the content is kept up to the smaller of both sizes.
		/// Null is allocated. When there is not enough memory the block stays as it is.
		/// </summary>
		public static void* Realloc(void* ptr, nuint byteCount)
		{
			void* result = InteropNative.Realloc(ptr, byteCount);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return result;
		}

		/// <summary>Releases a block. Null is ignored.</summary>
		public static void Free(void* ptr) => InteropNative.Free(ptr);

		/// <summary>Allocates a block whose address is a multiple of alignment, which must be a power of two.</summary>
		public static void* AlignedAlloc(nuint byteCount, nuint alignment)
		{
			if (!IsPowerOfTwo(alignment)) throw new ArgumentException("The alignment must be a power of two.");

			void* result = InteropNative.AlignedAlloc(byteCount, alignment);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return result;
		}

		/// <summary>Changes the size of an aligned block, which may move. When there is not enough memory the block stays as it is.</summary>
		public static void* AlignedRealloc(void* ptr, nuint byteCount, nuint alignment)
		{
			if (!IsPowerOfTwo(alignment)) throw new ArgumentException("The alignment must be a power of two.");

			void* result = InteropNative.AlignedRealloc(ptr, byteCount, alignment);
			if (result == null) ThrowHelper.ThrowOutOfMemory();
			return result;
		}

		/// <summary>Releases an aligned block. Null is ignored.</summary>
		public static void AlignedFree(void* ptr) => InteropNative.AlignedFree(ptr);

		/// <summary>Zeroes memory.</summary>
		public static void Clear(void* ptr, nuint byteCount)
		{
			if (byteCount != 0) InteropNative.MemorySet(ptr, 0, byteCount);
		}

		/// <summary>Sets every byte to the value.</summary>
		public static void Fill(void* ptr, nuint byteCount, byte value)
		{
			if (byteCount != 0) InteropNative.MemorySet(ptr, value, byteCount);
		}

		/// <summary>Copies bytes; the blocks may overlap.</summary>
		public static void Copy(void* source, void* destination, nuint byteCount)
		{
			if (byteCount != 0) RuntimeNative.MemoryCopy(destination, source, byteCount);
		}

		private static bool IsPowerOfTwo(nuint value) => value != 0 && (value & (value - 1)) == 0;

		/// <summary>The product, or the largest value when it does not fit: no block of that size can be allocated.</summary>
		private static nuint ByteCount(nuint elementCount, nuint elementSize)
		{
			nuint largest = ~(nuint)0;
			return elementSize != 0 && elementCount > largest / elementSize ? largest : elementCount * elementSize;
		}
	}
}
