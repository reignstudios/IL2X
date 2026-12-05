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
	}
}
