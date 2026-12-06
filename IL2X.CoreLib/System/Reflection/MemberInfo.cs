using IL2X;

namespace System.Reflection
{
	/// <summary>
	/// Base class of what describes a part of a program.
	/// Deviation from .NET: only types (<see cref="Type"/>) and fields (<see cref="FieldInfo"/>) are described.
	/// IL2X keeps no metadata about properties, methods and constructors, so there are no classes for them.
	///
	/// Custom attributes are not part of a compiled program either. A question about attributes compiles in
	/// one case: the attribute type is known where the question is asked (typeof(A) or a type argument), and
	/// no attribute of that type or of a type derived from it is applied to anything in any assembly of the
	/// program. The answer is empty then, like it is in .NET. Everything else is reported when the program is
	/// compiled, and throws NotSupportedException when it is reached. (The types of the base class library
	/// are those of IL2X.CoreLib here, which do not carry every attribute their .NET counterparts have.)
	/// </summary>
	public abstract class MemberInfo
	{
		protected MemberInfo() { }

		public abstract string Name { get; }

		/// <summary>The module that defines the member.</summary>
		public abstract Module Module { get; }

		/// <summary>The attributes of the given type; see the class for what is supported. The array is of the attribute type.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public extern object[] GetCustomAttributes(Type attributeType, bool inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public extern bool IsDefined(Type attributeType, bool inherit);
	}
}
