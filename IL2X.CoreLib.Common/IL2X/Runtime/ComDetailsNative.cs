namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_com_details.h: what the .NET SDK wrote for the COM interfaces and COM classes of the
	/// program ([GeneratedComInterface], [GeneratedComClass]). The SDK names it with an attribute on the type,
	/// which .NET reads by reflection. Only a program that calls <see cref="Find"/> carries the table (the
	/// compiler looks for calls of that method), with a row for each type that has such an attribute.
	/// </summary>
	internal static unsafe class ComDetailsNative
	{
		/// <summary>IUnknownDerivedAttribute&lt;T, TImpl&gt; on a COM interface.</summary>
		internal const int OfInterface = 0;

		/// <summary>ComExposedClassAttribute&lt;T&gt; on a COM class.</summary>
		internal const int OfClass = 1;

		/// <summary>The generated function that creates the attribute of a kind of a type; null when the type has none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_com_details_find", Header = "il2x_com_details.h")]
		internal static extern delegate*<object> Find(void* type, int kind);
	}
}
