using System.Runtime.InteropServices;

namespace System.Buffers
{
	/// <summary>What can keep its memory where it is while native code uses the address.</summary>
	public interface IPinnable
	{
		/// <summary>Keeps the memory where it is and returns the address of an element.</summary>
		MemoryHandle Pin(int elementIndex);

		/// <summary>Ends what <see cref="Pin"/> began.</summary>
		void Unpin();
	}

	/// <summary>
	/// The address of memory that was pinned, see <see cref="Memory{T}.Pin"/>. Disposing ends the pinning.
	/// </summary>
	public struct MemoryHandle : IDisposable
	{
		private IPinnable? _pinnable;

		/// <summary>Deviation from .NET: memory has no address on this target, so the handle only knows who pinned it.</summary>
		/// <param name="pinnable">Who pinned the memory; its Unpin is called by <see cref="Dispose"/>.</param>
		public MemoryHandle(IPinnable? pinnable)
		{
			_pinnable = pinnable;
		}

		/// <summary>The constructor of .NET. A program that calls it has unsafe code.</summary>
		[System.CLSCompliant(false)]
		public unsafe MemoryHandle(void* pointer, System.Runtime.InteropServices.GCHandle handle = default, IPinnable? pinnable = default)
		{
			_pinnable = pinnable;
		}

		/// <summary>The address of the memory in .NET. A program that reads it has unsafe code.</summary>
		[System.CLSCompliant(false)]
		public unsafe void* Pointer => throw new PlatformNotSupportedException();

		public void Dispose()
		{
			IPinnable? pinnable = _pinnable;
			if (pinnable != null)
			{
				_pinnable = null;
				pinnable.Unpin();
			}
		}
	}

	/// <summary>
	/// The base class of what hands out <see cref="Memory{T}"/> that is not a part of an array: memory of
	/// native code, of a file that was mapped, of a pool of its own. A class that derives from it says where
	/// the memory is (<see cref="GetSpan"/>) and how it is pinned; <see cref="Memory"/> then is memory like
	/// any other, which asks the manager for the span whenever it is used.
	/// </summary>
	public abstract class MemoryManager<T> : IMemoryOwner<T>, IPinnable
	{
		/// <summary>All of the memory of the manager.</summary>
		public virtual Memory<T> Memory => new Memory<T>(this, GetSpan().Length);

		/// <summary>Where the memory is at the moment.</summary>
		public abstract Span<T> GetSpan();

		/// <summary>Keeps the memory where it is and returns the address of an element.</summary>
		public abstract MemoryHandle Pin(int elementIndex = 0);

		/// <summary>Ends what <see cref="Pin"/> began.</summary>
		public abstract void Unpin();

		/// <summary>The first elements of the memory of the manager.</summary>
		protected Memory<T> CreateMemory(int length) => new Memory<T>(this, length);

		/// <summary>A part of the memory of the manager.</summary>
		protected Memory<T> CreateMemory(int start, int length) => new Memory<T>(this, start, length);

		/// <summary>The array the memory is a part of, for a manager whose memory is one. False unless a class says otherwise.</summary>
		protected internal virtual bool TryGetArray(out ArraySegment<T> segment)
		{
			segment = default;
			return false;
		}

		void IDisposable.Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected abstract void Dispose(bool disposing);
	}
}
