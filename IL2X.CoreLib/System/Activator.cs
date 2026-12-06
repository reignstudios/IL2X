using IL2X;

namespace System
{
	/// <summary>
	/// Creates objects of types that are not named where they are created.
	///
	/// Deviations from .NET: there is no reflection behind it.
	/// - <see cref="CreateInstance{T}"/> (what C# compiles 'new T()' to) is replaced by the construction of
	///   the type argument, which the compiler knows in every instantiation of generic code.
	/// - <see cref="CreateInstance(Type)"/> and <see cref="CreateInstance(Type, object[])"/> are supported
	///   where the type is typeof(X) at the call (also typeof(T) in generic code). The compiler generates the
	///   code that picks the public constructor whose parameters match the arguments; unlike .NET it does not
	///   convert arguments (an int is not passed to a long parameter) and takes the first constructor that
	///   matches instead of the best one. For a Type that is only known at run time NotSupportedException is
	///   thrown: a compiled program only contains the constructors that are called somewhere.
	/// </summary>
	public static class Activator
	{
		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstance)]
		public static extern T CreateInstance<T>();

		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstanceOfType)]
		public static object? CreateInstance(Type type)
		{
			if (type == null) throw new ArgumentNullException("type");
			throw new NotSupportedException("Activator.CreateInstance is only supported for a type that is known when the program is compiled (typeof(X)): '" + type.FullName + "'");
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstanceOfType)]
		public static object? CreateInstance(Type type, params object?[]? args)
		{
			if (type == null) throw new ArgumentNullException("type");
			throw new NotSupportedException("Activator.CreateInstance is only supported for a type that is known when the program is compiled (typeof(X)): '" + type.FullName + "'");
		}

		/// <summary>Called by the code the compiler generates when no public constructor takes the arguments.</summary>
		internal static object ThrowMissingConstructor(string typeName)
		{
			throw new MissingMethodException("Constructor on type '" + typeName + "' not found.");
		}
	}

	/// <summary>A member of a class is used in a way its accessibility does not allow.</summary>
	public class MemberAccessException : SystemException
	{
		public MemberAccessException() : base("Cannot access member.") { }
		public MemberAccessException(string? message) : base(message) { }
		public MemberAccessException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>A member that does not exist is used.</summary>
	public class MissingMemberException : MemberAccessException
	{
		public MissingMemberException() : base("Attempted to access a missing member.") { }
		public MissingMemberException(string? message) : base(message) { }
		public MissingMemberException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>A method or constructor that does not exist is called.</summary>
	public class MissingMethodException : MissingMemberException
	{
		public MissingMethodException() : base("Attempted to access a missing method.") { }
		public MissingMethodException(string? message) : base(message) { }
		public MissingMethodException(string? message, Exception? inner) : base(message, inner) { }
	}
}
