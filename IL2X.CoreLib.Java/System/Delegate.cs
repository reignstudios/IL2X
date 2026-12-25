using IL2X;
using IL2X.Java;

namespace IL2X.Java
{
	/// <summary>
	/// A method as an object: the class <c>IL2X/Function</c> of the jar. The compiler writes it, and a class
	/// derived from it for each method a delegate is made of; a delegate calls its function with its target.
	/// </summary>
	[JavaClass("IL2X/Function")]
	internal abstract class Function
	{
		private Function() { }
	}
}

namespace System
{
	/// <summary>
	/// A method that can be called, with the object it is called on.
	///
	/// The constructor and the Invoke method of a delegate type are written by the compiler: the constructor
	/// stores the target and the function, and Invoke calls the function with the target, or the delegates
	/// of the list in order when the delegate was made by <see cref="Combine(Delegate?, Delegate?)"/>.
	/// </summary>
	public abstract class Delegate
	{
		internal object? _target;
		internal Function? _function;

		// a delegate that calls several methods: the delegates it calls, each with one method. The fields
		// above are then those of the last one.
		internal Delegate[]? _invocationList;

		public object? Target => _invocationList != null ? _invocationList[_invocationList.Length - 1]._target : _target;

		/// <summary>The delegate calls one method.</summary>
		public bool HasSingleTarget => _invocationList == null;

		/// <summary>A new delegate of the class of <paramref name="like"/>, with nothing set. The compiler writes the method.</summary>
		[NativeExtern(NativeTarget.Java, "virtual System/Delegate.$new()LSystem/Delegate;")]
		private static extern Delegate New(Delegate like);

		/// <summary>
		/// The method the delegate calls; the last one of a combined delegate. A program that uses this carries
		/// descriptions of the methods it makes delegates of; see System.Reflection.MethodBase for the methods
		/// that have none, for which this throws NotSupportedException.
		/// </summary>
		public System.Reflection.MethodInfo Method
		{
			get
			{
				Delegate single = _invocationList != null ? _invocationList[_invocationList.Length - 1] : this;
				return System.Reflection.RuntimeMethodInfo.OfFunction(single._function, single._target);
			}
		}

		/// <summary>
		/// Calls the methods of the delegate with arguments that are objects and returns what the last one
		/// returns. Like .NET, an exception of a method arrives in a TargetInvocationException.
		/// </summary>
		public object? DynamicInvoke(params object?[]? args)
		{
			if (_invocationList == null) return System.Reflection.RuntimeMethodInfo.OfFunction(_function, _target).InvokeBound(_target, args);

			object? result = null;
			for (int i = 0; i != _invocationList.Length; ++i) result = _invocationList[i].DynamicInvoke(args);
			return result;
		}

		/// <summary>A delegate of the type that calls the method; see System.Reflection.MethodInfo.CreateDelegate(Type).</summary>
		public static Delegate CreateDelegate(Type type, System.Reflection.MethodInfo method)
		{
			if (type is null) throw new ArgumentNullException("type");
			if (method is null) throw new ArgumentNullException("method");
			return method.CreateDelegate(type);
		}

		/// <summary>A delegate of the type that calls the method on the object; see System.Reflection.MethodInfo.CreateDelegate(Type, object).</summary>
		public static Delegate CreateDelegate(Type type, object? firstArgument, System.Reflection.MethodInfo method)
		{
			if (type is null) throw new ArgumentNullException("type");
			if (method is null) throw new ArgumentNullException("method");
			return method.CreateDelegate(type, firstArgument);
		}

		/// <summary>Like <see cref="CreateDelegate(Type, System.Reflection.MethodInfo)"/>; null instead of an ArgumentException when the method does not fit and that is asked for.</summary>
		public static Delegate? CreateDelegate(Type type, System.Reflection.MethodInfo method, bool throwOnBindFailure)
		{
			return CreateDelegate(type, null, method, throwOnBindFailure);
		}

		public static Delegate? CreateDelegate(Type type, object? firstArgument, System.Reflection.MethodInfo method, bool throwOnBindFailure)
		{
			if (type is null) throw new ArgumentNullException("type");
			if (method is null) throw new ArgumentNullException("method");
			if (throwOnBindFailure) return method.CreateDelegate(type, firstArgument);
			if (!ReferenceEquals(type.BaseType, typeof(MulticastDelegate))) throw new ArgumentException("Type must derive from Delegate.", "type");
			try
			{
				return method.CreateDelegate(type, firstArgument);
			}
			catch (ArgumentException)
			{
				return null;
			}
		}

		public virtual Delegate[] GetInvocationList()
		{
			if (_invocationList == null) return new Delegate[] { this };

			var result = new Delegate[_invocationList.Length];
			for (int i = 0; i != result.Length; ++i) result[i] = _invocationList[i];
			return result;
		}

		private static bool SameType(Delegate a, Delegate b) => (object)IL2X.Java.Lang.Class.Of(a) == IL2X.Java.Lang.Class.Of(b);

		/// <summary>A delegate that calls the methods of both delegates, those of <paramref name="a"/> first.</summary>
		public static Delegate? Combine(Delegate? a, Delegate? b)
		{
			if (a == null) return b;
			if (b == null) return a;
			if (!SameType(a, b)) throw new ArgumentException("The delegates are of different types.");

			int countA = a._invocationList != null ? a._invocationList.Length : 1;
			int countB = b._invocationList != null ? b._invocationList.Length : 1;
			var list = new Delegate[countA + countB];
			if (a._invocationList != null)
			{
				for (int i = 0; i != countA; ++i) list[i] = a._invocationList[i];
			}
			else
			{
				list[0] = a;
			}
			if (b._invocationList != null)
			{
				for (int i = 0; i != countB; ++i) list[countA + i] = b._invocationList[i];
			}
			else
			{
				list[countA] = b;
			}
			return a.WithInvocationList(list);
		}

		public static Delegate? Combine(params Delegate?[]? delegates)
		{
			if (delegates == null) return null;
			Delegate? result = null;
			for (int i = 0; i != delegates.Length; ++i) result = Combine(result, delegates[i]);
			return result;
		}

		/// <summary>The source without the last occurrence of the methods of <paramref name="value"/>; null when nothing is left.</summary>
		public static Delegate? Remove(Delegate? source, Delegate? value)
		{
			if (source == null) return null;
			if (value == null) return source;
			if (!SameType(source, value)) throw new ArgumentException("The delegates are of different types.");

			if (source._invocationList == null)
			{
				return value._invocationList == null && source.EqualsSingle(value) ? null : source;
			}

			var list = source._invocationList;
			int valueCount = value._invocationList != null ? value._invocationList.Length : 1;
			for (int start = list.Length - valueCount; start >= 0; --start)
			{
				bool match = true;
				for (int i = 0; i != valueCount && match; ++i)
				{
					Delegate item = value._invocationList != null ? value._invocationList[i] : value;
					match = list[start + i].EqualsSingle(item);
				}
				if (!match) continue;

				int remaining = list.Length - valueCount;
				if (remaining == 0) return null;
				if (remaining == 1) return list[start == 0 ? valueCount : 0];

				var shorter = new Delegate[remaining];
				for (int i = 0; i != start; ++i) shorter[i] = list[i];
				for (int i = start; i != remaining; ++i) shorter[i] = list[i + valueCount];
				return source.WithInvocationList(shorter);
			}
			return source;
		}

		public static Delegate? RemoveAll(Delegate? source, Delegate? value)
		{
			Delegate? result = source;
			while (true)
			{
				Delegate? next = Remove(result, value);
				if (ReferenceEquals(next, result)) return result;
				result = next;
			}
		}

		/// <summary>A delegate of the type of this one that calls the delegates of the list.</summary>
		private Delegate WithInvocationList(Delegate[] list)
		{
			Delegate result = New(this);
			Delegate last = list[list.Length - 1];
			result._target = last._target;
			result._function = last._function;
			result._invocationList = list;
			return result;
		}

		// A method has one function object for each form of delegate it is called by, so two delegates of one
		// type with the same method have the same function.
		private bool EqualsSingle(Delegate other)
		{
			return other._target == _target && (object?)other._function == _function;
		}

		public override bool Equals(object? obj)
		{
			if (obj is not Delegate other || !SameType(other, this)) return false;
			if (_invocationList == null) return other._invocationList == null && EqualsSingle(other);
			if (other._invocationList == null || other._invocationList.Length != _invocationList.Length) return false;

			for (int i = 0; i != _invocationList.Length; ++i)
			{
				if (!_invocationList[i].EqualsSingle(other._invocationList[i])) return false;
			}
			return true;
		}

		public override int GetHashCode()
		{
			return _target != null ? _target.GetHashCode() : 0;
		}

		public static bool operator ==(Delegate? d1, Delegate? d2)
		{
			if (d2 is null) return d1 is null;
			return ReferenceEquals(d1, d2) || d2.Equals(d1);
		}

		public static bool operator !=(Delegate? d1, Delegate? d2) => !(d1 == d2);
	}

	public abstract class MulticastDelegate : Delegate
	{
		public static bool operator ==(MulticastDelegate? d1, MulticastDelegate? d2)
		{
			if (d2 is null) return d1 is null;
			return ReferenceEquals(d1, d2) || d2.Equals(d1);
		}

		public static bool operator !=(MulticastDelegate? d1, MulticastDelegate? d2) => !(d1 == d2);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	public delegate void Action();
	public delegate void Action<in T>(T obj);
	public delegate void Action<in T1, in T2>(T1 arg1, T2 arg2);
	public delegate void Action<in T1, in T2, in T3>(T1 arg1, T2 arg2, T3 arg3);
	public delegate void Action<in T1, in T2, in T3, in T4>(T1 arg1, T2 arg2, T3 arg3, T4 arg4);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, in T14>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, in T14, in T15>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15);
	public delegate void Action<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, in T14, in T15, in T16>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15, T16 arg16);

	public delegate TResult Func<out TResult>();
	public delegate TResult Func<in T, out TResult>(T arg);
	public delegate TResult Func<in T1, in T2, out TResult>(T1 arg1, T2 arg2);
	public delegate TResult Func<in T1, in T2, in T3, out TResult>(T1 arg1, T2 arg2, T3 arg3);
	public delegate TResult Func<in T1, in T2, in T3, in T4, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, in T14, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, in T14, in T15, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15);
	public delegate TResult Func<in T1, in T2, in T3, in T4, in T5, in T6, in T7, in T8, in T9, in T10, in T11, in T12, in T13, in T14, in T15, in T16, out TResult>(T1 arg1, T2 arg2, T3 arg3, T4 arg4, T5 arg5, T6 arg6, T7 arg7, T8 arg8, T9 arg9, T10 arg10, T11 arg11, T12 arg12, T13 arg13, T14 arg14, T15 arg15, T16 arg16);

	public delegate bool Predicate<in T>(T obj);
	public delegate int Comparison<in T>(T x, T y);
	public delegate TOutput Converter<in TInput, out TOutput>(TInput input);

	/// <summary>Base class of the data of an event; itself the data of an event that has none.</summary>
	public class EventArgs
	{
		/// <summary>The value to pass for an event without data.</summary>
		public static readonly EventArgs Empty = new EventArgs();

		public EventArgs() { }
	}

	public delegate void EventHandler(object? sender, EventArgs e);
	public delegate void EventHandler<TEventArgs>(object? sender, TEventArgs e);
}
