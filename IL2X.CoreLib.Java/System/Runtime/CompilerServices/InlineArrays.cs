namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// Makes a struct with one field an array of that field: the struct holds the field
	/// <see cref="Length"/> times, one after the other. The C# compiler reaches the elements through the
	/// address of the struct; IL2X lays the struct out accordingly (see CTypeEmitter).
	///
	/// Deviation from .NET: Equals and GetHashCode of such a struct only look at its first element.
	/// </summary>
	[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false)]
	public sealed class InlineArrayAttribute : Attribute
	{
		public InlineArrayAttribute(int length)
		{
			Length = length;
		}

		public int Length { get; }
	}

	// The buffers the C# compiler puts the arguments of a 'params ReadOnlySpan<T>' parameter into.

	[InlineArray(2)]
	public struct InlineArray2<T>
	{
		private T t;
	}

	[InlineArray(3)]
	public struct InlineArray3<T>
	{
		private T t;
	}

	[InlineArray(4)]
	public struct InlineArray4<T>
	{
		private T t;
	}

	[InlineArray(5)]
	public struct InlineArray5<T>
	{
		private T t;
	}

	[InlineArray(6)]
	public struct InlineArray6<T>
	{
		private T t;
	}

	[InlineArray(7)]
	public struct InlineArray7<T>
	{
		private T t;
	}

	[InlineArray(8)]
	public struct InlineArray8<T>
	{
		private T t;
	}

	[InlineArray(9)]
	public struct InlineArray9<T>
	{
		private T t;
	}

	[InlineArray(10)]
	public struct InlineArray10<T>
	{
		private T t;
	}

	[InlineArray(11)]
	public struct InlineArray11<T>
	{
		private T t;
	}

	[InlineArray(12)]
	public struct InlineArray12<T>
	{
		private T t;
	}

	[InlineArray(13)]
	public struct InlineArray13<T>
	{
		private T t;
	}

	[InlineArray(14)]
	public struct InlineArray14<T>
	{
		private T t;
	}

	[InlineArray(15)]
	public struct InlineArray15<T>
	{
		private T t;
	}

	[InlineArray(16)]
	public struct InlineArray16<T>
	{
		private T t;
	}
}
