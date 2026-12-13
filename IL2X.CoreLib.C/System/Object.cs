using IL2X;
using IL2X.Runtime;

namespace System
{
	public class Object
	{
		public Object() { }

		~Object() { }

		/// <summary>The type of the object. See <see cref="Type"/> for what IL2X knows about types at run time.</summary>
		public unsafe Type GetType()
		{
			return RuntimeType.FromHandle(RuntimeNative.ObjectType(this));
		}

		/// <summary>Returns the full name of the runtime type (empty when type names are stripped from the build).</summary>
		public virtual unsafe string ToString()
		{
			return String.CreateFromUtf8(RuntimeNative.ObjectTypeName(this));
		}

		/// <summary>A new object of the same type with the same field values.</summary>
		protected object MemberwiseClone()
		{
			return RuntimeNative.ObjectClone(this);
		}

		public virtual bool Equals(object? obj)
		{
			return this == obj;
		}

		public virtual int GetHashCode()
		{
			return RuntimeNative.ObjectHashCode(this);
		}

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
