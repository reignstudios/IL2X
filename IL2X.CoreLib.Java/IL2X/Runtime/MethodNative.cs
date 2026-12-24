using System;
using System.Runtime.CompilerServices;
using IL2X.Java;
using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// The table of the methods delegates are made of, which System.Delegate.Method and DynamicInvoke are
	/// built on, and of the methods and constructors of the reflectable types (<see cref="ReflectionTable"/>).
	/// A program that calls <see cref="Find"/> has the methods of delegates in it, one that calls
	/// <see cref="MemberNative.MethodCount"/> those of the reflectable types (the compiler looks for calls
	/// of these methods); methods are named by their index in the table.
	/// </summary>
	internal static class MethodNative
	{
		// the flags of a method, as the compiler writes them (JavaReflection)
		internal const uint FlagStatic = 0x1;
		internal const uint FlagPublic = 0x2;
		internal const uint FlagConstructor = 0x4;

		/// <summary>A member of a reflectable type: bits 16 to 31 of the flags are its System.Reflection.MethodAttributes.</summary>
		internal const uint FlagMember = 0x8;

		/// <summary>A generic method without type arguments: it has nothing to call. Bits 8 to 15 of the flags are the number of its type parameters.</summary>
		internal const uint FlagGenericDefinition = 0x10;

		/// <summary>An instantiation of a generic method (see <see cref="GenericMethodNative"/>). Bits 8 to 15 of the flags are the number of its type arguments.</summary>
		internal const uint FlagGeneric = 0x20;

		internal static int TypeParameterCount(uint flags) => (int)((flags >> 8) & 0xFF);

		// the flags of a parameter
		internal const uint ParameterHasDefault = 0x1;
		internal const uint ParameterOptional = 0x2;
		internal const uint ParameterNullable = 0x4;
		internal const uint ParameterNotNull = 0x8;

		/// <summary>
		/// The index of the method a delegate with this function is made of, or -1 when the method is not
		/// described. A method is no value to the JVM: the function of a delegate is the one object of a
		/// class of the jar, and the table names that class.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(Function? function, object? target)
		{
			if (function == null) return -1;
			int targetType = target != null ? target.GetType()._handle : -1;
			return ReflectionTable.MethodOfFunction(Class.Of(function).GetName(), targetType);
		}

		internal static string Name(int index) => ReflectionTable.Methods[index][ReflectionTable.MethodName];
		internal static int DeclaringType(int index) => TableText.Int(ReflectionTable.Methods[index][ReflectionTable.MethodDeclaringType]);

		/// <summary>-1 for a type without a description.</summary>
		internal static int ReturnType(int index) => TableText.Int(ReflectionTable.Methods[index][ReflectionTable.MethodReturnType]);

		internal static uint Flags(int index) => ReflectionTable.FlagsOf(index);
		internal static int ParameterCount(int index) => ReflectionTable.ParameterTypesOf(index).Length;

		/// <summary>-1 for a type without a description.</summary>
		internal static int ParameterType(int index, int parameter) => ReflectionTable.ParameterTypesOf(index)[parameter];

		internal static string? ParameterName(int index, int parameter)
		{
			string[] names = TableText.Split(ReflectionTable.Methods[index][ReflectionTable.MethodParameterNames], ',');
			return parameter < names.Length && names[parameter].Length != 0 ? names[parameter] : null;
		}

		internal static uint ParameterFlags(int index, int parameter)
		{
			int[] flags = TableText.Ints(ReflectionTable.Methods[index][ReflectionTable.MethodParameterFlags]);
			return parameter < flags.Length ? (uint)flags[parameter] : 0;
		}

		/// <summary>The jar has code that calls the method with objects as arguments (<see cref="Invoke"/>).</summary>
		internal static bool Invoker(int index) => (TableText.Int(ReflectionTable.Methods[index][ReflectionTable.MethodHas]) & 1) != 0;

		/// <summary>Calls the method with objects as arguments: the code the compiler generated for it.</summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.invoke(ILjava/lang/Object;[Ljava/lang/Object;)Ljava/lang/Object;")]
		internal static extern object? Invoke(int index, object? target, object?[] arguments);

		/// <summary>
		/// The function a delegate of the method holds, or null for a method no delegate can be made of. Only
		/// a program that makes delegates of methods it only knows at run time (see <see cref="DelegateNative"/>)
		/// has it for the methods of its reflectable types.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.function(I)LIL2X/Function;")]
		internal static extern Function? Function(int index);

		/// <summary>
		/// The attributes of the method, the attributes of each parameter and the default values of the
		/// parameters, made by code the compiler generated; null when there are none.
		/// </summary>
		internal static object?[]?[]? Details(int index)
		{
			return (TableText.Int(ReflectionTable.Methods[index][ReflectionTable.MethodHas]) & 2) != 0 ? CreateDetails(index) : null;
		}

		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.details(I)[[Ljava/lang/Object;")]
		private static extern object?[]?[]? CreateDetails(int index);
	}
}
