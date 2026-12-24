using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// What a reference to an element of an array says about itself. A reference is an object on this target
	/// where it is handed on, and one to an element holds the array and the index: that is how the members of
	/// .NET that read several elements from a reference to the first (<c>Vector128.LoadUnsafe(ref values[i])</c>)
	/// work here, on the array and with its bounds checked.
	/// </summary>
	internal static class ElementRefs
	{
		/// <summary>The array the reference leads into: null for a reference to anything but an element of an array.</summary>
		[NativeExtern(NativeTarget.Java, "refarray")]
		internal static extern object? ArrayOf<T>(ref readonly T place);

		/// <summary>The index of the element the reference leads to.</summary>
		[NativeExtern(NativeTarget.Java, "refindex")]
		internal static extern int IndexOf<T>(ref readonly T place);

		/// <summary>The array the reference leads into, for a member that reads or writes several elements from there on.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static T[] Elements<T>(ref readonly T place)
		{
			if (ArrayOf(in place) is T[] elements) return elements;
			throw new NotSupportedException("A vector is read and written through a reference only where the reference leads to an element of an array (the Java target).");
		}
	}
}
