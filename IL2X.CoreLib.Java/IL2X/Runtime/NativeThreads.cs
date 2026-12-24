namespace IL2X.Runtime
{
	/// <summary>
	/// On the targets with native code: what is done for threads native code started. A program of this
	/// target has no native code, so the class is empty; it is here because the compiler asks every core
	/// library for it by name.
	/// </summary>
	internal static class NativeThreads
	{
	}

	/// <summary>
	/// On the other targets: how objects are asked which interfaces they can be used through
	/// (IDynamicInterfaceCastable), which this target does not have. Here for the same reason. The compiler
	/// makes the static constructor part of a program that creates objects of a class with that interface,
	/// and the emitter refuses such a program (JavaEmitter), so the constructor never runs.
	/// </summary>
	internal static class DynamicCasts
	{
		static DynamicCasts()
		{
		}
	}
}
