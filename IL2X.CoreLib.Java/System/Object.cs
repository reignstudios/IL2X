using IL2X;

namespace System
{
	/// <summary>
	/// System.Object is <c>java.lang.Object</c>: every object of a program, a string, an array and an object of
	/// Java are objects of it. Its three virtual methods are the three of Java, so a class that overrides one
	/// is asked by Java code as well (a hash table of Java, the text of an exception nothing caught).
	///
	/// Deviation from .NET: a type that does not override them gets what Java says for arrays and for objects
	/// of Java. The classes of a program get the name of their type from ToString, as in .NET.
	/// </summary>
	[JavaClass("java/lang/Object")]
	public class Object
	{
		public Object() { }

		/// <summary>
		/// What a class with a finalizer (~T) overrides. Finalizers are not run on the Java target yet; the
		/// method is here because the compiler looks for it in every core library.
		/// </summary>
		~Object() { }

		/// <summary>The type of the object. See <see cref="Type"/> for what a type knows on this target.</summary>
		public Type GetType() => RuntimeType.Of(this);

		/// <summary>
		/// A new object of the same type with the same field values. Every class of a program that calls
		/// this can make such a copy of its objects (the method <c>$clone</c> the compiler writes); a field of
		/// a struct type gets a value of its own.
		/// </summary>
		protected object MemberwiseClone() => Cloned(this);

		[NativeExtern(NativeTarget.Java, "interface IL2X/Cloned.$clone()Ljava/lang/Object;")]
		private static extern object Cloned(object value);

		[NativeExtern(NativeTarget.Java, "toString")]
		public extern virtual string? ToString();

		[NativeExtern(NativeTarget.Java, "equals")]
		public extern virtual bool Equals(object? obj);

		[NativeExtern(NativeTarget.Java, "hashCode")]
		public extern virtual int GetHashCode();

		public static bool Equals(object? objA, object? objB)
		{
			if (objA == objB) return true;
			if (objA == null || objB == null) return false;
			return objA.Equals(objB);
		}

		public static bool ReferenceEquals(object? objA, object? objB)
		{
			return objA == objB;
		}
	}
}
