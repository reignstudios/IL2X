using System.Threading;

namespace System.Runtime.InteropServices.Marshalling
{
	/// <summary>
	/// The managed object that stands for a COM object of native code, as in .NET; what
	/// <see cref="StrategyBasedComWrappers"/> makes. It has no interface of its own. When it is cast to a COM
	/// interface it asks the COM object for that interface (QueryInterface) and names the interface with the
	/// code that calls the COM object, which the .NET SDK wrote (<see cref="IDynamicInterfaceCastable"/>).
	/// It gives the COM object up when the collector frees it, or in <see cref="FinalRelease"/>.
	/// </summary>
	public sealed unsafe class ComObject : IDynamicInterfaceCastable, IUnmanagedVirtualMethodTableProvider
	{
		private readonly void* _instancePointer;
		private volatile bool _released;

		internal ComObject(IIUnknownInterfaceDetailsStrategy interfaceDetailsStrategy, IIUnknownStrategy iunknownStrategy, IIUnknownCacheStrategy cacheStrategy, void* thisPointer)
		{
			InterfaceDetailsStrategy = interfaceDetailsStrategy;
			IUnknownStrategy = iunknownStrategy;
			CacheStrategy = cacheStrategy;
			_instancePointer = IUnknownStrategy.CreateInstancePointer(thisPointer);
		}

		~ComObject()
		{
			CacheStrategy.Clear(IUnknownStrategy);
			IUnknownStrategy.Release(_instancePointer);
		}

		private IIUnknownInterfaceDetailsStrategy InterfaceDetailsStrategy { get; }
		private IIUnknownStrategy IUnknownStrategy { get; }
		private IIUnknownCacheStrategy CacheStrategy { get; }

		/// <summary>Made with <see cref="CreateObjectFlags.UniqueInstance"/>: no other managed object stands for the COM object through it.</summary>
		internal bool UniqueInstance { get; init; }

		/// <summary>
		/// Gives the COM object up now. Only for an object made with <see cref="CreateObjectFlags.UniqueInstance"/>;
		/// any other one may be in use elsewhere, and the call does nothing. The object cannot be used afterwards.
		/// </summary>
		public void FinalRelease()
		{
			if (UniqueInstance && !Interlocked.Exchange(ref _released, true))
			{
				GC.SuppressFinalize(this);
				CacheStrategy.Clear(IUnknownStrategy);
				IUnknownStrategy.Release(_instancePointer);
			}
		}

		RuntimeTypeHandle IDynamicInterfaceCastable.GetInterfaceImplementation(RuntimeTypeHandle interfaceType)
		{
			if (!LookUpVTableInfo(interfaceType, out IIUnknownCacheStrategy.TableInfo info, out int qiResult))
			{
				Marshal.ThrowExceptionForHR(qiResult);
			}
			return info.ManagedType;
		}

		bool IDynamicInterfaceCastable.IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented)
		{
			if (!LookUpVTableInfo(interfaceType, out _, out int qiResult))
			{
				if (throwIfNotImplemented) Marshal.ThrowExceptionForHR(qiResult);
				return false;
			}
			return true;
		}

		private bool LookUpVTableInfo(RuntimeTypeHandle handle, out IIUnknownCacheStrategy.TableInfo result, out int qiHResult)
		{
			ObjectDisposedException.ThrowIf(_released, this);

			qiHResult = 0;
			if (!CacheStrategy.TryGetTableInfo(handle, out result))
			{
				IIUnknownDerivedDetails? details = InterfaceDetailsStrategy.GetIUnknownDerivedDetails(handle);
				if (details == null) return false;

				int hr = IUnknownStrategy.QueryInterface(_instancePointer, details.Iid, out void* ppv);
				if (hr < 0)
				{
					qiHResult = hr;
					return false;
				}

				result = CacheStrategy.ConstructTableInfo(handle, details, ppv);
				if (!CacheStrategy.TrySetTableInfo(handle, result))
				{
					// another thread was first: its pointer is the one that is remembered
					CacheStrategy.TryGetTableInfo(handle, out result);
					IUnknownStrategy.Release(ppv);
				}
			}
			return true;
		}

		VirtualMethodTableInfo IUnmanagedVirtualMethodTableProvider.GetVirtualMethodTableInfoForKey(Type type)
		{
			if (!LookUpVTableInfo(type.TypeHandle, out IIUnknownCacheStrategy.TableInfo result, out int qiHResult))
			{
				Marshal.ThrowExceptionForHR(qiHResult);
			}
			return new VirtualMethodTableInfo(result.ThisPtr, result.Table);
		}
	}
}
