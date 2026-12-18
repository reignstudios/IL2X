namespace IL2X
{
	/// <summary>
	/// Emit targets a native mapping attribute can apply to.
	/// The numeric values are read back by IL2X.Core from attribute metadata, so they must stay stable.
	/// </summary>
	public enum NativeTarget
	{
		C = 0,
		Java = 1,
		JS = 2
	}
}
