using System.Runtime.CompilerServices;

namespace System.Runtime.InteropServices.Marshalling
{
	// The marshallers of arrays and spans the code of a [LibraryImport] method calls. Their members are those
	// of .NET, since a program that was compiled against .NET names them one by one.
	//
	// Elements that are the same in native code (int, a struct of numbers) are not copied: the generated code
	// pins the array or span (GetPinnableReference) and passes the address of its first element. Other
	// elements (bool, string, ...) are converted one by one into native memory, which is a buffer of the
	// caller's stack when the elements fit there.

	internal static unsafe class NativeElements
	{
		/// <summary>Native memory for a number of elements, at least one byte. Marshal.FreeCoTaskMem releases it.</summary>
		internal static void* Allocate(int elementSize, int count)
		{
			int byteCount = checked(elementSize * count);
			return (void*)Marshal.AllocCoTaskMem(byteCount > 1 ? byteCount : 1);
		}

		/// <summary>The same from the memory NativeMemory.Free releases.</summary>
		internal static void* AllocateTemporary(int elementSize, int count)
		{
			int byteCount = checked(elementSize * count);
			return NativeMemory.Alloc((nuint)(byteCount > 1 ? byteCount : 1));
		}
	}

	/// <summary>Arrays as a pointer to their elements.</summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder[]), MarshalMode.Default, typeof(ArrayMarshaller<,>))]
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder[]), MarshalMode.ManagedToUnmanagedIn, typeof(ArrayMarshaller<,>.ManagedToUnmanagedIn))]
	[ContiguousCollectionMarshaller]
	public static unsafe class ArrayMarshaller<T, TUnmanagedElement>
		where TUnmanagedElement : unmanaged
	{
		public static TUnmanagedElement* AllocateContainerForUnmanagedElements(T[]? managed, out int numElements)
		{
			if (managed == null)
			{
				numElements = 0;
				return null;
			}

			numElements = managed.Length;
			return (TUnmanagedElement*)NativeElements.Allocate(sizeof(TUnmanagedElement), numElements);
		}

		public static ReadOnlySpan<T> GetManagedValuesSource(T[]? managed) => managed;

		public static Span<TUnmanagedElement> GetUnmanagedValuesDestination(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return default;
			return new Span<TUnmanagedElement>(unmanaged, numElements);
		}

		public static T[]? AllocateContainerForManagedElements(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return null;
			return new T[numElements];
		}

		public static Span<T> GetManagedValuesDestination(T[]? managed) => managed;

		public static ReadOnlySpan<TUnmanagedElement> GetUnmanagedValuesSource(TUnmanagedElement* unmanagedValue, int numElements)
		{
			if (unmanagedValue == null) return default;
			return new ReadOnlySpan<TUnmanagedElement>(unmanagedValue, numElements);
		}

		public static void Free(TUnmanagedElement* unmanaged) => Marshal.FreeCoTaskMem((IntPtr)unmanaged);

		/// <summary>An array as an argument.</summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The number of elements of the buffer the caller provides: at most 512 bytes.</summary>
			public static int BufferSize => 0x200 / sizeof(TUnmanagedElement);

			private T[]? _managedArray;
			private TUnmanagedElement* _allocatedMemory;
			private Span<TUnmanagedElement> _span;

			public void FromManaged(T[]? array, Span<TUnmanagedElement> buffer)
			{
				_allocatedMemory = null;
				_managedArray = array;
				if (array == null)
				{
					_span = default;
				}
				else if (array.Length <= buffer.Length)
				{
					_span = buffer.Slice(0, array.Length);
				}
				else
				{
					_allocatedMemory = (TUnmanagedElement*)NativeElements.AllocateTemporary(sizeof(TUnmanagedElement), array.Length);
					_span = new Span<TUnmanagedElement>(_allocatedMemory, array.Length);
				}
			}

			public ReadOnlySpan<T> GetManagedValuesSource() => _managedArray;

			public Span<TUnmanagedElement> GetUnmanagedValuesDestination() => _span;

			public ref TUnmanagedElement GetPinnableReference() => ref MemoryMarshal.GetReference(_span);

			/// <summary>The native elements, which lie in pinned memory of the caller or in native memory.</summary>
			public TUnmanagedElement* ToUnmanaged() => (TUnmanagedElement*)Unsafe.AsPointer(ref GetPinnableReference());

			public void Free() => NativeMemory.Free(_allocatedMemory);

			/// <summary>The first element of the array, to pin it and pass it without a copy; a null reference for null.</summary>
			public static ref T GetPinnableReference(T[]? array)
			{
				if (array == null) return ref Unsafe.NullRef<T>();
				return ref MemoryMarshal.GetArrayDataReference(array);
			}
		}
	}

	/// <summary>Arrays of pointers as a pointer to their elements.</summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder*[]), MarshalMode.Default, typeof(PointerArrayMarshaller<,>))]
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder*[]), MarshalMode.ManagedToUnmanagedIn, typeof(PointerArrayMarshaller<,>.ManagedToUnmanagedIn))]
	[ContiguousCollectionMarshaller]
	public static unsafe class PointerArrayMarshaller<T, TUnmanagedElement>
		where T : unmanaged
		where TUnmanagedElement : unmanaged
	{
		public static TUnmanagedElement* AllocateContainerForUnmanagedElements(T*[]? managed, out int numElements)
		{
			if (managed == null)
			{
				numElements = 0;
				return null;
			}

			numElements = managed.Length;
			return (TUnmanagedElement*)NativeElements.Allocate(sizeof(TUnmanagedElement), numElements);
		}

		public static ReadOnlySpan<IntPtr> GetManagedValuesSource(T*[]? managed) => Unsafe.As<IntPtr[]>(managed);

		public static Span<TUnmanagedElement> GetUnmanagedValuesDestination(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return default;
			return new Span<TUnmanagedElement>(unmanaged, numElements);
		}

		public static T*[]? AllocateContainerForManagedElements(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return null;
			return new T*[numElements];
		}

		public static Span<IntPtr> GetManagedValuesDestination(T*[]? managed) => Unsafe.As<IntPtr[]>(managed);

		public static ReadOnlySpan<TUnmanagedElement> GetUnmanagedValuesSource(TUnmanagedElement* unmanagedValue, int numElements)
		{
			if (unmanagedValue == null) return default;
			return new ReadOnlySpan<TUnmanagedElement>(unmanagedValue, numElements);
		}

		public static void Free(TUnmanagedElement* unmanaged) => Marshal.FreeCoTaskMem((IntPtr)unmanaged);

		/// <summary>An array of pointers as an argument.</summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The number of elements of the buffer the caller provides: at most 512 bytes.</summary>
			public static int BufferSize => 0x200 / sizeof(TUnmanagedElement);

			private T*[]? _managedArray;
			private TUnmanagedElement* _allocatedMemory;
			private Span<TUnmanagedElement> _span;

			public void FromManaged(T*[]? array, Span<TUnmanagedElement> buffer)
			{
				_allocatedMemory = null;
				_managedArray = array;
				if (array == null)
				{
					_span = default;
				}
				else if (array.Length <= buffer.Length)
				{
					_span = buffer.Slice(0, array.Length);
				}
				else
				{
					_allocatedMemory = (TUnmanagedElement*)NativeElements.AllocateTemporary(sizeof(TUnmanagedElement), array.Length);
					_span = new Span<TUnmanagedElement>(_allocatedMemory, array.Length);
				}
			}

			public ReadOnlySpan<IntPtr> GetManagedValuesSource() => Unsafe.As<IntPtr[]>(_managedArray);

			public Span<TUnmanagedElement> GetUnmanagedValuesDestination() => _span;

			public ref TUnmanagedElement GetPinnableReference() => ref MemoryMarshal.GetReference(_span);

			/// <summary>The native elements, which lie in pinned memory of the caller or in native memory.</summary>
			public TUnmanagedElement* ToUnmanaged() => (TUnmanagedElement*)Unsafe.AsPointer(ref GetPinnableReference());

			public void Free() => NativeMemory.Free(_allocatedMemory);

			/// <summary>The first element of the array as bytes, to pin it and pass it without a copy; a null reference for null.</summary>
			public static ref byte GetPinnableReference(T*[]? array)
			{
				if (array == null) return ref Unsafe.NullRef<byte>();
				return ref MemoryMarshal.GetArrayDataReference((Array)array);
			}
		}
	}

	/// <summary>Spans as a pointer to their elements. A span over nothing (default) is a null pointer.</summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(Span<>), MarshalMode.Default, typeof(SpanMarshaller<,>))]
	[CustomMarshaller(typeof(Span<>), MarshalMode.ManagedToUnmanagedIn, typeof(SpanMarshaller<,>.ManagedToUnmanagedIn))]
	[ContiguousCollectionMarshaller]
	public static unsafe class SpanMarshaller<T, TUnmanagedElement>
		where TUnmanagedElement : unmanaged
	{
		public static TUnmanagedElement* AllocateContainerForUnmanagedElements(Span<T> managed, out int numElements)
		{
			if (Unsafe.IsNullRef(ref MemoryMarshal.GetReference(managed)))
			{
				numElements = 0;
				return null;
			}

			numElements = managed.Length;
			return (TUnmanagedElement*)NativeElements.Allocate(sizeof(TUnmanagedElement), numElements);
		}

		public static ReadOnlySpan<T> GetManagedValuesSource(Span<T> managed) => managed;

		public static Span<TUnmanagedElement> GetUnmanagedValuesDestination(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return default;
			return new Span<TUnmanagedElement>(unmanaged, numElements);
		}

		public static Span<T> AllocateContainerForManagedElements(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return default;
			return new T[numElements];
		}

		public static Span<T> GetManagedValuesDestination(Span<T> managed) => managed;

		public static ReadOnlySpan<TUnmanagedElement> GetUnmanagedValuesSource(TUnmanagedElement* unmanaged, int numElements)
		{
			if (unmanaged == null) return default;
			return new ReadOnlySpan<TUnmanagedElement>(unmanaged, numElements);
		}

		public static void Free(TUnmanagedElement* unmanaged) => Marshal.FreeCoTaskMem((IntPtr)unmanaged);

		/// <summary>A span as an argument.</summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The number of elements of the buffer the caller provides: at most 512 bytes.</summary>
			public static int BufferSize => 0x200 / sizeof(TUnmanagedElement);

			private Span<T> _managedArray;
			private TUnmanagedElement* _allocatedMemory;
			private Span<TUnmanagedElement> _span;

			public void FromManaged(Span<T> managed, Span<TUnmanagedElement> buffer)
			{
				_allocatedMemory = null;
				if (Unsafe.IsNullRef(ref MemoryMarshal.GetReference(managed)))
				{
					_managedArray = default;
					_span = default;
					return;
				}

				_managedArray = managed;
				if (managed.Length <= buffer.Length)
				{
					_span = buffer.Slice(0, managed.Length);
				}
				else
				{
					_allocatedMemory = (TUnmanagedElement*)NativeElements.AllocateTemporary(sizeof(TUnmanagedElement), managed.Length);
					_span = new Span<TUnmanagedElement>(_allocatedMemory, managed.Length);
				}
			}

			public ReadOnlySpan<T> GetManagedValuesSource() => _managedArray;

			public Span<TUnmanagedElement> GetUnmanagedValuesDestination() => _span;

			public ref TUnmanagedElement GetPinnableReference() => ref MemoryMarshal.GetReference(_span);

			/// <summary>The native elements, which lie in pinned memory of the caller or in native memory.</summary>
			public TUnmanagedElement* ToUnmanaged() => (TUnmanagedElement*)Unsafe.AsPointer(ref GetPinnableReference());

			public void Free() => NativeMemory.Free(_allocatedMemory);

			/// <summary>The first element of the span, to pin it and pass it without a copy.</summary>
			public static ref T GetPinnableReference(Span<T> managed) => ref MemoryMarshal.GetReference(managed);
		}
	}

	/// <summary>Read-only spans as a pointer to their elements. A span over nothing (default) is a null pointer.</summary>
	[CLSCompliant(false)]
	[CustomMarshaller(typeof(ReadOnlySpan<>), MarshalMode.ManagedToUnmanagedIn, typeof(ReadOnlySpanMarshaller<,>.ManagedToUnmanagedIn))]
	[CustomMarshaller(typeof(ReadOnlySpan<>), MarshalMode.ManagedToUnmanagedOut, typeof(ReadOnlySpanMarshaller<,>.ManagedToUnmanagedOut))]
	[CustomMarshaller(typeof(ReadOnlySpan<>), MarshalMode.UnmanagedToManagedOut, typeof(ReadOnlySpanMarshaller<,>.UnmanagedToManagedOut))]
	[ContiguousCollectionMarshaller]
	public static unsafe class ReadOnlySpanMarshaller<T, TUnmanagedElement>
		where TUnmanagedElement : unmanaged
	{
		/// <summary>A span native code receives as the result of a managed function it calls.</summary>
		public static class UnmanagedToManagedOut
		{
			public static TUnmanagedElement* AllocateContainerForUnmanagedElements(ReadOnlySpan<T> managed, out int numElements)
			{
				if (Unsafe.IsNullRef(ref MemoryMarshal.GetReference(managed)))
				{
					numElements = 0;
					return null;
				}

				numElements = managed.Length;
				return (TUnmanagedElement*)NativeElements.Allocate(sizeof(TUnmanagedElement), numElements);
			}

			public static ReadOnlySpan<T> GetManagedValuesSource(ReadOnlySpan<T> managed) => managed;

			public static Span<TUnmanagedElement> GetUnmanagedValuesDestination(TUnmanagedElement* unmanaged, int numElements)
			{
				if (unmanaged == null) return default;
				return new Span<TUnmanagedElement>(unmanaged, numElements);
			}
		}

		/// <summary>A span as an argument.</summary>
		public ref struct ManagedToUnmanagedIn
		{
			/// <summary>The number of elements of the buffer the caller provides: at most 512 bytes.</summary>
			public static int BufferSize => 0x200 / sizeof(TUnmanagedElement);

			private ReadOnlySpan<T> _managedArray;
			private TUnmanagedElement* _allocatedMemory;
			private Span<TUnmanagedElement> _span;

			public void FromManaged(ReadOnlySpan<T> managed, Span<TUnmanagedElement> buffer)
			{
				_allocatedMemory = null;
				if (Unsafe.IsNullRef(ref MemoryMarshal.GetReference(managed)))
				{
					_managedArray = default;
					_span = default;
					return;
				}

				_managedArray = managed;
				if (managed.Length <= buffer.Length)
				{
					_span = buffer.Slice(0, managed.Length);
				}
				else
				{
					_allocatedMemory = (TUnmanagedElement*)NativeElements.AllocateTemporary(sizeof(TUnmanagedElement), managed.Length);
					_span = new Span<TUnmanagedElement>(_allocatedMemory, managed.Length);
				}
			}

			public ReadOnlySpan<T> GetManagedValuesSource() => _managedArray;

			public Span<TUnmanagedElement> GetUnmanagedValuesDestination() => _span;

			public ref TUnmanagedElement GetPinnableReference() => ref MemoryMarshal.GetReference(_span);

			/// <summary>The native elements, which lie in pinned memory of the caller or in native memory.</summary>
			public TUnmanagedElement* ToUnmanaged() => (TUnmanagedElement*)Unsafe.AsPointer(ref GetPinnableReference());

			public void Free() => NativeMemory.Free(_allocatedMemory);

			/// <summary>The first element of the span, to pin it and pass it without a copy.</summary>
			public static ref T GetPinnableReference(ReadOnlySpan<T> managed) => ref MemoryMarshal.GetReference(managed);
		}

		/// <summary>A span native code returns: its elements are copied into a new array and the native memory is released.</summary>
		public struct ManagedToUnmanagedOut
		{
			private TUnmanagedElement* _unmanagedArray;
			private T[]? _managedValues;

			public void FromUnmanaged(TUnmanagedElement* unmanaged) => _unmanagedArray = unmanaged;

			public ReadOnlySpan<T> ToManaged() => new ReadOnlySpan<T>(_managedValues!);

			public ReadOnlySpan<TUnmanagedElement> GetUnmanagedValuesSource(int numElements)
			{
				if (_unmanagedArray == null) return default;
				return new ReadOnlySpan<TUnmanagedElement>(_unmanagedArray, numElements);
			}

			public Span<T> GetManagedValuesDestination(int numElements)
			{
				_managedValues = new T[numElements];
				return _managedValues;
			}

			public void Free() => Marshal.FreeCoTaskMem((IntPtr)_unmanagedArray);
		}
	}
}
