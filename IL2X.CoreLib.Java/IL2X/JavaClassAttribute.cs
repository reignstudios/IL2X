using System;

namespace IL2X
{
	/// <summary>
	/// The type is a class or an interface of Java: the compiler writes no class for it, and a variable of the
	/// type is a variable of that Java class. <see cref="Name"/> is the name the JVM has for it
	/// (<c>java/io/PrintStream</c>).
	///
	/// A member the class of Java has is declared <c>extern</c> with
	/// <c>[NativeExtern(NativeTarget.Java, "...")]</c>. The text names what the JVM is asked for:
	///
	///   <c>"length"</c>                          a method of the class of this type; of the object when the
	///                                          member is an instance member, a static method otherwise
	///   <c>"java/lang/Math.sqrt"</c>             a static method of another class; an instance member passes
	///                                          its object as the first argument
	///   <c>"virtual java/lang/String.concat"</c>  an instance method called on the first argument
	///   <c>"interface java/util/List.size"</c>   the same for a method of an interface
	///   <c>"new java/lang/StringBuilder"</c>     a constructor: the object is created and returned
	///   <c>"getstatic java/lang/System.out"</c>  a static field (also <c>putstatic</c>, <c>getfield</c>, <c>putfield</c>)
	///   <c>"unsafe"</c>                          no member of Java: a member of .NET that only works on memory;
	///                                          a call of it is unsafe code, which the target does not compile
	///   <c>"unbox"</c>                           no member of Java: the unbox instruction of IL as a method
	///                                          (Unsafe.Unbox), written as that instruction where it is called
	///   <c>"refarray"</c>, <c>"refindex"</c>       no member of Java: the array a reference leads into and the
	///                                          index of its element (null and 0 for a reference to anything
	///                                          but an element of an array); IL2X.Runtime.ElementRefs
	///
	/// The types the JVM is told are those of the declaration (a <c>string</c> is a <c>java.lang.String</c>, an
	/// <c>int[]</c> an <c>int[]</c>). Where Java declares other types, they follow the name:
	/// <c>"java/lang/Integer.toString(I)Ljava/lang/String;"</c>.
	///
	/// A member with a body is code of IL2X like any other. It cannot be a method of the Java class, so it is a
	/// static method of a class of its own that takes the object as its first argument; for that reason such a
	/// type cannot override a virtual method with a body, and it has no instance fields.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = false)]
	internal sealed class JavaClassAttribute : Attribute
	{
		public JavaClassAttribute(string name)
		{
			Name = name;
		}

		public string Name { get; }
	}

	/// <summary>
	/// The class the compiler writes for this type derives from a class of Java in place of
	/// <c>java.lang.Object</c>: System.Exception is a <c>java.lang.RuntimeException</c>, which is what lets
	/// the JVM throw it.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	internal sealed class JavaSuperclassAttribute : Attribute
	{
		public JavaSuperclassAttribute(string name)
		{
			Name = name;
		}

		public string Name { get; }
	}
}
