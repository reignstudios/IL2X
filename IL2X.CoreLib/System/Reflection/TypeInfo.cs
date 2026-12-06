using System.Collections.Generic;
using IL2X;

namespace System.Reflection
{
	/// <summary>
	/// A <see cref="Type"/>. Like in .NET every Type object is a TypeInfo; the class only exists because code
	/// written for the first versions of .NET Standard asks for it (type.GetTypeInfo().IsValueType).
	/// It adds nothing to what <see cref="Type"/> knows, see the deviations documented there.
	/// </summary>
	public abstract class TypeInfo : Type
	{
		internal TypeInfo() { }

		public virtual Type AsType() => this;

		/// <summary>The fields the type declares itself, of every visibility, static ones included.</summary>
		public virtual IEnumerable<FieldInfo> DeclaredFields =>
			GetFields(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
	}

	public static class IntrospectionExtensions
	{
		/// <summary>The same object. The compiler keeps typeof(X).GetTypeInfo() a constant, like typeof(X).</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.TypeGetTypeInfo)]
		public static TypeInfo GetTypeInfo(this Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			return (TypeInfo)type;
		}
	}
}
