using System;

namespace IL2X
{
	/// <summary>
	/// Marks a method whose implementation is supplied by the compiler instead of IL.
	/// <see cref="Name"/> identifies the intrinsic; see <see cref="RuntimeIntrinsics"/>.
	/// </summary>
	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
	public sealed class RuntimeIntrinsicAttribute : Attribute
	{
		public RuntimeIntrinsicAttribute(string name)
		{
			Name = name;
		}

		public string Name { get; }
	}

	/// <summary>Intrinsic identifiers shared between IL2X.CoreLib and IL2X.Core.</summary>
	public static class RuntimeIntrinsics
	{
		/// <summary><c>int Array.Length</c>: length of a single dimensional array.</summary>
		public const string ArrayLength = "Array.Length";

		/// <summary><c>string String.FastAllocateString(int)</c>: allocates a zeroed string of the given length.</summary>
		public const string StringAllocate = "String.Allocate";

		/// <summary><c>void RuntimeHelpers.InitializeArray(Array, RuntimeFieldHandle)</c>.</summary>
		public const string InitializeArray = "RuntimeHelpers.InitializeArray";

		// ---- constants of the SIMD permutation being compiled ----
		// Calls to these become constants while IL is lowered, so the code of the branch that is not taken is
		// never compiled (it may use instructions the permutation does not have).

		/// <summary><c>bool IsSupported</c> of a class marked with <see cref="InstructionSetAttribute"/>.</summary>
		public const string InstructionSetIsSupported = "InstructionSet.IsSupported";

		/// <summary><c>bool Vector128.IsHardwareAccelerated</c>.</summary>
		public const string Vector128IsHardwareAccelerated = "Vector128.IsHardwareAccelerated";

		/// <summary><c>bool Vector256.IsHardwareAccelerated</c>.</summary>
		public const string Vector256IsHardwareAccelerated = "Vector256.IsHardwareAccelerated";

		/// <summary><c>bool Vector512.IsHardwareAccelerated</c>.</summary>
		public const string Vector512IsHardwareAccelerated = "Vector512.IsHardwareAccelerated";

		/// <summary><c>bool Vector.IsHardwareAccelerated</c>.</summary>
		public const string VectorIsHardwareAccelerated = "Vector.IsHardwareAccelerated";

		/// <summary><c>int Count</c> of a generic struct marked with <see cref="NativeVectorAttribute"/>: its size divided by the size of T.</summary>
		public const string VectorCount = "Vector.Count";

		/// <summary><c>bool IsSupported</c> of a generic vector struct: T is one of the primitive numeric types.</summary>
		public const string VectorIsSupported = "Vector.IsSupported";

		// ---- type tests of generic code ----
		// 'typeof(T) == typeof(float)' is a constant in every instantiation. Types have no representation at run
		// time (there is no reflection), so these calls must fold; anything else is reported as an error.

		/// <summary><c>Type Type.GetTypeFromHandle(RuntimeTypeHandle)</c>.</summary>
		public const string TypeFromHandle = "Type.GetTypeFromHandle";

		/// <summary><c>bool Type.op_Equality(Type, Type)</c>.</summary>
		public const string TypeEquals = "Type.op_Equality";

		/// <summary><c>bool Type.op_Inequality(Type, Type)</c>.</summary>
		public const string TypeNotEquals = "Type.op_Inequality";
	}
}
