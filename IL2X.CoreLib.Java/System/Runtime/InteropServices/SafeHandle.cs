using System.Threading;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Owner of a handle of the operating system: counts who uses the handle and releases it when the last
	/// user is gone after the handle has been closed.
	///
	/// A handle that is neither disposed nor closed is released by the finalizer, some time after the
	/// garbage collector has found the object unused; a handle of an object that is still there when the
	/// program ends is left to the operating system, as in .NET.
	///
	/// Deviation from .NET: the class does not derive from CriticalFinalizerObject.
	/// </summary>
	public abstract class SafeHandle : IDisposable
	{
		// the state: bit 0 closed, bit 1 disposed, the number of users in the bits above (the owner counts as one)
		private const int StateClosed = 1;
		private const int StateDisposed = 2;
		private const int StateCountOne = 4;
		private const int StateCountMask = ~(StateClosed | StateDisposed);

		/// <summary>The handle. Derived classes set it; nothing else may change it.</summary>
		protected IntPtr handle;

		private int _state;
		private readonly bool _ownsHandle;

		protected SafeHandle(IntPtr invalidHandleValue, bool ownsHandle)
		{
			handle = invalidHandleValue;
			_state = StateCountOne;
			_ownsHandle = ownsHandle;

			// there is nothing to release
			if (!ownsHandle) GC.SuppressFinalize(this);
		}

		~SafeHandle()
		{
			// an object whose constructor never ran (a field initializer of a derived class threw) owns nothing
			if (_state != 0) Dispose(false);
		}

		/// <summary>Whether the handle is a value that stands for "no handle".</summary>
		public abstract bool IsInvalid { get; }

		/// <summary>Releases the handle. Called once, and only for a valid handle the object owns.</summary>
		protected abstract bool ReleaseHandle();

		public bool IsClosed => (Volatile(ref _state) & StateClosed) == StateClosed;

		protected void SetHandle(IntPtr handle) => this.handle = handle;

		/// <summary>Sets the handle of an object that was created to receive one from native code (Marshal.InitHandle).</summary>
		internal void InitHandle(IntPtr handle) => this.handle = handle;

		/// <summary>The handle, which may be released by someone else at any time unless <see cref="DangerousAddRef"/> was called.</summary>
		public IntPtr DangerousGetHandle() => handle;

		public void Close() => Dispose();

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing) => InternalRelease(true);

		/// <summary>Marks the handle as closed without releasing it.</summary>
		public void SetHandleAsInvalid()
		{
			int state;
			do
			{
				state = _state;
			}
			while (Interlocked.CompareExchange(ref _state, state | StateClosed, state) != state);
			GC.SuppressFinalize(this);
		}

		/// <summary>Keeps the handle from being released until <see cref="DangerousRelease"/> is called.</summary>
		public void DangerousAddRef(ref bool success)
		{
			int state;
			do
			{
				state = _state;
				if ((state & StateClosed) != 0) throw new ObjectDisposedException("SafeHandle", "Safe handle has been closed.");
			}
			while (Interlocked.CompareExchange(ref _state, state + StateCountOne, state) != state);
			success = true;
		}

		public void DangerousRelease() => InternalRelease(false);

		private void InternalRelease(bool disposeOperation)
		{
			bool performRelease;
			int state;
			int newState;
			do
			{
				state = _state;

				// the owner gives up its use only once
				if (disposeOperation && (state & StateDisposed) != 0) return;
				if ((state & StateCountMask) == 0) throw new ObjectDisposedException("SafeHandle", "Safe handle has been closed.");

				// the handle is released by the last user, unless it was marked as closed before
				performRelease = (state & (StateCountMask | StateClosed)) == StateCountOne && _ownsHandle && !IsInvalid;

				newState = state - StateCountOne;
				if ((state & StateCountMask) == StateCountOne) newState |= StateClosed;
				if (disposeOperation) newState |= StateDisposed;
			}
			while (Interlocked.CompareExchange(ref _state, newState, state) != state);

			if (performRelease) ReleaseHandle();
		}

		private static int Volatile(ref int location) => Interlocked.CompareExchange(ref location, 0, 0);
	}
}
