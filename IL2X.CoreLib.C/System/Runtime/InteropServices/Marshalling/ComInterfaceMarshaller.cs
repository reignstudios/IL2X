namespace System.Runtime.InteropServices.Marshalling
{
	// What the COM code of the .NET SDK uses for a parameter or result that is a COM interface, as in .NET.
	// Both go through the StrategyBasedComWrappers of the generated code, with the default strategies.

	/// <summary>
	/// A COM interface as its pointer. A managed object is handed out as a COM object with the interfaces the
	/// SDK wrote for its class, and the pointer is the one of the interface T; an object that stands for a COM
	/// object is handed out as that COM object. A pointer becomes the managed object behind it when it is one
	/// of this program, and else the object that stands for the COM object.
	/// </summary>
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder), MarshalMode.Default, typeof(ComInterfaceMarshaller<>))]
	public static unsafe class ComInterfaceMarshaller<T>
	{
		// the id of T, when the SDK wrote code for it
		private static readonly Guid? TargetInterfaceIID = StrategyBasedComWrappers.DefaultIUnknownInterfaceDetailsStrategy.GetIUnknownDerivedDetails(typeof(T).TypeHandle)?.Iid;

		public static void* ConvertToUnmanaged(T? managed)
		{
			if (managed == null) return null;

			if (!ComWrappers.TryGetComInstance(managed, out IntPtr unknown))
			{
				unknown = StrategyBasedComWrappers.DefaultMarshallingInstance.GetOrCreateComInterfaceForObject(managed, CreateComInterfaceFlags.None);
			}
			return CastIUnknownToInterfaceType(unknown);
		}

		public static T? ConvertToManaged(void* unmanaged)
		{
			if (unmanaged == null) return default;
			return (T)StrategyBasedComWrappers.DefaultMarshallingInstance.GetOrCreateObjectForComInstance((IntPtr)unmanaged, CreateObjectFlags.Unwrap);
		}

		public static void Free(void* unmanaged)
		{
			if (unmanaged != null) Marshal.Release((IntPtr)unmanaged);
		}

		/// <summary>The pointer of the interface T of a COM object, for its IUnknown; the reference goes over to it.</summary>
		internal static void* CastIUnknownToInterfaceType(IntPtr unknown)
		{
			if (TargetInterfaceIID is not Guid iid) return (void*)unknown;

			if (Marshal.QueryInterface(unknown, in iid, out IntPtr interfacePointer) != 0)
			{
				Marshal.Release(unknown);
				throw new InvalidCastException("Unable to cast the provided managed object to a COM interface with ID '" + iid.ToString("B") + "'");
			}
			Marshal.Release(unknown);
			return (void*)interfacePointer;
		}
	}

	/// <summary>
	/// Like <see cref="ComInterfaceMarshaller{T}"/>, but a pointer always becomes a new managed object that
	/// no other code has (<see cref="CreateObjectFlags.UniqueInstance"/>), also for a COM object of this program.
	/// </summary>
	[CustomMarshaller(typeof(CustomMarshallerAttribute.GenericPlaceholder), MarshalMode.Default, typeof(UniqueComInterfaceMarshaller<>))]
	public static unsafe class UniqueComInterfaceMarshaller<T>
	{
		public static void* ConvertToUnmanaged(T? managed)
		{
			if (managed == null) return null;

			if (!ComWrappers.TryGetComInstance(managed, out IntPtr unknown))
			{
				unknown = StrategyBasedComWrappers.DefaultMarshallingInstance.GetOrCreateComInterfaceForObject(managed, CreateComInterfaceFlags.None);
			}
			return ComInterfaceMarshaller<T>.CastIUnknownToInterfaceType(unknown);
		}

		public static T? ConvertToManaged(void* unmanaged)
		{
			if (unmanaged == null) return default;
			return (T)StrategyBasedComWrappers.DefaultMarshallingInstance.GetOrCreateObjectForComInstance((IntPtr)unmanaged, CreateObjectFlags.UniqueInstance);
		}

		public static void Free(void* unmanaged)
		{
			if (unmanaged != null) Marshal.Release((IntPtr)unmanaged);
		}
	}
}
