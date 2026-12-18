using System.Collections;

namespace System.Runtime.InteropServices.Marshalling
{
	/// <summary>
	/// The <see cref="ComWrappers"/> of the COM code the .NET SDK writes, as in .NET. A managed object has
	/// the interfaces for native code that the SDK wrote for its class, and a COM object of native code gets
	/// a <see cref="ComObject"/>. Three strategies decide the details; a derived class can give its own.
	///
	/// <para>
	/// Deviation from .NET: the interfaces of built-in COM ([ComImport]) are not supported, so a
	/// <see cref="ComObject"/> can only be used through interfaces the SDK wrote the code for.
	/// </para>
	/// </summary>
	public class StrategyBasedComWrappers : ComWrappers
	{
		/// <summary>The instance the marshallers of the generated code use.</summary>
		internal static StrategyBasedComWrappers DefaultMarshallingInstance { get; } = new StrategyBasedComWrappers();

		public static IIUnknownInterfaceDetailsStrategy DefaultIUnknownInterfaceDetailsStrategy { get; } = Marshalling.DefaultIUnknownInterfaceDetailsStrategy.Instance;

		public static IIUnknownStrategy DefaultIUnknownStrategy { get; } = FreeThreadedStrategy.Instance;

		protected static IIUnknownCacheStrategy CreateDefaultCacheStrategy() => new DefaultCaching();

		protected virtual IIUnknownInterfaceDetailsStrategy GetOrCreateInterfaceDetailsStrategy() => DefaultIUnknownInterfaceDetailsStrategy;

		protected virtual IIUnknownStrategy GetOrCreateIUnknownStrategy() => DefaultIUnknownStrategy;

		/// <summary>Called for every <see cref="ComObject"/>: each has a cache of its own.</summary>
		protected virtual IIUnknownCacheStrategy CreateCacheStrategy() => CreateDefaultCacheStrategy();

		protected sealed override unsafe ComInterfaceEntry* ComputeVtables(object obj, CreateComInterfaceFlags flags, out int count)
		{
			if (GetOrCreateInterfaceDetailsStrategy().GetComExposedTypeDetails(obj.GetType().TypeHandle) is { } details)
			{
				return details.GetComInterfaceEntries(out count);
			}

			count = 0;
			return null;
		}

		protected sealed override unsafe object CreateObject(IntPtr externalComObject, CreateObjectFlags flags)
		{
			if ((flags & (CreateObjectFlags.TrackerObject | CreateObjectFlags.Aggregation)) != 0) throw new NotSupportedException();

			return new ComObject(GetOrCreateInterfaceDetailsStrategy(), GetOrCreateIUnknownStrategy(), CreateCacheStrategy(), (void*)externalComObject)
			{
				UniqueInstance = (flags & CreateObjectFlags.UniqueInstance) != 0
			};
		}

		protected sealed override object? CreateObject(IntPtr externalComObject, CreateObjectFlags flags, object? userState, out CreatedWrapperFlags wrapperFlags)
		{
			return base.CreateObject(externalComObject, flags, userState, out wrapperFlags);
		}

		protected sealed override void ReleaseObjects(IEnumerable objects)
		{
			throw new NotImplementedException();
		}
	}
}
