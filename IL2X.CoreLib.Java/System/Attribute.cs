namespace System
{
	/// <summary>
	/// The base class of attributes. A compiled program carries the attributes of what it was published with
	/// as reflectable (see System.Reflection.MemberInfo); every other attribute is read by the C# compiler
	/// and by IL2X, and is not there when the program runs.
	/// </summary>
	[AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = false)]
	public abstract class Attribute
	{
		protected Attribute() { }

		public virtual object TypeId => GetType();

		public virtual bool Match(object? obj) => Equals(obj);

		public virtual bool IsDefaultAttribute() => false;

		// What these find is documented with System.Reflection.MemberInfo: the attributes of the types a
		// program was published with as reflectable and of their members, of described methods and their
		// parameters, and of reflectable assemblies.

		public static Attribute[] GetCustomAttributes(System.Reflection.MemberInfo element) => GetCustomAttributes(element, true);

		public static Attribute[] GetCustomAttributes(System.Reflection.MemberInfo element, bool inherit)
		{
			if (element == null) throw new ArgumentNullException("element");
			return Matching(element.GetCustomAttributes(inherit), null);
		}

		public static Attribute[] GetCustomAttributes(System.Reflection.MemberInfo element, Type attributeType) => GetCustomAttributes(element, attributeType, true);

		public static Attribute[] GetCustomAttributes(System.Reflection.MemberInfo element, Type attributeType, bool inherit)
		{
			if (element == null) throw new ArgumentNullException("element");
			if (attributeType == null) throw new ArgumentNullException("attributeType");
			return Matching(element.GetCustomAttributes(inherit), attributeType);
		}

		public static Attribute? GetCustomAttribute(System.Reflection.MemberInfo element, Type attributeType) => GetCustomAttribute(element, attributeType, true);

		public static Attribute? GetCustomAttribute(System.Reflection.MemberInfo element, Type attributeType, bool inherit)
		{
			return Single(GetCustomAttributes(element, attributeType, inherit));
		}

		public static bool IsDefined(System.Reflection.MemberInfo element, Type attributeType) => IsDefined(element, attributeType, true);

		public static bool IsDefined(System.Reflection.MemberInfo element, Type attributeType, bool inherit)
		{
			return GetCustomAttributes(element, attributeType, inherit).Length != 0;
		}

		public static Attribute[] GetCustomAttributes(System.Reflection.ParameterInfo element) => GetCustomAttributes(element, true);

		public static Attribute[] GetCustomAttributes(System.Reflection.ParameterInfo element, bool inherit)
		{
			if (element == null) throw new ArgumentNullException("element");
			return Matching(element.GetCustomAttributes(inherit), null);
		}

		public static Attribute[] GetCustomAttributes(System.Reflection.ParameterInfo element, Type attributeType) => GetCustomAttributes(element, attributeType, true);

		public static Attribute[] GetCustomAttributes(System.Reflection.ParameterInfo element, Type attributeType, bool inherit)
		{
			if (element == null) throw new ArgumentNullException("element");
			if (attributeType == null) throw new ArgumentNullException("attributeType");
			return Matching(element.GetCustomAttributes(inherit), attributeType);
		}

		public static Attribute? GetCustomAttribute(System.Reflection.ParameterInfo element, Type attributeType) => Single(GetCustomAttributes(element, attributeType, true));

		public static bool IsDefined(System.Reflection.ParameterInfo element, Type attributeType) => GetCustomAttributes(element, attributeType, true).Length != 0;

		public static Attribute[] GetCustomAttributes(System.Reflection.Assembly element) => GetCustomAttributes(element, true);

		public static Attribute[] GetCustomAttributes(System.Reflection.Assembly element, bool inherit)
		{
			if (element == null) throw new ArgumentNullException("element");
			return Matching(element.GetCustomAttributes(inherit), null);
		}

		public static Attribute[] GetCustomAttributes(System.Reflection.Assembly element, Type attributeType) => GetCustomAttributes(element, attributeType, true);

		public static Attribute[] GetCustomAttributes(System.Reflection.Assembly element, Type attributeType, bool inherit)
		{
			if (element == null) throw new ArgumentNullException("element");
			if (attributeType == null) throw new ArgumentNullException("attributeType");
			return Matching(element.GetCustomAttributes(inherit), attributeType);
		}

		public static Attribute? GetCustomAttribute(System.Reflection.Assembly element, Type attributeType) => Single(GetCustomAttributes(element, attributeType, true));

		/// <summary>Deviation from .NET: modules have no attributes.</summary>
		public static Attribute[] GetCustomAttributes(System.Reflection.Module element, bool inherit) => new Attribute[0];

		public static Attribute[] GetCustomAttributes(System.Reflection.Module element, Type attributeType, bool inherit) => new Attribute[0];

		/// <summary>The attributes of the given type, or all of them, as an array of attributes.</summary>
		internal static Attribute[] Matching(object[] all, Type? attributeType)
		{
			int count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (all[i] is Attribute && (attributeType is null || attributeType.IsInstanceOfType(all[i]))) ++count;
			}

			var matching = new Attribute[count];
			count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (all[i] is Attribute attribute && (attributeType is null || attributeType.IsInstanceOfType(attribute))) matching[count++] = attribute;
			}
			return matching;
		}

		private static Attribute? Single(Attribute[] found)
		{
			if (found.Length > 1) throw new System.Reflection.AmbiguousMatchException("Multiple custom attributes of the same type found.");
			return found.Length != 0 ? found[0] : null;
		}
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
