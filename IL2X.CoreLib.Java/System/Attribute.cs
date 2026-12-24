namespace System
{
	/// <summary>
	/// The base class of attributes. A compiled program does not carry its attributes: they are read by the
	/// C# compiler and by IL2X, and are not there when the program runs.
	/// </summary>
	[AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = false)]
	public abstract class Attribute
	{
		protected Attribute() { }

		public virtual object TypeId => GetType();

		public virtual bool Match(object? obj) => Equals(obj);

		public virtual bool IsDefaultAttribute() => false;
	}

	[Flags]
	public enum AttributeTargets
	{
		Assembly = 0x0001,
		Module = 0x0002,
		Class = 0x0004,
		Struct = 0x0008,
		Enum = 0x0010,
		Constructor = 0x0020,
		Method = 0x0040,
		Property = 0x0080,
		Field = 0x0100,
		Event = 0x0200,
		Interface = 0x0400,
		Parameter = 0x0800,
		Delegate = 0x1000,
		ReturnValue = 0x2000,
		GenericParameter = 0x4000,
		All = 0x7FFF
	}

	[AttributeUsage(AttributeTargets.Class, Inherited = true)]
	public sealed class AttributeUsageAttribute : Attribute
	{
		public AttributeUsageAttribute(AttributeTargets validOn)
		{
			ValidOn = validOn;
		}

		public AttributeTargets ValidOn { get; }
		public bool AllowMultiple { get; set; }
		public bool Inherited { get; set; } = true;
	}

	[AttributeUsage(AttributeTargets.Enum, Inherited = false)]
	public sealed class FlagsAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Parameter, Inherited = true, AllowMultiple = false)]
	public sealed class ParamArrayAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.All, Inherited = false)]
	public sealed class ObsoleteAttribute : Attribute
	{
		public ObsoleteAttribute() { }
		public ObsoleteAttribute(string? message) { Message = message; }
		public ObsoleteAttribute(string? message, bool error) { Message = message; IsError = error; }

		public string? Message { get; }
		public bool IsError { get; }
	}

	[AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = false)]
	public sealed class CLSCompliantAttribute : Attribute
	{
		public CLSCompliantAttribute(bool isCompliant) { IsCompliant = isCompliant; }
		public bool IsCompliant { get; }
	}

	/// <summary>On a static field: every thread has its own value of the field.</summary>
	[AttributeUsage(AttributeTargets.Field, Inherited = false)]
	public class ThreadStaticAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Method)]
	public sealed class STAThreadAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.Method)]
	public sealed class MTAThreadAttribute : Attribute
	{
	}
}
