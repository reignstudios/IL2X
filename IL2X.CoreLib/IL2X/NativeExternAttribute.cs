using System;

namespace IL2X
{
	/// <summary>
	/// Maps an <c>extern</c> method directly onto a native function of an emit target.
	/// Calls to the method are emitted as plain calls to <see cref="Name"/>; no marshalling is done,
	/// so parameters must already have the native representation (primitives, pointers, object references).
	/// Apply once per target the method supports.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
	public sealed class NativeExternAttribute : Attribute
	{
		public NativeExternAttribute(NativeTarget target, string name)
		{
			Target = target;
			Name = name;
		}

		public NativeTarget Target { get; }

		/// <summary>Native function name.</summary>
		public string Name { get; }

		/// <summary>
		/// Header declaring the function: <c>"&lt;math.h&gt;"</c> for a system header or <c>"il2x_console.h"</c>
		/// for a header of the IL2X native runtime. When omitted the emitter declares a prototype
		/// from the managed signature.
		/// </summary>
		public string? Header { get; set; }
	}
}
