using System.Collections.Generic;

namespace System.Reflection
{
	/// <summary>
	/// The searches of <see cref="Type"/> under the names code written for the first versions of .NET Standard
	/// uses. They find what the searches of <see cref="Type"/> find, with the deviations documented there: the
	/// members of the types a program was published with as reflectable (--reflect).
	/// Deviation from .NET: GetRuntimeInterfaceMap is missing, which methods implement an interface is not known.
	/// </summary>
	public static class RuntimeReflectionExtensions
	{
		private const BindingFlags Everything = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

		public static IEnumerable<FieldInfo> GetRuntimeFields(this Type type)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetFields(Everything);
		}

		public static IEnumerable<MethodInfo> GetRuntimeMethods(this Type type)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetMethods(Everything);
		}

		public static IEnumerable<PropertyInfo> GetRuntimeProperties(this Type type)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetProperties(Everything);
		}

		public static IEnumerable<EventInfo> GetRuntimeEvents(this Type type)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetEvents(Everything);
		}

		/// <summary>The public field with the name, or null.</summary>
		public static FieldInfo? GetRuntimeField(this Type type, string name)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetField(name);
		}

		/// <summary>The public method with the name and exactly these parameter types, or null.</summary>
		public static MethodInfo? GetRuntimeMethod(this Type type, string name, Type[] parameters)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetMethod(name, parameters);
		}

		/// <summary>The public property with the name, or null.</summary>
		public static PropertyInfo? GetRuntimeProperty(this Type type, string name)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetProperty(name);
		}

		/// <summary>The public event with the name, or null.</summary>
		public static EventInfo? GetRuntimeEvent(this Type type, string name)
		{
			if (type is null) throw new ArgumentNullException("type");
			return type.GetEvent(name);
		}

		public static MethodInfo? GetRuntimeBaseDefinition(this MethodInfo method)
		{
			if (method is null) throw new ArgumentNullException("method");
			return method.GetBaseDefinition();
		}

		/// <summary>The method a delegate calls; see <see cref="Delegate.Method"/>.</summary>
		public static MethodInfo GetMethodInfo(this Delegate del)
		{
			if (del is null) throw new ArgumentNullException("del");
			return del.Method;
		}
	}
}
