using System;

namespace IL2X
{
	/// <summary>
	/// Gives a static managed method a fixed native symbol name so hand written runtime code can call it.
	/// Exported methods are always compiled, even when no managed code references them.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
	public sealed class NativeExportAttribute : Attribute
	{
		public NativeExportAttribute(NativeTarget target, string name)
		{
			Target = target;
			Name = name;
		}

		public NativeTarget Target { get; }

		/// <summary>Native symbol name.</summary>
		public string Name { get; }
	}
}
