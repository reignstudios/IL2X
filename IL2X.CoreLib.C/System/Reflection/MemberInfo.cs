using IL2X;

namespace System.Reflection
{
	/// <summary>
	/// Base class of what describes a part of a program.
	/// Deviation from .NET: only types (<see cref="Type"/>), fields (<see cref="FieldInfo"/>) and the methods
	/// delegates are made of (<see cref="MethodInfo"/>) are described. IL2X keeps no metadata about properties,
	/// constructors and other methods; PropertyInfo and ConstructorInfo only exist so that code that names
	/// them compiles, and looking one up finds nothing.
	///
	/// Custom attributes are not part of a compiled program either, with one exception: the attributes of a
	/// described method and of its parameters (<see cref="GetCustomAttributes(bool)"/> of the method,
	/// <see cref="ParameterInfo.GetCustomAttributes(bool)"/>). Every other question about attributes compiles in
	/// one case: the attribute type is known where the question is asked (typeof(A) or a type argument), and
	/// no attribute of that type or of a type derived from it is applied to anything in any assembly of the
	/// program. The answer is empty then, like it is in .NET. Everything else is reported when the program is
	/// compiled, and throws NotSupportedException when it is reached. (The types of the base class library
	/// are those of IL2X.CoreLib.C here, which do not carry every attribute their .NET counterparts have.)
	/// </summary>
	public abstract class MemberInfo : ICustomAttributeProvider
	{
		protected MemberInfo() { }

		// Asked through the interface the attribute type is not known where the question is asked, which is
		// what the compiler needs to answer it (see the class): only the attributes of a described method are there.
		object[] ICustomAttributeProvider.GetCustomAttributes(bool inherit) => GetCustomAttributes(inherit);

		object[] ICustomAttributeProvider.GetCustomAttributes(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			object[] all = GetCustomAttributes(inherit);
			int count = 0;
			foreach (object attribute in all)
			{
				if (attributeType.IsInstanceOfType(attribute)) ++count;
			}

			var matching = new object[count];
			count = 0;
			foreach (object attribute in all)
			{
				if (attributeType.IsInstanceOfType(attribute)) matching[count++] = attribute;
			}
			return matching;
		}

		bool ICustomAttributeProvider.IsDefined(Type attributeType, bool inherit)
		{
			return ((ICustomAttributeProvider)this).GetCustomAttributes(attributeType, inherit).Length != 0;
		}

		public abstract string Name { get; }

		/// <summary>The module that defines the member.</summary>
		public abstract Module Module { get; }

		/// <summary>
		/// All attributes of the member. Only a described method (<see cref="MethodBase"/>) has them; for every
		/// other member this throws NotSupportedException.
		/// </summary>
		public virtual object[] GetCustomAttributes(bool inherit)
		{
			throw new NotSupportedException("Custom attributes are not part of a compiled program; only the methods of delegates have theirs.");
		}

		/// <summary>The attributes of the given type; see the class for what is supported. The array is of the attribute type.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public extern object[] GetCustomAttributes(Type attributeType, bool inherit);

		[RuntimeIntrinsic(RuntimeIntrinsics.CustomAttributesOfType)]
		public extern bool IsDefined(Type attributeType, bool inherit);
	}

	/// <summary>
	/// Deviation from .NET: properties are not described. The class exists so that code that names it compiles
	/// (the JSON source generator asks for the property of every member it writes code for);
	/// <see cref="Type.GetProperty(string, BindingFlags, Binder?, Type?, Type[], ParameterModifier[]?)"/> finds nothing.
	/// </summary>
	public abstract class PropertyInfo : MemberInfo
	{
		protected PropertyInfo() { }
	}

	/// <summary>Deviation from .NET: constructors are not described; see <see cref="PropertyInfo"/>.</summary>
	public abstract class ConstructorInfo : MethodBase
	{
		protected ConstructorInfo() { }
	}

	/// <summary>Selects members by rules of its own. Never used by IL2X; it exists for the signatures that name it.</summary>
	public abstract class Binder
	{
		protected Binder() { }
	}

	public struct ParameterModifier
	{
	}

	/// <summary>What custom attributes can be asked of; see <see cref="MemberInfo"/> for which attributes there are.</summary>
	public interface ICustomAttributeProvider
	{
		object[] GetCustomAttributes(bool inherit);
		object[] GetCustomAttributes(Type attributeType, bool inherit);
		bool IsDefined(Type attributeType, bool inherit);
	}
}
