namespace System.Runtime.InteropServices.Marshalling
{
	/// <summary>
	/// SafeHandle objects as the handle they hold, for the code of a [LibraryImport] method. The members are
	/// those of .NET. A handle that comes back from native code (a result, an out or ref argument) is put into
	/// a new object of the handle type, which needs a constructor without parameters.
	/// </summary>
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder), MarshalMode.ManagedToUnmanagedIn, typeof(SafeHandleMarshaller<>.ManagedToUnmanagedIn))]
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder), MarshalMode.ManagedToUnmanagedRef, typeof(SafeHandleMarshaller<>.ManagedToUnmanagedRef))]
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder), MarshalMode.ManagedToUnmanagedOut, typeof(SafeHandleMarshaller<>.ManagedToUnmanagedOut))]
	public static class SafeHandleMarshaller<T> where T : SafeHandle
	{
		/// <summary>A handle as an argument: it cannot be released while the call runs.</summary>
		public struct ManagedToUnmanagedIn
		{
			private bool _addRefd;
			private T? _handle;

			public void FromManaged(T handle)
			{
				_handle = handle;
				handle.DangerousAddRef(ref _addRefd);
			}

			public IntPtr ToUnmanaged() => _handle!.DangerousGetHandle();

			public void Free()
			{
				if (_addRefd) _handle!.DangerousRelease();
			}
		}

		/// <summary>A handle native code may replace: the object stays the same when the value does.</summary>
		public struct ManagedToUnmanagedRef
		{
			private bool _addRefd;
			private bool _callInvoked;
			private T? _handle;
			private IntPtr _originalHandleValue;
			private T _newHandle;
			private T? _handleToReturn;

			public ManagedToUnmanagedRef()
			{
				_addRefd = false;
				_callInvoked = false;
				_handle = null;
				_originalHandleValue = 0;
				_handleToReturn = null;
				// created before the call, so that nothing can fail between the call and taking over the handle
				_newHandle = Activator.CreateInstance<T>()!;
			}

			public void FromManaged(T handle)
			{
				_handle = handle;
				handle.DangerousAddRef(ref _addRefd);
				_originalHandleValue = handle.DangerousGetHandle();
			}

			public IntPtr ToUnmanaged() => _originalHandleValue;

			public void FromUnmanaged(IntPtr value)
			{
				if (value == _originalHandleValue)
				{
					_handleToReturn = _handle;
				}
				else
				{
					Marshal.InitHandle(_newHandle, value);
					_handleToReturn = _newHandle;
				}
			}

			public void OnInvoked() => _callInvoked = true;

			public T ToManagedFinally() => _handleToReturn!;

			public void Free()
			{
				if (_addRefd) _handle!.DangerousRelease();

				// the call never happened: the new object holds nothing
				if (!_callInvoked) _newHandle.Dispose();
			}
		}

		/// <summary>A handle native code returns.</summary>
		public struct ManagedToUnmanagedOut
		{
			private bool _initialized;
			private T _newHandle;

			public ManagedToUnmanagedOut()
			{
				_initialized = false;
				// created before the call, so that nothing can fail between the call and taking over the handle
				_newHandle = Activator.CreateInstance<T>()!;
			}

			public void FromUnmanaged(IntPtr value)
			{
				_initialized = true;
				Marshal.InitHandle(_newHandle, value);
			}

			public T ToManaged() => _newHandle;

			public void Free()
			{
				// no handle was taken over: the new object holds nothing
				if (!_initialized) _newHandle!.Dispose();
			}
		}
	}
}
