namespace IL2X.Java.Lang.Ref
{
	// Classes of java.lang.ref, as far as the core library uses them (see JavaClassAttribute).

	/// <summary>
	/// <c>java.lang.ref.WeakReference</c>: a reference that does not keep its object alive. The collector
	/// empties it when nothing else refers to the object, before the <c>finalize</c> of the object runs.
	/// </summary>
	[JavaClass("java/lang/ref/WeakReference")]
	internal sealed class JavaWeakReference
	{
		private JavaWeakReference() { }

		[NativeExtern(NativeTarget.Java, "new java/lang/ref/WeakReference(Ljava/lang/Object;)V")]
		internal static extern JavaWeakReference Create(object? target);

		/// <summary>A reference the collector puts into the queue when it has emptied it.</summary>
		[NativeExtern(NativeTarget.Java, "new java/lang/ref/WeakReference(Ljava/lang/Object;Ljava/lang/ref/ReferenceQueue;)V")]
		internal static extern JavaWeakReference Create(object? target, ReferenceQueue queue);

		[NativeExtern(NativeTarget.Java, "get")]
		internal extern object? Get();
	}

	/// <summary><c>java.lang.ref.ReferenceQueue</c>: the references the collector has emptied.</summary>
	[JavaClass("java/lang/ref/ReferenceQueue")]
	internal sealed class ReferenceQueue
	{
		private ReferenceQueue() { }

		[NativeExtern(NativeTarget.Java, "new java/lang/ref/ReferenceQueue")]
		internal static extern ReferenceQueue Create();

		/// <summary>The next reference of the queue, or null when it has none.</summary>
		[NativeExtern(NativeTarget.Java, "poll()Ljava/lang/ref/Reference;")]
		internal extern object? Poll();

		/// <summary>Waits for the next reference of the queue, for the given milliseconds at most; null when the time ran out.</summary>
		[NativeExtern(NativeTarget.Java, "remove(J)Ljava/lang/ref/Reference;")]
		internal extern object? Remove(long milliseconds);
	}
}
