using IL2X;
using System.Runtime.CompilerServices;

namespace System.Runtime.Serialization
{
	/// <summary>
	/// What the serialization of .NET makes objects with. Deviation from .NET: only the two methods that make
	/// an object without running a constructor exist; see <see cref="RuntimeHelpers.GetUninitializedObject"/>
	/// for the types they work with.
	/// </summary>
	public static class FormatterServices
	{
		[RuntimeIntrinsic(RuntimeIntrinsics.GetUninitializedObject)]
		public static object GetUninitializedObject(Type type)
		{
			return RuntimeHelpers.GetUninitializedObject(type);
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.GetUninitializedObject)]
		public static object GetSafeUninitializedObject(Type type)
		{
			return RuntimeHelpers.GetUninitializedObject(type);
		}
	}
}
