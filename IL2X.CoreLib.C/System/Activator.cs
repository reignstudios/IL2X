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
	///   matches instead of the best one.
	/// - For a Type that is only known at run time, objects can be created of the types the program was
	///   published with as reflectable (--reflect, by name or as part of a named assembly): those keep all
	///   their constructors. For every other type NotSupportedException is thrown: a compiled program only
	///   contains the constructors that are called somewhere.
	/// - What a constructor throws is not wrapped in a TargetInvocationException.
	/// </summary>
	public static unsafe class Activator
	{
		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstance)]
		public static extern T CreateInstance<T>();

		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstanceOfType)]
		public static object? CreateInstance(Type type)
		{
			return CreateReflectable(type, null, false);
		}

		/// <summary>Creates an object with the constructor without parameters, which may be one that is not public when <paramref name="nonPublic"/> is set.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstanceOfType)]
		public static object? CreateInstance(Type type, bool nonPublic)
		{
			return CreateReflectable(type, null, nonPublic);
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.ActivatorCreateInstanceOfType)]
		public static object? CreateInstance(Type type, params object?[]? args)
		{
			return CreateReflectable(type, args, false);
		}

		/// <summary>A type that is only known at run time: the code that picks the constructor exists for the reflectable types of the program.</summary>
		private static object? CreateReflectable(Type type, object?[]? args, bool nonPublic)
		{
			if (type == null) throw new ArgumentNullException("type");
			delegate*<object?[]?, bool, object?> activator = IL2X.Runtime.ReflectionNative.TypeActivator(type._handle);
			if (activator == null)
			{
				throw new NotSupportedException("Activator.CreateInstance is only supported for a type that is known when the program is compiled (typeof(X)) or that the program was published with as reflectable (--reflect): '" + type.FullName + "'");
			}
			return activator(args, nonPublic);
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

	/// <summary>A field is used in a way it does not allow: a constant or a readonly static field is written.</summary>
	public class FieldAccessException : MemberAccessException
	{
		public FieldAccessException() : base("Attempted to access a field that is not accessible by the caller.") { }
		public FieldAccessException(string? message) : base(message) { }
		public FieldAccessException(string? message, Exception? inner) : base(message, inner) { }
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
