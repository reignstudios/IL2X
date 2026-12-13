using System.Collections.Generic;
using IL2X.Runtime;

namespace System.Reflection
{
	/// <summary>
	/// A method or a constructor.
	///
	/// Deviation from .NET: IL2X keeps no metadata about the methods of types. The only methods a program can
	/// have a description of are the ones it makes delegates of: <see cref="Delegate.Method"/> returns it (the
	/// name, the return type, the parameters with their names, types, default values and attributes, and the
	/// attributes of the method), and <see cref="Invoke"/> calls the method. A program that never asks a
	/// delegate for its method carries none of this.
	///
	/// Not described, so that asking a delegate of them for its method throws NotSupportedException: methods of
	/// generic types and generic methods, and methods with by-ref, pointer or ref struct parameters. Attributes
	/// of the namespaces compilers use for themselves (System.Runtime.CompilerServices, System.Diagnostics) are
	/// not part of the description.
	/// </summary>
	public abstract class MethodBase : MemberInfo
	{
		protected MethodBase() { }

		public static bool operator ==(MethodBase? left, MethodBase? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(MethodBase? left, MethodBase? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();

		public abstract bool IsStatic { get; }
		public abstract bool IsPublic { get; }

		public abstract ParameterInfo[] GetParameters();

		/// <summary>
		/// Calls the method. Like .NET: null stands for the default value of a parameter of a value type, a
		/// number or enum value is widened to a parameter that is a larger number or an enum of one (an int
		/// for a long, a double or an enum of int), any other argument of another type than its parameter is
		/// refused with ArgumentException, and an exception of the method arrives in a TargetInvocationException.
		/// </summary>
		public abstract object? Invoke(object? obj, object?[]? parameters);

		public override Module Module => DeclaringType!.Module;
	}

	public abstract class MethodInfo : MethodBase
	{
		protected MethodInfo() { }

		public override MemberTypes MemberType => MemberTypes.Method;

		/// <summary>The type of what the method returns; typeof(void) when it returns nothing.</summary>
		public abstract Type ReturnType { get; }

		public static bool operator ==(MethodInfo? left, MethodInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(MethodInfo? left, MethodInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	/// <summary>A parameter of a described method (see <see cref="MethodBase"/>).</summary>
	public class ParameterInfo
	{
		protected ParameterInfo() { }

		/// <summary>The name; null when names are stripped from the build.</summary>
		public virtual string? Name => null;

		public virtual Type ParameterType => throw new NotSupportedException();

		/// <summary>The index of the parameter: 0 for the first one.</summary>
		public virtual int Position => 0;

		public virtual MemberInfo Member => throw new NotSupportedException();

		public virtual bool IsOptional => false;

		public virtual bool HasDefaultValue => false;

		/// <summary>The default value, or DBNull.Value when the parameter has none.</summary>
		public virtual object? DefaultValue => DBNull.Value;

		/// <summary>All attributes of the parameter.</summary>
		public virtual object[] GetCustomAttributes(bool inherit) => new object[0];

		/// <summary>The attributes of the given type or of a type derived from it. Deviation from .NET: the array is an object[] for every attribute type.</summary>
		public virtual object[] GetCustomAttributes(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			object[] all = GetCustomAttributes(inherit);
			int count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (attributeType.IsInstanceOfType(all[i])) ++count;
			}
			if (count == all.Length) return all;

			var result = new object[count];
			count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (attributeType.IsInstanceOfType(all[i])) result[count++] = all[i];
			}
			return result;
		}

		public virtual bool IsDefined(Type attributeType, bool inherit) => GetCustomAttributes(attributeType, inherit).Length != 0;

		/// <summary>Like .NET: "Int32 count", "System.String name".</summary>
		public override string ToString() => TypeText(ParameterType) + " " + Name;

		/// <summary>A type as signatures show it: the numbers and void by their short names.</summary>
		internal static string TypeText(Type type) => type.IsPrimitive || type == typeof(void) ? type.Name : type.ToString();
	}
}

namespace System
{
	/// <summary>The value that stands for "no value" where null is a value: the default value of a parameter that has none.</summary>
	public sealed partial class DBNull
	{
		public static readonly DBNull Value = new DBNull();

		private DBNull() { }

		public override string ToString() => string.Empty;
	}
}

namespace System.Reflection
{
	/// <summary>Thrown by <see cref="MethodBase.Invoke"/> and <see cref="Delegate.DynamicInvoke"/> around the exception of the called method.</summary>
	public sealed class TargetInvocationException : Exception
	{
		public TargetInvocationException(Exception? inner) : base("Exception has been thrown by the target of an invocation.", inner) { }
		public TargetInvocationException(string? message, Exception? inner) : base(message, inner) { }
	}

	public sealed class TargetParameterCountException : Exception
	{
		public TargetParameterCountException() : base("Parameter count mismatch.") { }
		public TargetParameterCountException(string? message) : base(message) { }
	}

	public sealed class TargetException : Exception
	{
		public TargetException() : base("Non-static method requires a target.") { }
		public TargetException(string? message) : base(message) { }
	}

	/// <summary>What the nullable annotations of C# say about a value.</summary>
	public enum NullabilityState
	{
		Unknown = 0,
		NotNull = 1,
		Nullable = 2
	}

	public sealed class NullabilityInfo
	{
		internal NullabilityInfo(Type type, NullabilityState state)
		{
			Type = type;
			ReadState = state;
			WriteState = state;
		}

		public Type Type { get; }
		public NullabilityState ReadState { get; }
		public NullabilityState WriteState { get; }
	}

	/// <summary>
	/// Reads nullable annotations. Deviation from .NET: only parameters of described methods can be asked
	/// about (see <see cref="MethodBase"/>), and only the parameter itself is described, not its type arguments.
	/// </summary>
	public sealed class NullabilityInfoContext
	{
		public NullabilityInfo Create(ParameterInfo parameterInfo)
		{
			if (parameterInfo == null) throw new ArgumentNullException("parameterInfo");

			Type type = parameterInfo.ParameterType;
			NullabilityState state;
			if (type.IsValueType) state = type.NullableUnderlyingType != null ? NullabilityState.Nullable : NullabilityState.NotNull;
			else if (parameterInfo is RuntimeParameterInfo described) state = described.Annotation;
			else state = NullabilityState.Unknown;
			return new NullabilityInfo(type, state);
		}
	}

	/// <summary>The one implementation of <see cref="MethodInfo"/>: an entry of the table of described methods.</summary>
	internal sealed unsafe class RuntimeMethodInfo : MethodInfo
	{
		private static readonly object s_lock = new object();
		private static Dictionary<int, RuntimeMethodInfo>? s_methods;

		private readonly int _index;
		private ParameterInfo[]? _parameters;

		private RuntimeMethodInfo(int index)
		{
			_index = index;
		}

		/// <summary>The description of the method a delegate with this function is made of; there is one object per method.</summary>
		internal static RuntimeMethodInfo OfFunction(delegate*<void> function)
		{
			int index = MethodNative.Find(function);
			if (index < 0)
			{
				throw new NotSupportedException("The method of this delegate is not described: it is a method of a generic type, a generic method, "
					+ "or a method with by-ref, pointer or ref struct parameters.");
			}

			lock (s_lock)
			{
				s_methods ??= new Dictionary<int, RuntimeMethodInfo>();
				if (!s_methods.TryGetValue(index, out RuntimeMethodInfo? method))
				{
					method = new RuntimeMethodInfo(index);
					s_methods.Add(index, method);
				}
				return method;
			}
		}

		public override string Name
		{
			get
			{
				byte* name = MethodNative.Name(_index);
				return name != null ? String.CreateFromUtf8(name) : string.Empty;
			}
		}

		public override Type? DeclaringType => RuntimeType.FromHandle(MethodNative.DeclaringType(_index));
		public override Type ReturnType => RuntimeType.FromHandle(MethodNative.ReturnType(_index));
		public override bool IsStatic => (MethodNative.Flags(_index) & MethodNative.FlagStatic) != 0;
		public override bool IsPublic => (MethodNative.Flags(_index) & MethodNative.FlagPublic) != 0;

		/// <summary>
		/// The attributes of the method (row 0), of each parameter (rows 1..n) and the default values (row n + 1);
		/// null without any. Like in .NET, every question gets attribute objects of its own.
		/// </summary>
		private object?[]?[]? Details
		{
			get
			{
				delegate*<object?[]?[]> create = MethodNative.Details(_index);
				return create != null ? create() : null;
			}
		}

		internal object[] Row(int row)
		{
			object?[]?[]? details = Details;
			object?[]? content = details != null ? details[row] : null;
			return content != null ? (object[])content : new object[0];
		}

		internal object? DefaultValue(int parameter)
		{
			object?[]?[]? details = Details;
			object?[]? defaults = details != null ? details[details.Length - 1] : null;
			return defaults != null ? defaults[parameter] : null;
		}

		/// <summary>All attributes of the method. (The attributes of one type cannot be asked for through MemberInfo; see there.)</summary>
		public override object[] GetCustomAttributes(bool inherit) => Row(0);

		public override ParameterInfo[] GetParameters()
		{
			ParameterInfo[]? parameters = _parameters;
			if (parameters == null)
			{
				parameters = new ParameterInfo[MethodNative.ParameterCount(_index)];
				for (int i = 0; i != parameters.Length; ++i) parameters[i] = new RuntimeParameterInfo(this, _index, i);
				_parameters = parameters;
			}
			return (ParameterInfo[])parameters.Clone();
		}

		public override object? Invoke(object? obj, object?[]? parameters)
		{
			int count = MethodNative.ParameterCount(_index);
			if ((parameters != null ? parameters.Length : 0) != count) throw new TargetParameterCountException();

			if (!IsStatic)
			{
				if (obj == null) throw new TargetException();
				if (!DeclaringType!.IsInstanceOfType(obj)) throw new TargetException("Object does not match target type.");
			}

			// the arguments as the method takes them; the array of the caller stays as it is
			var arguments = new object?[count];
			for (int i = 0; i != count; ++i)
			{
				arguments[i] = ConvertArgument(parameters![i], RuntimeType.FromHandle(MethodNative.ParameterType(_index, i)));
			}

			delegate*<object?, object?[], object?> invoker = MethodNative.Invoker(_index);
			try
			{
				return invoker(obj, arguments);
			}
			catch (Exception exception)
			{
				throw new TargetInvocationException(exception);
			}
		}

		/// <summary>
		/// A value as a parameter or field of the type takes it, like .NET reflection converts it: null is the
		/// default value of a value type, a number or enum value is widened; anything else of another type is refused.
		/// </summary>
		internal static object? ConvertArgument(object? argument, Type type)
		{
			Type? underlying = type.NullableUnderlyingType;
			if (argument == null) return type.IsValueType && underlying == null ? ZeroedValue(type) : null;
			if ((underlying ?? type).IsInstanceOfType(argument)) return argument;

			object? widened = underlying == null ? Widen(argument, type) : null;
			if (widened == null) throw new ArgumentException("Object of type '" + argument.GetType().FullName + "' cannot be converted to type '" + type.FullName + "'.");
			return widened;
		}

		// kinds of numbers, in the order of the table below
		private const int KindBoolean = 1, KindChar = 2, KindSByte = 3, KindByte = 4, KindInt16 = 5, KindUInt16 = 6, KindInt32 = 7, KindUInt32 = 8,
			KindInt64 = 9, KindUInt64 = 10, KindSingle = 11, KindDouble = 12;

		/// <summary>For each kind, the kinds a value of it widens to (bit n: kind n). The table of .NET reflection.</summary>
		private static readonly int[] s_widenings =
		{
			0,
			1 << KindBoolean,
			1 << KindChar | 1 << KindUInt16 | 1 << KindUInt32 | 1 << KindInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindSByte | 1 << KindInt16 | 1 << KindInt32 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindByte | 1 << KindChar | 1 << KindUInt16 | 1 << KindInt16 | 1 << KindUInt32 | 1 << KindInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindInt16 | 1 << KindInt32 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindUInt16 | 1 << KindChar | 1 << KindUInt32 | 1 << KindInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindInt32 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindUInt32 | 1 << KindUInt64 | 1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindUInt64 | 1 << KindSingle | 1 << KindDouble,
			1 << KindSingle | 1 << KindDouble,
			1 << KindDouble
		};

		/// <summary>The kind of number a type or the values of an enum are; 0 for every other type (and the numbers of native size).</summary>
		private static int NumberKind(Type type)
		{
			if (type.IsEnum) type = Enum.GetUnderlyingType(type);
			else if (!type.IsPrimitive) return 0;

			if (type == typeof(int)) return KindInt32;
			if (type == typeof(long)) return KindInt64;
			if (type == typeof(double)) return KindDouble;
			if (type == typeof(bool)) return KindBoolean;
			if (type == typeof(byte)) return KindByte;
			if (type == typeof(char)) return KindChar;
			if (type == typeof(short)) return KindInt16;
			if (type == typeof(uint)) return KindUInt32;
			if (type == typeof(ulong)) return KindUInt64;
			if (type == typeof(float)) return KindSingle;
			if (type == typeof(sbyte)) return KindSByte;
			if (type == typeof(ushort)) return KindUInt16;
			return 0;
		}

		/// <summary>The value as one of a wider type of numbers or of an enum of them, in a box; null when .NET does not convert it either.</summary>
		private static object? Widen(object value, Type target)
		{
			int from = NumberKind(value.GetType());
			int to = NumberKind(target);
			if (from == 0 || to == 0 || (s_widenings[from] & 1 << to) == 0) return null;

			bool isUnsigned = from == KindBoolean || from == KindChar || from == KindByte || from == KindUInt16 || from == KindUInt32 || from == KindUInt64;
			long bits = 0;
			double number;
			if (from == KindSingle) number = (float)value;
			else if (from == KindDouble) number = (double)value;
			else
			{
				bits = ReflectionNative.BoxedIntegerValue(value, !isUnsigned);
				number = isUnsigned ? (double)(ulong)bits : (double)bits;
			}

			// a number of 8 bytes holds every kind
			ulong memory = 0;
			void* address = &memory;
			switch (to)
			{
				case KindBoolean:
				case KindSByte:
				case KindByte:
					*(byte*)address = (byte)bits;
					break;
				case KindChar:
				case KindInt16:
				case KindUInt16:
					*(ushort*)address = (ushort)bits;
					break;
				case KindInt32:
				case KindUInt32:
					*(uint*)address = (uint)bits;
					break;
				case KindInt64:
				case KindUInt64:
					*(long*)address = bits;
					break;
				case KindSingle:
					*(float*)address = from == KindSingle ? (float)value : isUnsigned ? (float)(ulong)bits : (float)bits;
					break;
				default:
					*(double*)address = number;
					break;
			}
			return ReflectionNative.BoxBytes(target._handle, address, ReflectionNative.TypeValueSize(target._handle));
		}

		/// <summary>The default value of a value type in a box.</summary>
		private static object ZeroedValue(Type type)
		{
			int size = ReflectionNative.TypeValueSize(type._handle);
			byte* zeros = stackalloc byte[size > 0 ? size : 1];
			for (int i = 0; i < size; ++i) zeros[i] = 0;
			return ReflectionNative.BoxBytes(type._handle, zeros, size);
		}

		public override bool Equals(object? obj) => ReferenceEquals(this, obj);
		public override int GetHashCode() => _index;

		/// <summary>Like .NET: "System.String Greet(Int32, System.String)".</summary>
		public override string ToString()
		{
			var text = new System.Text.StringBuilder();
			text.Append(ParameterInfo.TypeText(ReturnType)).Append(' ').Append(Name).Append('(');
			int count = MethodNative.ParameterCount(_index);
			for (int i = 0; i != count; ++i)
			{
				if (i != 0) text.Append(", ");
				text.Append(ParameterInfo.TypeText(RuntimeType.FromHandle(MethodNative.ParameterType(_index, i))));
			}
			return text.Append(')').ToString();
		}
	}

	internal sealed unsafe class RuntimeParameterInfo : ParameterInfo
	{
		private readonly RuntimeMethodInfo _method;
		private readonly int _methodIndex;
		private readonly int _position;

		internal RuntimeParameterInfo(RuntimeMethodInfo method, int methodIndex, int position)
		{
			_method = method;
			_methodIndex = methodIndex;
			_position = position;
		}

		private uint Flags => MethodNative.ParameterFlags(_methodIndex, _position);

		public override string? Name
		{
			get
			{
				byte* name = MethodNative.ParameterName(_methodIndex, _position);
				return name != null ? String.CreateFromUtf8(name) : null;
			}
		}

		public override Type ParameterType => RuntimeType.FromHandle(MethodNative.ParameterType(_methodIndex, _position));
		public override int Position => _position;
		public override MemberInfo Member => _method;
		public override bool IsOptional => (Flags & MethodNative.ParameterOptional) != 0;
		public override bool HasDefaultValue => (Flags & MethodNative.ParameterHasDefault) != 0;
		public override object? DefaultValue => HasDefaultValue ? _method.DefaultValue(_position) : DBNull.Value;

		internal NullabilityState Annotation
		{
			get
			{
				uint flags = Flags;
				if ((flags & MethodNative.ParameterNullable) != 0) return NullabilityState.Nullable;
				return (flags & MethodNative.ParameterNotNull) != 0 ? NullabilityState.NotNull : NullabilityState.Unknown;
			}
		}

		public override object[] GetCustomAttributes(bool inherit) => _method.Row(_position + 1);
	}
}
