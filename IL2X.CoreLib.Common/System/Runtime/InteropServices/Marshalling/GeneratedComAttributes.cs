namespace System.Runtime.InteropServices.Marshalling
{
	// COM interfaces and classes whose COM code the .NET SDK writes when the program is compiled to IL
	// ([GeneratedComInterface], [GeneratedComClass]). The two attributes a program writes are declarations
	// for the SDK only. What the SDK writes are ordinary classes, and on each interface and class an
	// attribute that names them: IUnknownDerivedAttribute and ComExposedClassAttribute.

	/// <summary>Which directions the SDK writes code for.</summary>
	[Flags]
	public enum ComInterfaceOptions
	{
		None = 0,

		/// <summary>A managed object can be handed to native code through the interface.</summary>
		ManagedObjectWrapper = 1,

		/// <summary>A COM object of native code can be used through the interface.</summary>
		ComObjectWrapper = 2,
	}

	/// <summary>Marks an interface as a COM interface the SDK writes the COM code for.</summary>
	[AttributeUsage(AttributeTargets.Interface)]
	public class GeneratedComInterfaceAttribute : Attribute
	{
		public ComInterfaceOptions Options { get; set; } = ComInterfaceOptions.ManagedObjectWrapper | ComInterfaceOptions.ComObjectWrapper;
		public StringMarshalling StringMarshalling { get; set; }
		public Type? StringMarshallingCustomType { get; set; }
		public Type? ExceptionToUnmanagedMarshaller { get; set; }
	}

	/// <summary>Marks a class whose objects are handed to native code through its [GeneratedComInterface] interfaces.</summary>
	[AttributeUsage(AttributeTargets.Class)]
	public class GeneratedComClassAttribute : Attribute
	{
	}

	/// <summary>What the SDK writes for a COM interface: its id, and its table of functions for native code.</summary>
	public unsafe interface IIUnknownInterfaceType
	{
		static abstract Guid Iid { get; }
		static abstract void** ManagedVirtualMethodTable { get; }
	}

	/// <summary>What is known of a COM interface when the program runs.</summary>
	public unsafe interface IIUnknownDerivedDetails
	{
		Guid Iid { get; }

		/// <summary>The interface with the code that calls a COM object ([DynamicInterfaceCastableImplementation]).</summary>
		Type Implementation { get; }

		/// <summary>The table of functions native code calls a managed object through.</summary>
		void** ManagedVirtualMethodTable { get; }

		/// <summary>
		/// What the SDK wrote for an interface: the [IUnknownDerived] attribute it put on the interface, which
		/// .NET reads by reflection. A compiled program does not carry the attributes of its types; the
		/// compiler keeps the code that creates this one, for the types the program can ask for at run time.
		/// </summary>
		internal static IIUnknownDerivedDetails? GetFromAttribute(RuntimeTypeHandle handle)
		{
			delegate*<object> create = IL2X.Runtime.ComDetailsNative.Find((void*)handle.Value, IL2X.Runtime.ComDetailsNative.OfInterface);
			return create != null ? (IIUnknownDerivedDetails)create() : null;
		}
	}

	/// <summary>Written by the SDK on a COM interface: names the classes it wrote for the interface.</summary>
	[AttributeUsage(AttributeTargets.Interface)]
	public unsafe class IUnknownDerivedAttribute<T, TImpl> : Attribute, IIUnknownDerivedDetails
		where T : IIUnknownInterfaceType
	{
		public IUnknownDerivedAttribute()
		{
		}

		public Guid Iid => T.Iid;
		public Type Implementation => typeof(TImpl);
		public void** ManagedVirtualMethodTable => T.ManagedVirtualMethodTable;
	}

	/// <summary>What the SDK writes for a COM class: the interfaces its objects have for native code.</summary>
	public unsafe interface IComExposedClass
	{
		static abstract ComWrappers.ComInterfaceEntry* GetComInterfaceEntries(out int count);
	}

	/// <summary>What is known of a COM class when the program runs.</summary>
	public unsafe interface IComExposedDetails
	{
		ComWrappers.ComInterfaceEntry* GetComInterfaceEntries(out int count);

		/// <summary>What the SDK wrote for a class; see <see cref="IIUnknownDerivedDetails.GetFromAttribute"/>.</summary>
		internal static IComExposedDetails? GetFromAttribute(RuntimeTypeHandle handle)
		{
			delegate*<object> create = IL2X.Runtime.ComDetailsNative.Find((void*)handle.Value, IL2X.Runtime.ComDetailsNative.OfClass);
			return create != null ? (IComExposedDetails)create() : null;
		}
	}

	/// <summary>Written by the SDK on a COM class: names the class it wrote for it.</summary>
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	public sealed unsafe class ComExposedClassAttribute<T> : Attribute, IComExposedDetails
		where T : IComExposedClass
	{
		public ComWrappers.ComInterfaceEntry* GetComInterfaceEntries(out int count) => T.GetComInterfaceEntries(out count);
	}
}
