using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using IL2X.Runtime;

namespace System.ComponentModel
{
	public sealed partial class TypeDescriptor
	{
		/// <summary>The descriptors of the types that were asked for: made once per type.</summary>
		private static class Reflected
		{
			internal static readonly Dictionary<Type, PropertyDescriptorCollection> Properties = new Dictionary<Type, PropertyDescriptorCollection>();
			internal static readonly Dictionary<Type, EventDescriptorCollection> Events = new Dictionary<Type, EventDescriptorCollection>();
			internal static readonly Dictionary<Type, PropertyDescriptor[]> DeclaredProperties = new Dictionary<Type, PropertyDescriptor[]>();
			internal static readonly Dictionary<Type, EventDescriptor[]> DeclaredEvents = new Dictionary<Type, EventDescriptor[]>();
		}

		/// <summary>The descriptors of the properties a type declares itself: the same ones for the type and for every type derived from it.</summary>
		private static PropertyDescriptor[] DeclaredProperties(Type type)
		{
			lock (Reflected.DeclaredProperties)
			{
				if (Reflected.DeclaredProperties.TryGetValue(type, out PropertyDescriptor[]? known)) return known;

				PropertyInfo[] declared = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
				var found = new List<PropertyDescriptor>();
				for (int i = 0; i != declared.Length; ++i)
				{
					PropertyInfo property = declared[i];
					if (property.GetIndexParameters().Length != 0) continue;

					MethodInfo? getter = property.GetGetMethod(false);
					if (getter is not null) found.Add(new ReflectedProperty(type, property, getter, property.GetSetMethod(false)));
				}

				PropertyDescriptor[] descriptors = found.ToArray();
				Reflected.DeclaredProperties.Add(type, descriptors);
				return descriptors;
			}
		}

		private static EventDescriptor[] DeclaredEvents(Type type)
		{
			lock (Reflected.DeclaredEvents)
			{
				if (Reflected.DeclaredEvents.TryGetValue(type, out EventDescriptor[]? known)) return known;

				EventInfo[] declared = type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
				var found = new List<EventDescriptor>();
				for (int i = 0; i != declared.Length; ++i)
				{
					EventInfo info = declared[i];
					if (info.GetAddMethod(false) is not null && info.GetRemoveMethod(false) is not null) found.Add(new ReflectedEvent(type, info));
				}

				EventDescriptor[] descriptors = found.ToArray();
				Reflected.DeclaredEvents.Add(type, descriptors);
				return descriptors;
			}
		}

		// ---- properties ----

		/// <summary>
		/// The public instance properties of a type that can be read, without indexers: those the type
		/// declares first, then those of its base classes that are not declared again. The same read-only
		/// list every time.
		///
		/// Deviation from .NET: only the types the program was published with as reflectable (--reflect) have
		/// properties to find; for every other type the list is empty.
		/// </summary>
		public static PropertyDescriptorCollection GetProperties(Type componentType)
		{
			if (componentType == null || !MemberNative.AnyReflectable()) return new PropertyDescriptorCollection(null, true);

			lock (Reflected.Properties)
			{
				if (Reflected.Properties.TryGetValue(componentType, out PropertyDescriptorCollection? known)) return known;
			}

			var found = new List<PropertyDescriptor>();
			for (Type? type = componentType; type is not null; type = type.BaseType)
			{
				PropertyDescriptor[] declared = DeclaredProperties(type);
				for (int i = 0; i != declared.Length; ++i)
				{
					if (!Has(found, declared[i].Name)) found.Add(declared[i]);
				}
			}

			var properties = new PropertyDescriptorCollection(found.ToArray(), true);
			lock (Reflected.Properties)
			{
				if (Reflected.Properties.TryGetValue(componentType, out PropertyDescriptorCollection? known)) return known;
				Reflected.Properties.Add(componentType, properties);
			}
			return properties;
		}

		/// <summary>The properties of a type that the attributes do not rule out; see <see cref="GetProperties(object, Attribute[], bool)"/>.</summary>
		public static PropertyDescriptorCollection GetProperties(Type componentType, Attribute[]? attributes)
		{
			PropertyDescriptorCollection properties = GetProperties(componentType);
			if (attributes == null || attributes.Length == 0) return properties;

			PropertyDescriptor[]? kept = Filter(properties, attributes);
			return kept != null ? new PropertyDescriptorCollection(kept, true) : properties;
		}

		public static PropertyDescriptorCollection GetProperties(object component) => GetProperties(component, null, false);

		public static PropertyDescriptorCollection GetProperties(object component, bool noCustomTypeDesc) => GetProperties(component, null, noCustomTypeDesc);

		public static PropertyDescriptorCollection GetProperties(object component, Attribute[]? attributes) => GetProperties(component, attributes, false);

		/// <summary>
		/// The properties of an object: those it names itself when it describes itself (ICustomTypeDescriptor)
		/// and that is not ruled out, otherwise those of its type. A property is left out when one of the
		/// attributes rules it out: the property has an attribute of that type that does not match it, or it
		/// has none and the attribute is not the default of its type.
		/// </summary>
		public static PropertyDescriptorCollection GetProperties(object component, Attribute[]? attributes, bool noCustomTypeDesc)
		{
			if (component == null) return new PropertyDescriptorCollection(null, true);

			if (!noCustomTypeDesc && component is ICustomTypeDescriptor custom)
			{
				PropertyDescriptorCollection named = attributes == null ? custom.GetProperties() : custom.GetProperties(attributes);
				if (attributes == null || attributes.Length == 0) return named;

				PropertyDescriptor[]? kept = Filter(named, attributes);
				return kept != null ? new PropertyDescriptorCollection(kept, true) : named;
			}
			return GetProperties(component.GetType(), attributes);
		}

		// ---- events ----

		/// <summary>
		/// The public instance events of a type: those the type declares first, then those of its base
		/// classes that are not declared again. The same read-only list every time.
		///
		/// Deviations from .NET: only the types the program was published with as reflectable (--reflect)
		/// have events to find, and the events of a type that is not public are listed too.
		/// </summary>
		public static EventDescriptorCollection GetEvents(Type componentType)
		{
			if (componentType == null || !MemberNative.AnyReflectable()) return new EventDescriptorCollection(null, true);

			lock (Reflected.Events)
			{
				if (Reflected.Events.TryGetValue(componentType, out EventDescriptorCollection? known)) return known;
			}

			var found = new List<EventDescriptor>();
			for (Type? type = componentType; type is not null; type = type.BaseType)
			{
				EventDescriptor[] declared = DeclaredEvents(type);
				for (int i = 0; i != declared.Length; ++i)
				{
					if (!Has(found, declared[i].Name)) found.Add(declared[i]);
				}
			}

			var events = new EventDescriptorCollection(found.ToArray(), true);
			lock (Reflected.Events)
			{
				if (Reflected.Events.TryGetValue(componentType, out EventDescriptorCollection? known)) return known;
				Reflected.Events.Add(componentType, events);
			}
			return events;
		}

		public static EventDescriptorCollection GetEvents(Type componentType, Attribute[] attributes)
		{
			EventDescriptorCollection events = GetEvents(componentType);
			if (attributes == null || attributes.Length == 0) return events;

			EventDescriptor[]? kept = Filter(events, attributes);
			return kept != null ? new EventDescriptorCollection(kept, true) : events;
		}

		public static EventDescriptorCollection GetEvents(object component) => GetEvents(component, null, false);

		public static EventDescriptorCollection GetEvents(object component, bool noCustomTypeDesc) => GetEvents(component, null, noCustomTypeDesc);

		public static EventDescriptorCollection GetEvents(object component, Attribute[]? attributes) => GetEvents(component, attributes, false);

		/// <summary>The events of an object: those of its type; see <see cref="GetProperties(object, Attribute[], bool)"/> for what the attributes rule out.</summary>
		public static EventDescriptorCollection GetEvents(object component, Attribute[]? attributes, bool noCustomTypeDesc)
		{
			if (component == null) return new EventDescriptorCollection(null, true);

			if (!noCustomTypeDesc && component is ICustomTypeDescriptor custom)
			{
				EventDescriptorCollection named = attributes == null ? custom.GetEvents() : custom.GetEvents(attributes);
				if (attributes == null || attributes.Length == 0) return named;

				EventDescriptor[]? kept = Filter(named, attributes);
				return kept != null ? new EventDescriptorCollection(kept, true) : named;
			}
			return GetEvents(component.GetType(), attributes!);
		}

		// ---- attributes and names ----

		/// <summary>
		/// The attributes of a type and of its base classes, one of each type: that of the most derived class.
		/// Deviation from .NET: only the types the program was published with as reflectable (--reflect) have
		/// attributes to find, and the attributes of the interfaces of the type are not among them.
		/// </summary>
		public static AttributeCollection GetAttributes(Type componentType)
		{
			if (componentType == null || !MemberNative.AnyReflectable()) return new AttributeCollection((Attribute[]?)null);

			object[] applied = componentType.GetCustomAttributes(true);
			var attributes = new List<Attribute>();
			for (int i = 0; i != applied.Length; ++i)
			{
				if (!(applied[i] is Attribute attribute)) continue;

				bool known = false;
				for (int k = 0; k != attributes.Count && !known; ++k) known = attributes[k].TypeId.Equals(attribute.TypeId);
				if (!known) attributes.Add(attribute);
			}
			return new AttributeCollection(attributes.ToArray());
		}

		public static AttributeCollection GetAttributes(object component) => GetAttributes(component, false);

		public static AttributeCollection GetAttributes(object component, bool noCustomTypeDesc)
		{
			if (component == null) return new AttributeCollection((Attribute[]?)null);
			if (!noCustomTypeDesc && component is ICustomTypeDescriptor custom) return custom.GetAttributes();
			return GetAttributes(component.GetType());
		}

		public static string? GetClassName(Type componentType)
		{
			if (componentType == null) throw new ArgumentNullException("componentType");
			return componentType.FullName;
		}

		public static string? GetClassName(object component) => GetClassName(component, false);

		public static string? GetClassName(object component, bool noCustomTypeDesc)
		{
			if (component == null) throw new ArgumentNullException("component");
			if (!noCustomTypeDesc && component is ICustomTypeDescriptor custom && custom.GetClassName() is { } named) return named;
			return component.GetType().FullName;
		}

		public static string? GetComponentName(object component) => GetComponentName(component, false);

		/// <summary>The name an object has where it is used: only an object that describes itself has one.</summary>
		public static string? GetComponentName(object component, bool noCustomTypeDesc)
		{
			if (component == null) throw new ArgumentNullException("component");
			return !noCustomTypeDesc && component is ICustomTypeDescriptor custom ? custom.GetComponentName() : null;
		}

		public static TypeConverter GetConverter(object component, bool noCustomTypeDesc)
		{
			if (component == null) throw new ArgumentNullException("component");
			if (!noCustomTypeDesc && component is ICustomTypeDescriptor custom) return custom.GetConverter()!;
			return GetConverter(component.GetType());
		}

		// ---- what descriptors share ----

		private static bool Has<T>(List<T> members, string name) where T : MemberDescriptor
		{
			for (int i = 0; i != members.Count; ++i)
			{
				if (members[i].Name == name) return true;
			}
			return false;
		}

		/// <summary>The members the attributes do not rule out, or null when they rule out none.</summary>
		private static PropertyDescriptor[]? Filter(PropertyDescriptorCollection members, Attribute[] attributes)
		{
			List<PropertyDescriptor>? kept = null;
			for (int i = 0; i != members.Count; ++i)
			{
				PropertyDescriptor member = members[i];
				if (Hidden(member, attributes))
				{
					if (kept == null)
					{
						kept = new List<PropertyDescriptor>();
						for (int k = 0; k != i; ++k) kept.Add(members[k]);
					}
				}
				else if (kept != null)
				{
					kept.Add(member);
				}
			}
			return kept != null ? kept.ToArray() : null;
		}

		private static EventDescriptor[]? Filter(EventDescriptorCollection members, Attribute[] attributes)
		{
			List<EventDescriptor>? kept = null;
			for (int i = 0; i != members.Count; ++i)
			{
				EventDescriptor member = members[i]!;
				if (Hidden(member, attributes))
				{
					if (kept == null)
					{
						kept = new List<EventDescriptor>();
						for (int k = 0; k != i; ++k) kept.Add(members[k]!);
					}
				}
				else if (kept != null)
				{
					kept.Add(member);
				}
			}
			return kept != null ? kept.ToArray() : null;
		}

		private static bool Hidden(MemberDescriptor member, Attribute[] attributes)
		{
			for (int i = 0; i != attributes.Length; ++i)
			{
				Attribute attribute = attributes[i];
				if (attribute == null) return true;

				Attribute? applied = member.Attributes[attribute.GetType()];
				if (applied == null ? !attribute.IsDefaultAttribute() : !attribute.Match(applied)) return true;
			}
			return false;
		}

		/// <summary>
		/// Puts descriptors in the order a comparer gives them, or in the order of their names as the
		/// invariant culture compares them. Descriptors that compare as equal stay in their order.
		/// </summary>
		internal static void Sort(MemberDescriptor[] members, IComparer? comparer)
		{
			for (int i = 1; i < members.Length; ++i)
			{
				MemberDescriptor member = members[i];
				int position = i - 1;
				while (position >= 0 && (comparer != null
					? comparer.Compare(members[position], member)
					: string.Compare(members[position].Name, member.Name, false, CultureInfo.InvariantCulture)) > 0)
				{
					members[position + 1] = members[position];
					--position;
				}
				members[position + 1] = member;
			}
		}

		/// <summary>
		/// An object of a reflectable class, made with its constructor that takes a Type, which gets the
		/// argument, otherwise with the one without parameters.
		/// </summary>
		internal static object? CreateFor(Type type, Type argument)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (MemberNative.AnyReflectable() && type.GetConstructor(new Type[] { typeof(Type) }) is not null) return Activator.CreateInstance(type, new object[] { argument });
			return Activator.CreateInstance(type);
		}
	}

	/// <summary>A property of a reflectable type as a descriptor.</summary>
	internal sealed class ReflectedProperty : PropertyDescriptor
	{
		private static readonly object s_noValue = new object();

		private readonly Type _componentType;
		private readonly PropertyInfo _property;
		private readonly MethodInfo _getter;
		private readonly MethodInfo? _setter;
		private object? _defaultValue;
		private bool _defaultQueried;
		private MethodInfo? _resetMethod;
		private MethodInfo? _shouldSerializeMethod;
		private bool _methodsQueried;
		private EventDescriptor? _changedEvent;
		private bool _changedQueried;
		private PropertyChangedEventHandler? _notified;

		internal ReflectedProperty(Type componentType, PropertyInfo property, MethodInfo getter, MethodInfo? setter) : base(property.Name, null)
		{
			_componentType = componentType;
			_property = property;
			_getter = getter;
			_setter = setter;
		}

		public override Type ComponentType => _componentType;

		public override Type PropertyType => _property.PropertyType;

		public override bool IsReadOnly => _setter is null || ((ReadOnlyAttribute)Attributes[typeof(ReadOnlyAttribute)]!).IsReadOnly;

		/// <summary>The value of a [DefaultValue] attribute, or the marker for a property without one.</summary>
		private object? DefaultValue
		{
			get
			{
				if (!_defaultQueried)
				{
					object? value = s_noValue;
					if (Attributes[typeof(DefaultValueAttribute)] is DefaultValueAttribute applied)
					{
						value = applied.Value;
						if (value != null && PropertyType.IsEnum && Enum.GetUnderlyingType(PropertyType) == value.GetType()) value = Enum.ToObject(PropertyType, value);
					}
					_defaultValue = value;
					_defaultQueried = true;
				}
				return _defaultValue;
			}
		}

		/// <summary>Finds the methods 'void Reset[Name]()' and 'bool ShouldSerialize[Name]()' of the type, public or not.</summary>
		private void QueryMethods()
		{
			if (_methodsQueried) return;
			_resetMethod = FindMethod(_componentType, "Reset" + Name, Type.EmptyTypes, typeof(void), false);
			_shouldSerializeMethod = FindMethod(_componentType, "ShouldSerialize" + Name, Type.EmptyTypes, typeof(bool), false);
			_methodsQueried = true;
		}

		/// <summary>The event '[Name]Changed' of the type, or null.</summary>
		private EventDescriptor? ChangedEvent
		{
			get
			{
				if (!_changedQueried)
				{
					_changedEvent = TypeDescriptor.GetEvents(_componentType)[Name + "Changed"];
					_changedQueried = true;
				}
				return _changedEvent;
			}
		}

		public override bool SupportsChangeEvents => typeof(INotifyPropertyChanged).IsAssignableFrom(_componentType) || ChangedEvent != null;

		public override void AddValueChanged(object component, EventHandler handler)
		{
			if (component == null) throw new ArgumentNullException("component");
			if (handler == null) throw new ArgumentNullException("handler");

			EventDescriptor? changed = ChangedEvent;
			if (changed != null && changed.EventType.IsInstanceOfType(handler))
			{
				changed.AddEventHandler(component, handler);
				return;
			}

			// the first handler for an object that tells which property changed: listen to what it tells
			if (GetValueChangedHandler(component) == null && component is INotifyPropertyChanged notifier) notifier.PropertyChanged += _notified ??= OnPropertyChanged;
			base.AddValueChanged(component, handler);
		}

		public override void RemoveValueChanged(object component, EventHandler handler)
		{
			if (component == null) throw new ArgumentNullException("component");
			if (handler == null) throw new ArgumentNullException("handler");

			EventDescriptor? changed = ChangedEvent;
			if (changed != null && changed.EventType.IsInstanceOfType(handler))
			{
				changed.RemoveEventHandler(component, handler);
				return;
			}

			base.RemoveValueChanged(component, handler);
			if (GetValueChangedHandler(component) == null && _notified != null && component is INotifyPropertyChanged notifier) notifier.PropertyChanged -= _notified;
		}

		private void OnPropertyChanged(object? component, PropertyChangedEventArgs e)
		{
			if (string.IsNullOrEmpty(e.PropertyName) || string.Equals(e.PropertyName, Name, StringComparison.OrdinalIgnoreCase)) OnValueChanged(component, e);
		}

		protected override void OnValueChanged(object? component, EventArgs e)
		{
			if (_changedQueried && _changedEvent == null) base.OnValueChanged(component, e);
		}

		public override bool CanResetValue(object component)
		{
			if (IsReadOnly) return false;
			if (DefaultValue != s_noValue) return !Equals(DefaultValue, GetValue(component));

			QueryMethods();
			if (_resetMethod is not null)
			{
				if (_shouldSerializeMethod is not null)
				{
					try
					{
						return (bool)_shouldSerializeMethod.Invoke(component, null)!;
					}
					catch
					{
					}
				}
				return true;
			}
			return false;
		}

		public override void ResetValue(object component)
		{
			if (DefaultValue != s_noValue)
			{
				SetValue(component, DefaultValue);
				return;
			}

			QueryMethods();
			if (_resetMethod is not null && component != null) _resetMethod.Invoke(component, null);
		}

		public override bool ShouldSerializeValue(object component)
		{
			if (!IsReadOnly && DefaultValue != s_noValue) return !Equals(DefaultValue, GetValue(component));

			QueryMethods();
			if (_shouldSerializeMethod is not null)
			{
				try
				{
					return (bool)_shouldSerializeMethod.Invoke(component, null)!;
				}
				catch
				{
				}
			}
			return IsReadOnly ? Attributes.Contains(DesignerSerializationVisibilityAttribute.Content) : true;
		}

		public override object? GetValue(object? component)
		{
			if (component == null) return null;

			try
			{
				return _getter.Invoke(component, null);
			}
			catch (Exception thrown)
			{
				Exception cause = thrown is TargetInvocationException && thrown.InnerException != null ? thrown.InnerException : thrown;
				throw new TargetInvocationException("Property accessor '" + Name + "' on object '" + component.GetType().FullName + "' threw the following exception:'" + (cause.Message ?? cause.GetType().Name) + "'", cause);
			}
		}

		public override void SetValue(object? component, object? value)
		{
			if (component == null || IsReadOnly) return;

			try
			{
				_setter!.Invoke(component, new object?[] { value });
			}
			catch (TargetInvocationException thrown)
			{
				if (thrown.InnerException != null) throw thrown.InnerException;
				throw;
			}
			OnValueChanged(component, EventArgs.Empty);
		}

		/// <summary>
		/// The attributes of the type of the property, then those of the property from the base class that
		/// first declares it to the type of this descriptor; a later one replaces an earlier one of its type.
		/// </summary>
		protected override void FillAttributes(IList attributeList)
		{
			AttributeCollection ofType = TypeDescriptor.GetAttributes(PropertyType);
			for (int i = 0; i != ofType.Count; ++i) attributeList.Add(ofType[i]);

			var declared = new List<object[]>();
			for (Type? type = _componentType; type is not null; type = type.BaseType)
			{
				PropertyInfo? property = type.GetProperty(Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly, null, PropertyType, Type.EmptyTypes, null);
				if (property is not null) declared.Add(property.GetCustomAttributes(false));
			}
			for (int i = declared.Count - 1; i >= 0; --i)
			{
				object[] applied = declared[i];
				for (int k = 0; k != applied.Length; ++k)
				{
					if (applied[k] is Attribute attribute) attributeList.Add(attribute);
				}
			}

			base.FillAttributes(attributeList);
			if (_setter is null) attributeList.Add(ReadOnlyAttribute.Yes);
		}
	}

	/// <summary>An event of a reflectable type as a descriptor.</summary>
	internal sealed class ReflectedEvent : EventDescriptor
	{
		private readonly Type _componentType;
		private readonly EventInfo _event;

		internal ReflectedEvent(Type componentType, EventInfo info) : base(info.Name, null)
		{
			_componentType = componentType;
			_event = info;
		}

		public override Type ComponentType => _componentType;

		public override Type EventType => _event.EventHandlerType!;

		public override bool IsMulticast => typeof(MulticastDelegate).IsAssignableFrom(EventType);

		public override void AddEventHandler(object component, Delegate value)
		{
			if (component != null) _event.AddEventHandler(component, value);
		}

		public override void RemoveEventHandler(object component, Delegate value)
		{
			if (component != null) _event.RemoveEventHandler(component, value);
		}

		/// <summary>The attributes of the event from the base class that first declares it to the type of this descriptor.</summary>
		protected override void FillAttributes(IList attributeList)
		{
			var declared = new List<object[]>();
			for (Type? type = _componentType; type is not null; type = type.BaseType)
			{
				EventInfo? info = type.GetEvent(Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
				if (info is not null) declared.Add(info.GetCustomAttributes(false));
			}
			for (int i = declared.Count - 1; i >= 0; --i)
			{
				object[] applied = declared[i];
				for (int k = 0; k != applied.Length; ++k)
				{
					if (applied[k] is Attribute attribute) attributeList.Add(attribute);
				}
			}

			base.FillAttributes(attributeList);
		}
	}
}
