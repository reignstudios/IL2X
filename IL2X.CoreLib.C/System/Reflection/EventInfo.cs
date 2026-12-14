namespace System.Reflection
{
	/// <summary>
	/// An event of a type.
	/// Deviation from .NET: only the types a program was published with as reflectable (--reflect) have their
	/// events, in a program that asks a type for them (<see cref="Type.GetEvents(BindingFlags)"/> and the
	/// searches by name); such a program keeps the methods of those types as well, which the methods that
	/// add and remove handlers are (see <see cref="MethodBase"/>). A type that is not reflectable has no
	/// events to find. There is no method that raises an event, and there are no other methods of it.
	/// </summary>
	public abstract class EventInfo : MemberInfo
	{
		protected EventInfo() { }

		public override MemberTypes MemberType => MemberTypes.Event;

		/// <summary>Always None: IL2X keeps no attributes of the metadata of events.</summary>
		public virtual EventAttributes Attributes => EventAttributes.None;

		public bool IsSpecialName => (Attributes & EventAttributes.SpecialName) != 0;

		/// <summary>The method that adds a handler, or null; one that is not public only when asked for.</summary>
		public abstract MethodInfo? GetAddMethod(bool nonPublic);

		/// <summary>The method that removes a handler, or null; one that is not public only when asked for.</summary>
		public abstract MethodInfo? GetRemoveMethod(bool nonPublic);

		/// <summary>Always null: no compiler of C# writes a method that raises an event into the metadata.</summary>
		public virtual MethodInfo? GetRaiseMethod(bool nonPublic) => null;

		public MethodInfo? GetAddMethod() => GetAddMethod(false);
		public MethodInfo? GetRemoveMethod() => GetRemoveMethod(false);
		public MethodInfo? GetRaiseMethod() => GetRaiseMethod(false);

		public virtual MethodInfo? AddMethod => GetAddMethod(true);
		public virtual MethodInfo? RemoveMethod => GetRemoveMethod(true);
		public virtual MethodInfo? RaiseMethod => GetRaiseMethod(true);

		public MethodInfo[] GetOtherMethods() => GetOtherMethods(false);

		public virtual MethodInfo[] GetOtherMethods(bool nonPublic) => new MethodInfo[0];

		/// <summary>The delegate type of the handlers of the event: what the method that adds one takes.</summary>
		public virtual Type? EventHandlerType
		{
			get
			{
				MethodInfo? adder = GetAddMethod(true);
				if (adder is null) return null;

				ParameterInfo[] parameters = adder.GetParameters();
				for (int i = 0; i != parameters.Length; ++i)
				{
					Type type = parameters[i].ParameterType;
					if (type.IsSubclassOf(typeof(Delegate))) return type;
				}
				return null;
			}
		}

		public virtual bool IsMulticast
		{
			get
			{
				Type? handlerType = EventHandlerType;
				return handlerType is not null && typeof(MulticastDelegate).IsAssignableFrom(handlerType);
			}
		}

		/// <summary>Adds a handler to the event of an object, or of the type for a static event: it calls the public method that adds one.</summary>
		public virtual void AddEventHandler(object? target, Delegate? handler)
		{
			MethodInfo? adder = GetAddMethod(false);
			if (adder is null) throw new InvalidOperationException("Cannot add the event handler since no public add method exists for the event.");
			adder.Invoke(target, new object?[] { handler });
		}

		/// <summary>Removes a handler from the event: it calls the public method that removes one.</summary>
		public virtual void RemoveEventHandler(object? target, Delegate? handler)
		{
			MethodInfo? remover = GetRemoveMethod(false);
			if (remover is null) throw new InvalidOperationException("Cannot remove the event handler since no public remove method exists for the event.");
			remover.Invoke(target, new object?[] { handler });
		}

		public override Module Module => DeclaringType!.Module;

		public static bool operator ==(EventInfo? left, EventInfo? right) => left is null ? right is null : ReferenceEquals(left, right) || left.Equals(right);
		public static bool operator !=(EventInfo? left, EventInfo? right) => !(left == right);

		public override bool Equals(object? obj) => base.Equals(obj);
		public override int GetHashCode() => base.GetHashCode();
	}

	[Flags]
	public enum EventAttributes
	{
		None = 0x0000,
		SpecialName = 0x0200,
		RTSpecialName = 0x0400,
		ReservedMask = 0x0400
	}

	/// <summary>The one implementation of <see cref="EventInfo"/>: an entry of the events of a reflectable type.</summary>
	internal sealed unsafe class RuntimeEventInfo : EventInfo
	{
		private readonly Type _declaringType;
		private readonly int _row;
		private readonly int _index;

		internal RuntimeEventInfo(Type declaringType, int row, int index)
		{
			_declaringType = declaringType;
			_row = row;
			_index = index;
		}

		public override string Name
		{
			get
			{
				byte* name = IL2X.Runtime.EventNative.Name(_row, _index);
				return name != null ? String.CreateFromUtf8(name) : string.Empty;
			}
		}

		public override Type DeclaringType => _declaringType;

		public override MethodInfo? GetAddMethod(bool nonPublic)
		{
			int method = IL2X.Runtime.EventNative.Adder(_row, _index);
			if (method < 0) return null;
			var adder = (MethodInfo)RuntimeMethodInfo.OfIndex(method);
			return nonPublic || adder.IsPublic ? adder : null;
		}

		public override MethodInfo? GetRemoveMethod(bool nonPublic)
		{
			int method = IL2X.Runtime.EventNative.Remover(_row, _index);
			if (method < 0) return null;
			var remover = (MethodInfo)RuntimeMethodInfo.OfIndex(method);
			return nonPublic || remover.IsPublic ? remover : null;
		}

		public override object[] GetCustomAttributes(bool inherit) => RuntimeAttributes.Of(_declaringType, IL2X.Runtime.MemberNative.AttributesOfEvent, _index);

		public override bool Equals(object? obj) => obj is RuntimeEventInfo other && ReferenceEquals(other._declaringType, _declaringType) && other._index == _index;
		public override int GetHashCode() => _declaringType.GetHashCode() * 31 + _index;

		/// <summary>Like .NET: "System.EventHandler Changed".</summary>
		public override string ToString()
		{
			Type? handlerType = EventHandlerType;
			return (handlerType is not null ? ParameterInfo.TypeText(handlerType) : "") + " " + Name;
		}
	}
}
