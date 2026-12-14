namespace System.Runtime.InteropServices.Marshalling
{
	// The attributes of the source-generated marshalling ([LibraryImport]). They are declarations only: the
	// source generator of the .NET SDK reads them when the program is compiled to IL, and what it writes is
	// ordinary code that calls the marshaller types.

	/// <summary>The situation a marshaller type is for.</summary>
	public enum MarshalMode
	{
		Default,
		ManagedToUnmanagedIn,
		ManagedToUnmanagedRef,
		ManagedToUnmanagedOut,
		UnmanagedToManagedIn,
		UnmanagedToManagedRef,
		UnmanagedToManagedOut,
		ElementIn,
		ElementRef,
		ElementOut
	}

	/// <summary>Says on a marshaller type which managed type it converts, in which situation, with which type.</summary>
	[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, AllowMultiple = true)]
	public sealed class CustomMarshallerAttribute : Attribute
	{
		public CustomMarshallerAttribute(Type managedType, MarshalMode marshalMode, Type marshallerType)
		{
			ManagedType = managedType;
			MarshalMode = marshalMode;
			MarshallerType = marshallerType;
		}

		public Type ManagedType { get; }
		public MarshalMode MarshalMode { get; }
		public Type MarshallerType { get; }

		/// <summary>Stands for the type argument of a generic marshaller where the managed type is named.</summary>
		public struct GenericPlaceholder
		{
		}
	}

	/// <summary>Names the marshaller of a parameter or return value, or where the number of its elements is found.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.ReturnValue, AllowMultiple = true)]
	public sealed class MarshalUsingAttribute : Attribute
	{
		/// <summary>The value of <see cref="CountElementName"/> that means the return value of the method.</summary>
		public const string ReturnsCountValue = "return-value";

		public MarshalUsingAttribute() { CountElementName = string.Empty; }
		public MarshalUsingAttribute(Type nativeType) : this() { NativeType = nativeType; }

		public Type? NativeType { get; }
		public string CountElementName { get; set; }
		public int ConstantElementCount { get; set; }
		public int ElementIndirectionDepth { get; set; }
	}

	/// <summary>Names the marshaller of a type wherever the type is passed to native code.</summary>
	[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class | AttributeTargets.Enum | AttributeTargets.Interface | AttributeTargets.Delegate)]
	public sealed class NativeMarshallingAttribute : Attribute
	{
		public NativeMarshallingAttribute(Type nativeType) { NativeType = nativeType; }
		public Type NativeType { get; }
	}

	/// <summary>Marks a marshaller of a collection whose elements lie one after another in memory.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
	public sealed class ContiguousCollectionMarshallerAttribute : Attribute
	{
	}
}
