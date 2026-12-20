using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading;

namespace System.Runtime.InteropServices
{
	[Flags]
	public enum CreateComInterfaceFlags
	{
		None = 0,

		/// <summary>The interfaces of <see cref="ComWrappers.ComputeVtables"/> have IUnknown among them; none is added.</summary>
		CallerDefinedIUnknown = 1,

		/// <summary>Accepted and ignored: reference tracking (WinUI) is not supported.</summary>
		TrackerSupport = 2,
	}

	[Flags]
	public enum CreateObjectFlags
	{
		None = 0,

		/// <summary>Accepted and ignored: reference tracking (WinUI) is not supported.</summary>
		TrackerObject = 1,

		/// <summary>A managed object of its own for this call; it is not found again for the same COM object.</summary>
		UniqueInstance = 2,

		/// <summary>Not supported.</summary>
		Aggregation = 4,

		/// <summary>A COM object that the same ComWrappers made for a managed object gives that managed object.</summary>
		Unwrap = 8,
	}

	[Flags]
	public enum CreatedWrapperFlags
	{
		None = 0,

		/// <summary>Accepted and ignored: reference tracking (WinUI) is not supported.</summary>
		TrackerObject = 1,

		/// <summary>What CreateObject returned does not stand for the COM object; it is not remembered for it.</summary>
		NonWrapping = 2,
	}

	/// <summary>
	/// COM objects for managed objects and managed objects for COM objects, as in .NET; the class the COM code
	/// that the .NET SDK generates is built on. A derived class says which interfaces a managed object has for
	/// native code (<see cref="ComputeVtables"/>) and makes the managed object that stands for a COM object
	/// (<see cref="CreateObject(IntPtr, CreateObjectFlags)"/>).
	///
	/// <para>
	/// A COM object for a managed object is a block of native memory: a header, and for each interface a
	/// pointer to its table of functions followed by a pointer back to the header. The address of such a pair
	/// is the interface pointer native code holds. The managed object lives at least as long as native code
	/// holds a reference; the block lives as long as the managed object.
	/// </para>
	///
	/// <para>
	/// Deviations from .NET: reference tracking (<see cref="CreateComInterfaceFlags.TrackerSupport"/>,
	/// <see cref="CreateObjectFlags.TrackerObject"/>, <see cref="RegisterForTrackerSupport"/>) is accepted and
	/// does nothing, COM aggregation (<see cref="CreateObjectFlags.Aggregation"/>) throws
	/// <see cref="NotSupportedException"/>, and a COM object for a managed object is only recognized as one
	/// (<see cref="TryGetObject"/>, <see cref="CreateObjectFlags.Unwrap"/>) when its QueryInterface is the
	/// one of <see cref="GetIUnknownImpl"/>.
	/// </para>
	/// </summary>
	public abstract unsafe class ComWrappers
	{
		/// <summary>An interface of a managed object for native code: its id and its table of functions.</summary>
		public struct ComInterfaceEntry
		{
			public Guid IID;
			public IntPtr Vtable;
		}

		/// <summary>What an interface pointer of a COM object for a managed object points at.</summary>
		public struct ComInterfaceDispatch
		{
			public IntPtr Vtable;

			/// <summary>The managed object of an interface pointer, for the functions of a table that native code calls.</summary>
			public static T GetInstance<T>(ComInterfaceDispatch* dispatchPtr) where T : class
			{
				return Unsafe.As<T>(Instance(((Dispatch*)dispatchPtr)->Wrapper));
			}
		}

		/// <summary>The memory behind an interface pointer: <see cref="ComInterfaceDispatch"/> and where it belongs.</summary>
		private struct Dispatch
		{
			public IntPtr Vtable;
			public Wrapper* Wrapper;
		}

		/// <summary>The header of a COM object for a managed object; its <see cref="Dispatch"/> entries follow it.</summary>
		private struct Wrapper
		{
			/// <summary>Weak handle of the <see cref="WrapperHolder"/>, for as long as the block exists.</summary>
			public IntPtr Holder;

			/// <summary>Handle of the <see cref="WrapperHolder"/> while native code holds references; else zero.</summary>
			public IntPtr Rooted;

			public int References;
			public int UserDefinedCount;
			public ComInterfaceEntry* UserDefined;
			public Dispatch* Dispatches;

			/// <summary>IUnknown is not among the interfaces of the caller; it follows them.</summary>
			public bool HasUnknown;

			/// <summary>The managed object answers QueryInterface itself first (<see cref="ICustomQueryInterface"/>).</summary>
			public bool AsksObject;
		}

		/// <summary>
		/// Owns the native block of a managed object: frees it when the managed object is gone. It is the value
		/// of the managed object in the table of its ComWrappers, and what a reference of native code keeps alive.
		/// </summary>
		private sealed class WrapperHolder
		{
			internal readonly object Instance;
			internal Wrapper* Wrapper;

			internal WrapperHolder(object instance, Wrapper* wrapper)
			{
				Instance = instance;
				Wrapper = wrapper;
				wrapper->Holder = GCHandle.ToIntPtr(GCHandle.Alloc(this, GCHandleType.Weak));
			}

			internal IntPtr Unknown => AsInterface(Wrapper, in s_unknownId);

			~WrapperHolder()
			{
				Destroy();
			}

			internal void Destroy()
			{
				Wrapper* wrapper = Wrapper;
				if (wrapper == null) return;

				Wrapper = null;
				GCHandle.FromIntPtr(wrapper->Holder).Free();
				if (wrapper->Rooted != 0) GCHandle.FromIntPtr(wrapper->Rooted).Free();
				NativeMemory.Free(wrapper);
			}
		}

		/// <summary>
		/// What is known about a managed object that stands for a COM object; the value of that object in
		/// <see cref="s_nativeObjects"/>. Takes the COM object out of the table of its ComWrappers when the
		/// managed object is gone.
		/// </summary>
		private sealed class NativeObject
		{
			internal IntPtr Identity;
			internal IntPtr Inner;
			internal ComWrappers? Owner;
			internal GCHandle Proxy;

			~NativeObject()
			{
				Release();
			}

			internal void Release()
			{
				ComWrappers? owner = Owner;
				if (owner != null)
				{
					Owner = null;
					lock (owner._nativeObjects)
					{
						if (owner._nativeObjects.TryGetValue(Identity, out GCHandle registered) && registered == Proxy) owner._nativeObjects.Remove(Identity);
					}
				}
				if (Proxy.IsAllocated) Proxy.Free();
				if (Inner != 0)
				{
					Marshal.Release(Inner);
					Inner = 0;
				}
			}
		}

		private const int S_OK = 0;
		private const int E_NOINTERFACE = unchecked((int)0x80004002);

		private static readonly Guid s_unknownId = new Guid(0x00000000, 0x0000, 0x0000, 0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46);

		/// <summary>The functions of IUnknown for every COM object made here: QueryInterface, AddRef, Release.</summary>
		private static readonly IntPtr* s_unknownVtable = CreateUnknownVtable();

		/// <summary>Held while a reference count goes from or to zero, where the managed object is rooted or let go.</summary>
		private static readonly object s_countGate = new object();

		/// <summary>The managed objects that stand for COM objects, of every ComWrappers.</summary>
		private static readonly ConditionalWeakTable<object, NativeObject> s_nativeObjects = new ConditionalWeakTable<object, NativeObject>();

		private static ComWrappers? s_trackerInstance;
		private static ComWrappers? s_marshallingInstance;

		/// <summary>The COM objects this ComWrappers made for managed objects.</summary>
		private readonly ConditionalWeakTable<object, WrapperHolder> _wrappers = new ConditionalWeakTable<object, WrapperHolder>();

		/// <summary>The managed objects of this ComWrappers by the IUnknown of their COM object, as weak handles.</summary>
		private readonly Dictionary<IntPtr, GCHandle> _nativeObjects = new Dictionary<IntPtr, GCHandle>();

		protected ComWrappers() { }

		// ---- a managed object for native code ----

		/// <summary>
		/// The IUnknown of the COM object for a managed object, with one reference for the caller. The same
		/// object gives the same COM object for as long as it lives.
		/// </summary>
		public IntPtr GetOrCreateComInterfaceForObject(object instance, CreateComInterfaceFlags flags)
		{
			if (instance == null) throw new ArgumentNullException("instance");

			if (!_wrappers.TryGetValue(instance, out WrapperHolder? holder))
			{
				// made outside the table: ComputeVtables is code of the program
				var created = CreateWrapper(instance, flags);
				holder = _wrappers.GetOrAdd(instance, created);
				if (holder != created)
				{
					GC.SuppressFinalize(created);
					created.Destroy();
				}
			}

			AddRef(holder.Wrapper, holder);
			GC.KeepAlive(holder);
			return holder.Unknown;
		}

		/// <summary>
		/// The interfaces a managed object has for native code; memory that stays where it is for as long as a
		/// COM object made from it exists. Called once per object.
		/// </summary>
		protected abstract ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count);

		private WrapperHolder CreateWrapper(object instance, CreateComInterfaceFlags flags)
		{
			ComInterfaceEntry* userDefined = ComputeVtables(instance, flags, out int count);
			if ((userDefined == null && count != 0) || count < 0) throw new ArgumentException();

			bool hasUnknown = (flags & CreateComInterfaceFlags.CallerDefinedIUnknown) == 0;
			int dispatchCount = count + (hasUnknown ? 1 : 0);
			var wrapper = (Wrapper*)NativeMemory.Alloc((nuint)(sizeof(Wrapper) + dispatchCount * sizeof(Dispatch)));
			var dispatches = (Dispatch*)(wrapper + 1);
			for (int i = 0; i < count; i++)
			{
				dispatches[i].Vtable = userDefined[i].Vtable;
				dispatches[i].Wrapper = wrapper;
			}
			if (hasUnknown)
			{
				dispatches[count].Vtable = (IntPtr)s_unknownVtable;
				dispatches[count].Wrapper = wrapper;
			}

			wrapper->Holder = 0;
			wrapper->Rooted = 0;
			wrapper->References = 0;
			wrapper->UserDefinedCount = count;
			wrapper->UserDefined = userDefined;
			wrapper->Dispatches = dispatches;
			wrapper->HasUnknown = hasUnknown;
			wrapper->AsksObject = instance is ICustomQueryInterface;
			return new WrapperHolder(instance, wrapper);
		}

		private static object? Instance(Wrapper* wrapper)
		{
			return GCHandle.FromIntPtr(wrapper->Holder).Target is WrapperHolder holder ? holder.Instance : null;
		}

		/// <summary>The interface pointer of a COM object for an interface, zero when it has none; no reference is added.</summary>
		private static IntPtr AsInterface(Wrapper* wrapper, in Guid iid)
		{
			if (wrapper->HasUnknown && iid == s_unknownId) return (IntPtr)(wrapper->Dispatches + wrapper->UserDefinedCount);
			return AsUserDefined(wrapper, in iid);
		}

		private static IntPtr AsUserDefined(Wrapper* wrapper, in Guid iid)
		{
			for (int i = 0; i < wrapper->UserDefinedCount; i++)
			{
				if (wrapper->UserDefined[i].IID == iid) return (IntPtr)(wrapper->Dispatches + i);
			}
			return 0;
		}

		/// <summary>
		/// One reference more. The first one roots the managed object, which needs the holder: managed code
		/// has it, and native code that adds a reference to an object it holds none of finds it while the
		/// managed object is still alive.
		/// </summary>
		private static uint AddRef(Wrapper* wrapper, WrapperHolder? holder)
		{
			while (true)
			{
				int count = Volatile.Read(ref wrapper->References);
				if (count == 0) break;
				if (Interlocked.CompareExchange(ref wrapper->References, count + 1, count) == count) return (uint)(count + 1);
			}

			lock (s_countGate)
			{
				if (wrapper->References == 0)
				{
					holder ??= GCHandle.FromIntPtr(wrapper->Holder).Target as WrapperHolder;
					if (holder != null) wrapper->Rooted = GCHandle.ToIntPtr(GCHandle.Alloc(holder));
				}
				return (uint)Interlocked.Increment(ref wrapper->References);
			}
		}

		private static uint Release(Wrapper* wrapper)
		{
			while (true)
			{
				int count = Volatile.Read(ref wrapper->References);
				if (count <= 1) break;
				if (Interlocked.CompareExchange(ref wrapper->References, count - 1, count) == count) return (uint)(count - 1);
			}

			lock (s_countGate)
			{
				int count = Interlocked.Decrement(ref wrapper->References);
				if (count == 0 && wrapper->Rooted != 0)
				{
					// From here on the managed object lives as long as managed code refers to it, and this memory
					// goes with it: once the handle is freed nothing reads or writes the memory any more.
					IntPtr rooted = wrapper->Rooted;
					wrapper->Rooted = 0;
					GCHandle.FromIntPtr(rooted).Free();
				}
				return (uint)count;
			}
		}

		private static int QueryInterface(Wrapper* wrapper, in Guid iid, out IntPtr result)
		{
			result = wrapper->HasUnknown && iid == s_unknownId ? (IntPtr)(wrapper->Dispatches + wrapper->UserDefinedCount) : 0;
			if (result == 0)
			{
				if (wrapper->AsksObject && Instance(wrapper) is ICustomQueryInterface custom)
				{
					Guid asked = iid;
					switch (custom.GetInterface(ref asked, out result))
					{
						// the pointer and its reference are the business of the object
						case CustomQueryInterfaceResult.Handled: return S_OK;
						case CustomQueryInterfaceResult.Failed:
							result = 0;
							return E_NOINTERFACE;
					}
				}

				result = AsUserDefined(wrapper, in iid);
				if (result == 0) return E_NOINTERFACE;
			}

			AddRef(wrapper, null);
			return S_OK;
		}

		[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
		private static int UnknownQueryInterface(IntPtr self, Guid* iid, IntPtr* result)
		{
			return QueryInterface(((Dispatch*)self)->Wrapper, in *iid, out *result);
		}

		[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
		private static uint UnknownAddRef(IntPtr self)
		{
			return AddRef(((Dispatch*)self)->Wrapper, null);
		}

		[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvMemberFunction) })]
		private static uint UnknownRelease(IntPtr self)
		{
			return Release(((Dispatch*)self)->Wrapper);
		}

		private static IntPtr* CreateUnknownVtable()
		{
			var table = (IntPtr*)NativeMemory.Alloc((nuint)(3 * sizeof(IntPtr)));
			table[0] = (IntPtr)(delegate* unmanaged[MemberFunction]<IntPtr, Guid*, IntPtr*, int>)&UnknownQueryInterface;
			table[1] = (IntPtr)(delegate* unmanaged[MemberFunction]<IntPtr, uint>)&UnknownAddRef;
			table[2] = (IntPtr)(delegate* unmanaged[MemberFunction]<IntPtr, uint>)&UnknownRelease;
			return table;
		}

		/// <summary>
		/// The three functions of IUnknown for the tables of functions a program builds itself; every table
		/// that <see cref="ComputeVtables"/> returns starts with them.
		/// </summary>
		public static void GetIUnknownImpl(out IntPtr fpQueryInterface, out IntPtr fpAddRef, out IntPtr fpRelease)
		{
			fpQueryInterface = s_unknownVtable[0];
			fpAddRef = s_unknownVtable[1];
			fpRelease = s_unknownVtable[2];
		}

		/// <summary>The COM object behind an interface pointer when a ComWrappers made it for a managed object, else null.</summary>
		private static Wrapper* TryGetWrapper(IntPtr unknown)
		{
			// such an object is known by its QueryInterface
			IntPtr* table = *(IntPtr**)unknown;
			return table[0] == s_unknownVtable[0] ? ((Dispatch*)unknown)->Wrapper : null;
		}

		/// <summary>The managed object of a COM object that a ComWrappers made for it.</summary>
		public static bool TryGetObject(IntPtr unknown, [NotNullWhen(true)] out object? obj)
		{
			obj = null;
			if (unknown == 0) return false;

			Wrapper* wrapper = TryGetWrapper(unknown);
			if (wrapper == null) return false;

			obj = Instance(wrapper);
			return obj != null;
		}

		// ---- a COM object for managed code ----

		/// <summary>
		/// The managed object that stands for a COM object; made by <see cref="CreateObject(IntPtr, CreateObjectFlags)"/>
		/// the first time and found again afterwards, whichever interface pointer of the COM object is given.
		/// </summary>
		public object GetOrCreateObjectForComInstance(IntPtr externalComObject, CreateObjectFlags flags)
		{
			return GetOrCreateObject(externalComObject, 0, flags, null, false, null);
		}

		/// <summary>The same, with something of the caller for <see cref="CreateObject(IntPtr, CreateObjectFlags, object, out CreatedWrapperFlags)"/>.</summary>
		public object GetOrCreateObjectForComInstance(IntPtr externalComObject, CreateObjectFlags flags, object? userState)
		{
			return GetOrCreateObject(externalComObject, 0, flags, null, true, userState);
		}

		/// <summary>Makes <paramref name="wrapper"/> the managed object of a COM object, unless it has one already; returns the one it has.</summary>
		public object GetOrRegisterObjectForComInstance(IntPtr externalComObject, CreateObjectFlags flags, object wrapper)
		{
			return GetOrRegisterObjectForComInstance(externalComObject, flags, wrapper, 0);
		}

		public object GetOrRegisterObjectForComInstance(IntPtr externalComObject, CreateObjectFlags flags, object wrapper, IntPtr inner)
		{
			if (wrapper == null) throw new ArgumentNullException("wrapper");
			return GetOrCreateObject(externalComObject, inner, flags, wrapper, false, null);
		}

		/// <summary>Makes the managed object for a COM object; <paramref name="externalComObject"/> is its IUnknown.</summary>
		protected abstract object? CreateObject(IntPtr externalComObject, CreateObjectFlags flags);

		/// <summary>The same for a caller that handed something over. As in .NET a ComWrappers that takes such callers overrides this.</summary>
		protected virtual object? CreateObject(IntPtr externalComObject, CreateObjectFlags flags, object? userState, out CreatedWrapperFlags wrapperFlags)
		{
			throw new NotImplementedException("Creating an object wrapper for a COM instance with user state is not implemented.");
		}

		private object GetOrCreateObject(IntPtr externalComObject, IntPtr inner, CreateObjectFlags flags, object? given, bool hasUserState, object? userState)
		{
			if (externalComObject == 0) throw new ArgumentNullException("externalComObject");
			if ((flags & CreateObjectFlags.Aggregation) != 0) throw new NotSupportedException("ComWrappers: COM aggregation (CreateObjectFlags.Aggregation) is not supported.");

			// a COM object is known by its IUnknown, whichever of its interfaces the caller has
			Marshal.ThrowExceptionForHR(Marshal.QueryInterface(externalComObject, in s_unknownId, out IntPtr identity));
			try
			{
				if ((flags & CreateObjectFlags.Unwrap) != 0)
				{
					// only a COM object this ComWrappers made itself
					Wrapper* wrapper = TryGetWrapper(identity);
					if (wrapper != null && Instance(wrapper) is object unwrapped
						&& _wrappers.TryGetValue(unwrapped, out WrapperHolder? holder) && holder.Unknown == identity)
					{
						return unwrapped;
					}
				}

				bool unique = (flags & CreateObjectFlags.UniqueInstance) != 0;
				if (!unique)
				{
					lock (_nativeObjects)
					{
						if (_nativeObjects.TryGetValue(identity, out GCHandle registered) && registered.Target is object found) return found;
					}
				}

				object? created = given;
				if (created == null)
				{
					var createdFlags = CreatedWrapperFlags.None;
					created = hasUserState ? CreateObject(identity, flags, userState, out createdFlags) : CreateObject(identity, flags);
					if (created == null) throw new ArgumentNullException("externalComObject");
					if ((createdFlags & CreatedWrapperFlags.NonWrapping) != 0) return created;
				}

				return Register(identity, inner, created, unique);
			}
			finally
			{
				Marshal.Release(identity);
			}
		}

		private object Register(IntPtr identity, IntPtr inner, object proxy, bool unique)
		{
			var native = new NativeObject { Identity = identity, Inner = inner, Proxy = GCHandle.Alloc(proxy, GCHandleType.Weak) };
			if (!unique)
			{
				lock (_nativeObjects)
				{
					// another thread was first: its object is the one of the COM object
					if (_nativeObjects.TryGetValue(identity, out GCHandle registered) && registered.Target is object found)
					{
						native.Inner = 0;
						native.Release();
						GC.SuppressFinalize(native);
						return found;
					}

					// an entry whose object is gone is replaced; the one who owns it finds it is no longer its own
					_nativeObjects[identity] = native.Proxy;
					native.Owner = this;
				}
			}

			if (!s_nativeObjects.TryAdd(proxy, native))
			{
				// the object stands for another COM object already
				native.Inner = 0;
				native.Release();
				GC.SuppressFinalize(native);
				throw new NotSupportedException();
			}
			return proxy;
		}

		/// <summary>The IUnknown of the COM object a managed object stands for, with a reference for the caller.</summary>
		public static bool TryGetComInstance(object obj, out IntPtr unknown)
		{
			unknown = 0;
			if (obj == null || !s_nativeObjects.TryGetValue(obj, out NativeObject? native)) return false;

			bool found = Marshal.QueryInterface(native.Identity, in s_unknownId, out unknown) == S_OK;
			GC.KeepAlive(obj);
			return found;
		}

		// ---- reference tracking and the instance of Marshal ----

		/// <summary>Called by a reference tracker in .NET; nothing calls it here.</summary>
		protected abstract void ReleaseObjects(IEnumerable objects);

		/// <summary>Accepted as in .NET, once; reference tracking is not supported, so the instance is never used.</summary>
		public static void RegisterForTrackerSupport(ComWrappers instance)
		{
			if (instance == null) throw new ArgumentNullException("instance");
			if (Interlocked.CompareExchange(ref s_trackerInstance, instance, null) != null)
			{
				throw new InvalidOperationException("Attempt to update previously set global instance.");
			}
		}

		/// <summary>Accepted as in .NET, once; the methods of Marshal that would use the instance are those of built-in COM, which is not supported.</summary>
		public static void RegisterForMarshalling(ComWrappers instance)
		{
			if (instance == null) throw new ArgumentNullException("instance");
			if (Interlocked.CompareExchange(ref s_marshallingInstance, instance, null) != null)
			{
				throw new InvalidOperationException("Attempt to update previously set global instance.");
			}
		}
	}

	/// <summary>What <see cref="ICustomQueryInterface.GetInterface"/> says about an interface.</summary>
	public enum CustomQueryInterfaceResult
	{
		/// <summary>The pointer it returned is the answer.</summary>
		Handled = 0,

		/// <summary>The object has nothing to say; the interfaces of the COM object are looked at.</summary>
		NotHandled = 1,

		/// <summary>The COM object does not have the interface.</summary>
		Failed = 2,
	}

	public enum CustomQueryInterfaceMode
	{
		Ignore = 0,
		Allow = 1,
	}

	/// <summary>
	/// A managed object that answers QueryInterface of its COM object itself, before the interfaces of the
	/// COM object are looked at. Not asked for IUnknown.
	/// </summary>
	public interface ICustomQueryInterface
	{
		CustomQueryInterfaceResult GetInterface(ref Guid iid, out IntPtr ppv);
	}
}
