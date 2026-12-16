using System.Collections.Generic;

namespace System.Runtime.InteropServices.Marshalling
{
	// What StrategyBasedComWrappers and ComObject leave to others, and what they use when a program does not
	// say otherwise.

	/// <summary>How a COM object is held, asked for its interfaces and given up.</summary>
	public unsafe interface IIUnknownStrategy
	{
		/// <summary>Takes the IUnknown of a COM object; what it returns is what the other two methods get.</summary>
		void* CreateInstancePointer(void* unknown);

		int QueryInterface(void* instancePtr, in Guid iid, out void* ppObj);
		int Release(void* instancePtr);
	}

	/// <summary>Remembers the interfaces a COM object was asked for.</summary>
	public unsafe interface IIUnknownCacheStrategy
	{
		/// <summary>An interface of a COM object: its pointer, its table of functions, and the interface with the code that calls it.</summary>
		public readonly struct TableInfo
		{
			public void* ThisPtr { get; init; }
			public void** Table { get; init; }
			public RuntimeTypeHandle ManagedType { get; init; }
		}

		TableInfo ConstructTableInfo(RuntimeTypeHandle handle, IIUnknownDerivedDetails interfaceDetails, void* ptr);
		bool TryGetTableInfo(RuntimeTypeHandle handle, out TableInfo info);
		bool TrySetTableInfo(RuntimeTypeHandle handle, TableInfo info);

		/// <summary>Gives up every interface pointer that is remembered.</summary>
		void Clear(IIUnknownStrategy unknownStrategy);
	}

	/// <summary>Finds what is known of a COM interface or COM class by its type.</summary>
	public interface IIUnknownInterfaceDetailsStrategy
	{
		IIUnknownDerivedDetails? GetIUnknownDerivedDetails(RuntimeTypeHandle type);
		IComExposedDetails? GetComExposedTypeDetails(RuntimeTypeHandle type);
	}

	/// <summary>An interface pointer of a COM object and the table of functions behind it.</summary>
	public readonly unsafe struct VirtualMethodTableInfo
	{
		public VirtualMethodTableInfo(void* thisPointer, void** virtualMethodTable)
		{
			ThisPointer = thisPointer;
			VirtualMethodTable = virtualMethodTable;
		}

		public void* ThisPointer { get; }
		public void** VirtualMethodTable { get; }

		public void Deconstruct(out void* thisPointer, out void** virtualMethodTable)
		{
			thisPointer = ThisPointer;
			virtualMethodTable = VirtualMethodTable;
		}
	}

	/// <summary>An object that stands for a COM object: gives the pointer and the table of functions of an interface.</summary>
	public unsafe interface IUnmanagedVirtualMethodTableProvider
	{
		VirtualMethodTableInfo GetVirtualMethodTableInfoForKey(Type type);
	}

	/// <summary>The COM object is called from whichever thread uses the managed object.</summary>
	internal sealed unsafe class FreeThreadedStrategy : IIUnknownStrategy
	{
		public static readonly IIUnknownStrategy Instance = new FreeThreadedStrategy();

		void* IIUnknownStrategy.CreateInstancePointer(void* unknown)
		{
			Marshal.AddRef((IntPtr)unknown);
			return unknown;
		}

		int IIUnknownStrategy.QueryInterface(void* instancePtr, in Guid iid, out void* ppObj)
		{
			int hr = Marshal.QueryInterface((IntPtr)instancePtr, in iid, out IntPtr found);
			ppObj = hr < 0 ? null : (void*)found;
			return hr;
		}

		int IIUnknownStrategy.Release(void* instancePtr) => Marshal.Release((IntPtr)instancePtr);
	}

	/// <summary>Remembers every interface, by its type.</summary>
	internal sealed unsafe class DefaultCaching : IIUnknownCacheStrategy
	{
		// by the value of the handle of the interface
		private readonly Dictionary<IntPtr, IIUnknownCacheStrategy.TableInfo> _cache = new Dictionary<IntPtr, IIUnknownCacheStrategy.TableInfo>();

		IIUnknownCacheStrategy.TableInfo IIUnknownCacheStrategy.ConstructTableInfo(RuntimeTypeHandle handle, IIUnknownDerivedDetails interfaceDetails, void* ptr)
		{
			return new IIUnknownCacheStrategy.TableInfo
			{
				ThisPtr = ptr,
				Table = *(void***)ptr,
				ManagedType = interfaceDetails.Implementation.TypeHandle
			};
		}

		bool IIUnknownCacheStrategy.TryGetTableInfo(RuntimeTypeHandle handle, out IIUnknownCacheStrategy.TableInfo info)
		{
			lock (_cache) return _cache.TryGetValue(handle.Value, out info);
		}

		bool IIUnknownCacheStrategy.TrySetTableInfo(RuntimeTypeHandle handle, IIUnknownCacheStrategy.TableInfo info)
		{
			lock (_cache) return _cache.TryAdd(handle.Value, info);
		}

		void IIUnknownCacheStrategy.Clear(IIUnknownStrategy unknownStrategy)
		{
			IIUnknownCacheStrategy.TableInfo[] remembered;
			lock (_cache)
			{
				remembered = new IIUnknownCacheStrategy.TableInfo[_cache.Count];
				_cache.Values.CopyTo(remembered, 0);
				_cache.Clear();
			}

			// outside of the lock: Release runs code of the COM object
			foreach (IIUnknownCacheStrategy.TableInfo info in remembered) unknownStrategy.Release(info.ThisPtr);
		}
	}

	/// <summary>What the SDK wrote for the type.</summary>
	internal sealed class DefaultIUnknownInterfaceDetailsStrategy : IIUnknownInterfaceDetailsStrategy
	{
		public static readonly IIUnknownInterfaceDetailsStrategy Instance = new DefaultIUnknownInterfaceDetailsStrategy();

		public IIUnknownDerivedDetails? GetIUnknownDerivedDetails(RuntimeTypeHandle type) => IIUnknownDerivedDetails.GetFromAttribute(type);
		public IComExposedDetails? GetComExposedTypeDetails(RuntimeTypeHandle type) => IComExposedDetails.GetFromAttribute(type);
	}
}
