namespace System.Linq.Expressions
{
	/// <summary>
	/// Deviation from .NET: there are no expression trees, which are code that is put together and compiled
	/// while the program runs. What this class has are the methods that find the Func or Action type of a
	/// list of types, which code that binds methods by reflection uses
	/// (System.Reflection.MethodInfo.CreateDelegate). They find the types the program has: an instantiation
	/// of a generic type exists when the program uses it or was published with it as reflectable
	/// (--reflect "System.Func&lt;System.String,System.Int32&gt;"), see <see cref="Type.MakeGenericType"/>.
	/// </summary>
	public abstract class Expression
	{
		private Expression() { }

		/// <summary>The Func type with these type arguments, the last of which is what it returns.</summary>
		public static Type GetFuncType(params Type[]? typeArgs)
		{
			Check(typeArgs);
			if (!TryGetFuncType(typeArgs!, out Type? result)) throw new ArgumentException("An incorrect number of type arguments were specified for the declaration of a Func type.", "typeArgs");
			return result!;
		}

		/// <summary>The Action type with these type arguments.</summary>
		public static Type GetActionType(params Type[]? typeArgs)
		{
			Check(typeArgs);
			if (!TryGetActionType(typeArgs!, out Type? result)) throw new ArgumentException("An incorrect number of type arguments were specified for the declaration of an Action type.", "typeArgs");
			return result!;
		}

		/// <summary>
		/// The Action type for a list of types that ends with typeof(void), the Func type for every other.
		/// Deviation from .NET: NotSupportedException for more types than the Func and Action types have
		/// type parameters and for types that cannot be type arguments (by reference, pointers), for which
		/// .NET makes up a new delegate type.
		/// </summary>
		public static Type GetDelegateType(params Type[] typeArgs)
		{
			Check(typeArgs);
			if (typeArgs.Length == 0) throw new ArgumentException("Non-empty collection required", "typeArgs");

			Type? result;
			if (ReferenceEquals(typeArgs[typeArgs.Length - 1], typeof(void)))
			{
				var parameters = new Type[typeArgs.Length - 1];
				for (int i = 0; i != parameters.Length; ++i) parameters[i] = typeArgs[i];
				if (TryGetActionType(parameters, out result)) return result!;
			}
			else if (TryGetFuncType(typeArgs, out result))
			{
				return result!;
			}
			throw new NotSupportedException("There is no Func or Action type for these types, and a program cannot make up a delegate type while it runs.");
		}

		public static bool TryGetFuncType(Type[] typeArgs, out Type? funcType)
		{
			if (typeArgs is null) throw new ArgumentNullException("typeArgs");
			funcType = null;
			if (!CanBeArguments(typeArgs)) return false;

			Type? definition = typeArgs.Length switch
			{
				1 => typeof(Func<>),
				2 => typeof(Func<,>),
				3 => typeof(Func<,,>),
				4 => typeof(Func<,,,>),
				5 => typeof(Func<,,,,>),
				6 => typeof(Func<,,,,,>),
				7 => typeof(Func<,,,,,,>),
				8 => typeof(Func<,,,,,,,>),
				9 => typeof(Func<,,,,,,,,>),
				10 => typeof(Func<,,,,,,,,,>),
				11 => typeof(Func<,,,,,,,,,,>),
				12 => typeof(Func<,,,,,,,,,,,>),
				13 => typeof(Func<,,,,,,,,,,,,>),
				14 => typeof(Func<,,,,,,,,,,,,,>),
				15 => typeof(Func<,,,,,,,,,,,,,,>),
				16 => typeof(Func<,,,,,,,,,,,,,,,>),
				17 => typeof(Func<,,,,,,,,,,,,,,,,>),
				_ => null
			};
			if (definition is null) return false;
			funcType = definition.MakeGenericType(typeArgs);
			return true;
		}

		public static bool TryGetActionType(Type[] typeArgs, out Type? actionType)
		{
			if (typeArgs is null) throw new ArgumentNullException("typeArgs");
			actionType = null;
			if (!CanBeArguments(typeArgs)) return false;

			Type? definition = typeArgs.Length switch
			{
				0 => typeof(Action),
				1 => typeof(Action<>),
				2 => typeof(Action<,>),
				3 => typeof(Action<,,>),
				4 => typeof(Action<,,,>),
				5 => typeof(Action<,,,,>),
				6 => typeof(Action<,,,,,>),
				7 => typeof(Action<,,,,,,>),
				8 => typeof(Action<,,,,,,,>),
				9 => typeof(Action<,,,,,,,,>),
				10 => typeof(Action<,,,,,,,,,>),
				11 => typeof(Action<,,,,,,,,,,>),
				12 => typeof(Action<,,,,,,,,,,,>),
				13 => typeof(Action<,,,,,,,,,,,,>),
				14 => typeof(Action<,,,,,,,,,,,,,>),
				15 => typeof(Action<,,,,,,,,,,,,,,>),
				16 => typeof(Action<,,,,,,,,,,,,,,,>),
				_ => null
			};
			if (definition is null) return false;
			actionType = typeArgs.Length == 0 ? definition : definition.MakeGenericType(typeArgs);
			return true;
		}

		private static void Check(Type[]? typeArgs)
		{
			if (typeArgs is null) throw new ArgumentNullException("typeArgs");
			for (int i = 0; i != typeArgs.Length; ++i)
			{
				if (typeArgs[i] is null) throw new ArgumentNullException("typeArgs");
			}
		}

		/// <summary>Types that are passed by reference, pointers and void cannot be type arguments.</summary>
		private static bool CanBeArguments(Type[] typeArgs)
		{
			for (int i = 0; i != typeArgs.Length; ++i)
			{
				Type type = typeArgs[i];
				if (type is null || type.IsByRef || type.IsPointer || ReferenceEquals(type, typeof(void))) return false;
			}
			return true;
		}
	}
}
