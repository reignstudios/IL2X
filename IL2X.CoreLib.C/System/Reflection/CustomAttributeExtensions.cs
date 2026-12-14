using System.Collections.Generic;
using IL2X;

namespace System.Reflection
{
	/// <summary>
	/// Questions about custom attributes. Custom attributes are not part of a compiled program; what is
	/// supported is documented with <see cref="MemberInfo"/>.
	/// </summary>
	public static class CustomAttributeExtensions
	{
		// Questions about a type or a member have bodies as well: in a program that was published with something
		// as reflectable they answer at run time what the compiler cannot answer (see MemberInfo).

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static Attribute? GetCustomAttribute(this MemberInfo element, Type attributeType) => Attribute.GetCustomAttribute(element, attributeType, true);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static Attribute? GetCustomAttribute(this MemberInfo element, Type attributeType, bool inherit) => Attribute.GetCustomAttribute(element, attributeType, inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static T? GetCustomAttribute<T>(this MemberInfo element) where T : Attribute => (T?)Attribute.GetCustomAttribute(element, typeof(T), true);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static T? GetCustomAttribute<T>(this MemberInfo element, bool inherit) where T : Attribute => (T?)Attribute.GetCustomAttribute(element, typeof(T), inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static IEnumerable<Attribute> GetCustomAttributes(this MemberInfo element, Type attributeType) => Attribute.GetCustomAttributes(element, attributeType, true);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static IEnumerable<Attribute> GetCustomAttributes(this MemberInfo element, Type attributeType, bool inherit) => Attribute.GetCustomAttributes(element, attributeType, inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static IEnumerable<T> GetCustomAttributes<T>(this MemberInfo element) where T : Attribute => OfType<T>(element, true);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static IEnumerable<T> GetCustomAttributes<T>(this MemberInfo element, bool inherit) where T : Attribute => OfType<T>(element, inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static bool IsDefined(this MemberInfo element, Type attributeType) => Attribute.IsDefined(element, attributeType, true);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfMember)]
		public static bool IsDefined(this MemberInfo element, Type attributeType, bool inherit) => Attribute.IsDefined(element, attributeType, inherit);

		/// <summary>All attributes of the member, with those it inherits; see <see cref="MemberInfo.GetCustomAttributes(bool)"/>.</summary>
		public static IEnumerable<Attribute> GetCustomAttributes(this MemberInfo element) => Attribute.GetCustomAttributes(element, true);

		public static IEnumerable<Attribute> GetCustomAttributes(this MemberInfo element, bool inherit) => Attribute.GetCustomAttributes(element, inherit);

		private static T[] OfType<T>(MemberInfo element, bool inherit) where T : Attribute
		{
			if (element == null) throw new ArgumentNullException("element");

			object[] all = element.GetCustomAttributes(inherit);
			int count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (all[i] is T) ++count;
			}

			var matching = new T[count];
			count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (all[i] is T match) matching[count++] = match;
			}
			return matching;
		}

		// Questions about an assembly have bodies: what the compiler cannot answer is answered at run time, by
		// the attributes of an assembly the program was published with as reflectable (Assembly.GetCustomAttributes).

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static Attribute? GetCustomAttribute(this Assembly element, Type attributeType)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			Attribute? found = null;
			foreach (object attribute in All(element))
			{
				if (!attributeType.IsInstanceOfType(attribute)) continue;
				if (found != null) throw new AmbiguousMatchException("Multiple custom attributes of the same type '" + attributeType.FullName + "' found.");
				found = (Attribute)attribute;
			}
			return found;
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static T? GetCustomAttribute<T>(this Assembly element) where T : Attribute
		{
			T? found = null;
			foreach (object attribute in All(element))
			{
				if (attribute is not T match) continue;
				if (found != null) throw new AmbiguousMatchException("Multiple custom attributes of the same type '" + typeof(T).FullName + "' found.");
				found = match;
			}
			return found;
		}

		public static IEnumerable<Attribute> GetCustomAttributes(this Assembly element)
		{
			object[] all = All(element);
			var result = new Attribute[all.Length];
			for (int i = 0; i != all.Length; ++i) result[i] = (Attribute)all[i];
			return result;
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static IEnumerable<Attribute> GetCustomAttributes(this Assembly element, Type attributeType)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			object[] all = All(element);
			int count = 0;
			foreach (object attribute in all)
			{
				if (attributeType.IsInstanceOfType(attribute)) ++count;
			}

			var result = new Attribute[count];
			count = 0;
			foreach (object attribute in all)
			{
				if (attributeType.IsInstanceOfType(attribute)) result[count++] = (Attribute)attribute;
			}
			return result;
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static IEnumerable<T> GetCustomAttributes<T>(this Assembly element) where T : Attribute
		{
			object[] all = All(element);
			int count = 0;
			foreach (object attribute in all)
			{
				if (attribute is T) ++count;
			}

			var result = new T[count];
			count = 0;
			foreach (object attribute in all)
			{
				if (attribute is T match) result[count++] = match;
			}
			return result;
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static bool IsDefined(this Assembly element, Type attributeType)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			foreach (object attribute in All(element))
			{
				if (attributeType.IsInstanceOfType(attribute)) return true;
			}
			return false;
		}

		private static object[] All(Assembly element)
		{
			if (element == null) throw new ArgumentNullException("element");
			return element.GetCustomAttributes(false);
		}
	}

	/// <summary>More than one member or attribute matches where one was asked for.</summary>
	public sealed class AmbiguousMatchException : SystemException
	{
		public AmbiguousMatchException() : base("Ambiguous match found.") { }
		public AmbiguousMatchException(string? message) : base(message) { }
		public AmbiguousMatchException(string? message, Exception? inner) : base(message, inner) { }
	}
}
