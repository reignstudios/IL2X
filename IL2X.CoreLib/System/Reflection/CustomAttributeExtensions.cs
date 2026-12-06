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
		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern Attribute? GetCustomAttribute(this MemberInfo element, Type attributeType);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern Attribute? GetCustomAttribute(this MemberInfo element, Type attributeType, bool inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern T? GetCustomAttribute<T>(this MemberInfo element) where T : Attribute;

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern T? GetCustomAttribute<T>(this MemberInfo element, bool inherit) where T : Attribute;

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern IEnumerable<Attribute> GetCustomAttributes(this MemberInfo element, Type attributeType);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern IEnumerable<Attribute> GetCustomAttributes(this MemberInfo element, Type attributeType, bool inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern IEnumerable<T> GetCustomAttributes<T>(this MemberInfo element) where T : Attribute;

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern IEnumerable<T> GetCustomAttributes<T>(this MemberInfo element, bool inherit) where T : Attribute;

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern bool IsDefined(this MemberInfo element, Type attributeType);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern bool IsDefined(this MemberInfo element, Type attributeType, bool inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern Attribute? GetCustomAttribute(this Assembly element, Type attributeType);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern T? GetCustomAttribute<T>(this Assembly element) where T : Attribute;

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern IEnumerable<Attribute> GetCustomAttributes(this Assembly element, Type attributeType);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern IEnumerable<T> GetCustomAttributes<T>(this Assembly element) where T : Attribute;

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public static extern bool IsDefined(this Assembly element, Type attributeType);
	}
}
