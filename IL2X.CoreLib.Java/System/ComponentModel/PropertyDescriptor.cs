using System.Collections;
using System.Collections.Generic;

namespace System.ComponentModel
{
	/// <summary>
	/// A property to code that does not know the type it belongs to: its name, its type, its attributes and
	/// how its value is read and written. A class derives from this to offer values as properties.
	///
	/// Deviations from .NET: there are no editors (GetEditor returns null), and a converter the property
	/// names with a [TypeConverter] attribute is only found when the converter class is one the program was
	/// published with as reflectable (--reflect); otherwise the converter of the property type is used.
	/// </summary>
	public abstract class PropertyDescriptor : MemberDescriptor
	{
		private TypeConverter? _converter;
		private Dictionary<object, EventHandler?>? _valueChangedHandlers;

		protected PropertyDescriptor(string name, Attribute[]? attrs) : base(name, attrs)
		{
		}

		protected PropertyDescriptor(MemberDescriptor descr) : base(descr)
		{
		}

		protected PropertyDescriptor(MemberDescriptor descr, Attribute[]? attrs) : base(descr, attrs)
		{
		}

		/// <summary>The type of the objects the property belongs to.</summary>
		public abstract Type ComponentType { get; }

		/// <summary>The converter of the values of the property: the one its [TypeConverter] attribute names, otherwise that of its type.</summary>
		public virtual TypeConverter Converter
		{
			get
			{
				AttributeCollection attributes = Attributes;
				if (_converter == null)
				{
					var named = (TypeConverterAttribute)attributes[typeof(TypeConverterAttribute)]!;
					if (named.ConverterTypeName != null && named.ConverterTypeName.Length > 0)
					{
						Type? converterType = GetTypeFromName(named.ConverterTypeName);
						if (converterType is not null && typeof(TypeConverter).IsAssignableFrom(converterType)) _converter = (TypeConverter?)CreateInstance(converterType);
					}
					_converter ??= TypeDescriptor.GetConverter(PropertyType);
				}
				return _converter;
			}
		}

		public virtual bool IsLocalizable => LocalizableAttribute.Yes.Equals(Attributes[typeof(LocalizableAttribute)]);

		public abstract bool IsReadOnly { get; }

		public DesignerSerializationVisibility SerializationVisibility => ((DesignerSerializationVisibilityAttribute)Attributes[typeof(DesignerSerializationVisibilityAttribute)]!).Visibility;

		public abstract Type PropertyType { get; }

		/// <summary>Has a handler called when the property of the object changes.</summary>
		public virtual void AddValueChanged(object component, EventHandler handler)
		{
			if (component == null) throw new ArgumentNullException("component");
			if (handler == null) throw new ArgumentNullException("handler");

			_valueChangedHandlers ??= new Dictionary<object, EventHandler?>();
			_valueChangedHandlers.TryGetValue(component, out EventHandler? handlers);
			_valueChangedHandlers[component] = (EventHandler?)Delegate.Combine(handlers, handler);
		}

		public abstract bool CanResetValue(object component);

		public override bool Equals(object? obj)
		{
			try
			{
				if (ReferenceEquals(obj, this)) return true;
				if (obj == null) return false;
				if (obj is PropertyDescriptor other && other.NameHashCode == NameHashCode && other.PropertyType == PropertyType && other.Name.Equals(Name)) return true;
			}
			catch
			{
			}
			return false;
		}

		/// <summary>
		/// An object of a class the program was published with as reflectable: made with its constructor that
		/// takes a Type, which gets the type of the property, otherwise with the one without parameters.
		/// </summary>
		protected object? CreateInstance(Type type) => TypeDescriptor.CreateFor(type, PropertyType);

		protected override void FillAttributes(IList attributeList)
		{
			_converter = null;
			base.FillAttributes(attributeList);
		}

		public PropertyDescriptorCollection GetChildProperties() => GetChildProperties(null, null);

		public PropertyDescriptorCollection GetChildProperties(Attribute[] filter) => GetChildProperties(null, filter);

		public PropertyDescriptorCollection GetChildProperties(object instance) => GetChildProperties(instance, null);

		/// <summary>The properties of the value of this property: those of the object when one is given, otherwise those of the property type.</summary>
		public virtual PropertyDescriptorCollection GetChildProperties(object? instance, Attribute[]? filter)
		{
			if (instance == null) return TypeDescriptor.GetProperties(PropertyType, filter);
			return TypeDescriptor.GetProperties(instance, filter);
		}

		public virtual object? GetEditor(Type editorBaseType) => null;

		public override int GetHashCode() => NameHashCode ^ PropertyType.GetHashCode();

		/// <summary>The reflectable type with the name; a name without an assembly is looked for in the assembly of the component type.</summary>
		protected Type? GetTypeFromName(string? typeName)
		{
			if (typeName == null || typeName.Length == 0) return null;
			return TypeDescriptor.Find(typeName, ComponentType);
		}

		public abstract object? GetValue(object? component);

		/// <summary>Calls the handlers that were added for the object.</summary>
		protected virtual void OnValueChanged(object? component, EventArgs e)
		{
			if (component != null && _valueChangedHandlers != null && _valueChangedHandlers.TryGetValue(component, out EventHandler? handlers) && handlers != null) handlers(component, e);
		}

		public virtual void RemoveValueChanged(object component, EventHandler handler)
		{
			if (component == null) throw new ArgumentNullException("component");
			if (handler == null) throw new ArgumentNullException("handler");

			if (_valueChangedHandlers != null)
			{
				_valueChangedHandlers.TryGetValue(component, out EventHandler? handlers);
				handlers = (EventHandler?)Delegate.Remove(handlers, handler);
				if (handlers != null) _valueChangedHandlers[component] = handlers;
				else _valueChangedHandlers.Remove(component);
			}
		}

		protected internal EventHandler? GetValueChangedHandler(object component)
		{
			if (component != null && _valueChangedHandlers != null && _valueChangedHandlers.TryGetValue(component, out EventHandler? handlers)) return handlers;
			return null;
		}

		public abstract void ResetValue(object component);

		public abstract void SetValue(object? component, object? value);

		public abstract bool ShouldSerializeValue(object component);

		public virtual bool SupportsChangeEvents => false;
	}

	/// <summary>
	/// A list of properties that can also be asked by name. A list made of an array uses that array; sorting
	/// gives a new list and leaves the one it is asked of as it is.
	/// </summary>
	public class PropertyDescriptorCollection : ICollection, IList, IDictionary
	{
		public static readonly PropertyDescriptorCollection Empty = new PropertyDescriptorCollection(null, true);

		private Dictionary<string, PropertyDescriptor>? _cachedFoundProperties;
		private bool _cachedIgnoreCase;
		private PropertyDescriptor[] _properties;
		private readonly string[]? _namedSort;
		private readonly IComparer? _comparer;
		private bool _propsOwned;
		private bool _needSort;
		private readonly bool _readOnly;
		private int _count;

		public PropertyDescriptorCollection(PropertyDescriptor[]? properties)
		{
			if (properties == null)
			{
				_properties = new PropertyDescriptor[0];
				_count = 0;
			}
			else
			{
				_properties = properties;
				_count = properties.Length;
			}
			_propsOwned = true;
		}

		public PropertyDescriptorCollection(PropertyDescriptor[]? properties, bool readOnly) : this(properties)
		{
			_readOnly = readOnly;
		}

		private PropertyDescriptorCollection(PropertyDescriptor[] properties, int propCount, string[]? namedSort, IComparer? comparer)
		{
			_propsOwned = false;
			if (namedSort != null) _namedSort = (string[])namedSort.Clone();
			_comparer = comparer;
			_properties = properties;
			_count = propCount;
			_needSort = true;
		}

		public int Count => _count;

		public virtual PropertyDescriptor this[int index]
		{
			get
			{
				if (index >= _count) throw new IndexOutOfRangeException();
				EnsurePropsOwned();
				return _properties[index];
			}
		}

		public virtual PropertyDescriptor? this[string name] => Find(name, false);

		public int Add(PropertyDescriptor value)
		{
			if (_readOnly) throw new NotSupportedException();

			EnsureSize(_count + 1);
			_properties[_count++] = value;
			return _count - 1;
		}

		public void Clear()
		{
			if (_readOnly) throw new NotSupportedException();

			_count = 0;
			_cachedFoundProperties = null;
		}

		public bool Contains(PropertyDescriptor value) => IndexOf(value) >= 0;

		public void CopyTo(Array array, int index)
		{
			EnsurePropsOwned();
			Array.Copy(_properties, 0, array, index, _count);
		}

		private void EnsurePropsOwned()
		{
			if (!_propsOwned)
			{
				_propsOwned = true;
				var copy = new PropertyDescriptor[_count];
				Array.Copy(_properties, copy, _count);
				_properties = copy;
			}

			if (_needSort)
			{
				_needSort = false;
				InternalSort(_namedSort);
			}
		}

		private void EnsureSize(int sizeNeeded)
		{
			if (sizeNeeded <= _properties.Length) return;

			if (_properties.Length == 0)
			{
				_count = 0;
				_properties = new PropertyDescriptor[sizeNeeded];
				return;
			}

			EnsurePropsOwned();
			var grown = new PropertyDescriptor[Math.Max(sizeNeeded, _properties.Length * 2)];
			Array.Copy(_properties, grown, _count);
			_properties = grown;
		}

		/// <summary>The property with the name, or null.</summary>
		public virtual PropertyDescriptor? Find(string name, bool ignoreCase)
		{
			if (name == null) throw new ArgumentNullException("name");

			lock (this)
			{
				if (_cachedFoundProperties == null || _cachedIgnoreCase != ignoreCase)
				{
					_cachedIgnoreCase = ignoreCase;
					_cachedFoundProperties = new Dictionary<string, PropertyDescriptor>(ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
				}

				if (_cachedFoundProperties.TryGetValue(name, out PropertyDescriptor? cached)) return cached;

				StringComparison comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
				for (int i = 0; i != _count; ++i)
				{
					if (string.Equals(_properties[i].Name, name, comparison))
					{
						_cachedFoundProperties[name] = _properties[i];
						return _properties[i];
					}
				}
				return null;
			}
		}

		public int IndexOf(PropertyDescriptor? value) => Array.IndexOf(_properties, value, 0, _count);

		public void Insert(int index, PropertyDescriptor value)
		{
			if (_readOnly) throw new NotSupportedException();

			EnsureSize(_count + 1);
			if (index < _count) Array.Copy(_properties, index, _properties, index + 1, _count - index);
			_properties[index] = value;
			++_count;
		}

		public void Remove(PropertyDescriptor? value)
		{
			if (_readOnly) throw new NotSupportedException();

			int index = IndexOf(value);
			if (index != -1) RemoveAt(index);
		}

		public void RemoveAt(int index)
		{
			if (_readOnly) throw new NotSupportedException();

			if (index < _count - 1) Array.Copy(_properties, index + 1, _properties, index, _count - index - 1);
			_properties[_count - 1] = null!;
			--_count;
		}

		/// <summary>The properties in the order of their names.</summary>
		public virtual PropertyDescriptorCollection Sort() => new PropertyDescriptorCollection(_properties, _count, _namedSort, _comparer);

		/// <summary>The properties with the given names first, in that order, and the others in the order of their names.</summary>
		public virtual PropertyDescriptorCollection Sort(string[]? names) => new PropertyDescriptorCollection(_properties, _count, names, _comparer);

		public virtual PropertyDescriptorCollection Sort(string[]? names, IComparer? comparer) => new PropertyDescriptorCollection(_properties, _count, names, comparer);

		public virtual PropertyDescriptorCollection Sort(IComparer? comparer) => new PropertyDescriptorCollection(_properties, _count, _namedSort, comparer);

		protected void InternalSort(string[]? names)
		{
			if (_properties.Length == 0) return;

			InternalSort(_comparer);

			if (names != null && names.Length > 0)
			{
				var remaining = new List<PropertyDescriptor?>(_properties);
				int foundCount = 0;
				int propCount = _properties.Length;

				for (int i = 0; i != names.Length; ++i)
				{
					for (int j = 0; j != propCount; ++j)
					{
						PropertyDescriptor? current = remaining[j];
						if (current != null && current.Name.Equals(names[i]))
						{
							_properties[foundCount++] = current;
							remaining[j] = null;
							break;
						}
					}
				}

				for (int i = 0; i != propCount; ++i)
				{
					if (remaining[i] != null) _properties[foundCount++] = remaining[i]!;
				}
			}
		}

		protected void InternalSort(IComparer? sorter)
		{
			TypeDescriptor.Sort(_properties, sorter);
		}

		public virtual IEnumerator GetEnumerator()
		{
			EnsurePropsOwned();
			if (_properties.Length != _count)
			{
				var listed = new PropertyDescriptor[_count];
				Array.Copy(_properties, listed, _count);
				return listed.GetEnumerator();
			}
			return _properties.GetEnumerator();
		}

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => null!;

		int ICollection.Count => Count;

		void IList.Clear() => Clear();

		void IDictionary.Clear() => Clear();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		void IList.RemoveAt(int index) => RemoveAt(index);

		void IDictionary.Add(object key, object? value)
		{
			if (!(value is PropertyDescriptor added)) throw new ArgumentException("value");
			Add(added);
		}

		bool IDictionary.Contains(object key) => key is string name && this[name] != null;

		IDictionaryEnumerator IDictionary.GetEnumerator() => new PropertyDescriptorEnumerator(this);

		bool IDictionary.IsFixedSize => _readOnly;

		bool IDictionary.IsReadOnly => _readOnly;

		object? IDictionary.this[object key]
		{
			get => key is string name ? this[name] : null;
			set
			{
				if (_readOnly) throw new NotSupportedException();
				if (value != null && !(value is PropertyDescriptor)) throw new ArgumentException("value");

				int index = -1;
				if (key is int position)
				{
					index = position;
					if (index < 0 || index >= _count) throw new IndexOutOfRangeException();
				}
				else if (key is string name)
				{
					for (int i = 0; i != _count; ++i)
					{
						if (_properties[i].Name.Equals(name))
						{
							index = i;
							break;
						}
					}
				}
				else
				{
					throw new ArgumentException("key");
				}

				if (index == -1)
				{
					Add((PropertyDescriptor)value!);
				}
				else
				{
					EnsurePropsOwned();
					_properties[index] = (PropertyDescriptor)value!;
					if (_cachedFoundProperties != null && key is string cachedName) _cachedFoundProperties[cachedName] = (PropertyDescriptor)value!;
				}
			}
		}

		ICollection IDictionary.Keys
		{
			get
			{
				var keys = new string[_count];
				for (int i = 0; i != _count; ++i) keys[i] = _properties[i].Name;

				// an array is an ICollection to the program, not to the class System.Array of this library
				return (ICollection)(object)keys;
			}
		}

		ICollection IDictionary.Values
		{
			get
			{
				var values = new PropertyDescriptor[_count];
				Array.Copy(_properties, values, _count);
				return (ICollection)(object)values;
			}
		}

		void IDictionary.Remove(object key)
		{
			if (key is string name)
			{
				PropertyDescriptor? found = this[name];
				if (found != null) Remove(found);
			}
		}

		int IList.Add(object? value) => Add((PropertyDescriptor)value!);

		bool IList.Contains(object? value) => Contains((PropertyDescriptor)value!);

		int IList.IndexOf(object? value) => IndexOf((PropertyDescriptor?)value);

		void IList.Insert(int index, object? value) => Insert(index, (PropertyDescriptor)value!);

		bool IList.IsReadOnly => _readOnly;

		bool IList.IsFixedSize => _readOnly;

		void IList.Remove(object? value) => Remove((PropertyDescriptor?)value);

		object? IList.this[int index]
		{
			get => this[index];
			set
			{
				if (_readOnly) throw new NotSupportedException();
				if (index >= _count) throw new IndexOutOfRangeException();
				if (value != null && !(value is PropertyDescriptor)) throw new ArgumentException("value");

				EnsurePropsOwned();
				_properties[index] = (PropertyDescriptor)value!;
			}
		}

		private sealed class PropertyDescriptorEnumerator : IDictionaryEnumerator
		{
			private readonly PropertyDescriptorCollection _owner;
			private int _index = -1;

			public PropertyDescriptorEnumerator(PropertyDescriptorCollection owner)
			{
				_owner = owner;
			}

			public object Current => Entry;

			public DictionaryEntry Entry
			{
				get
				{
					PropertyDescriptor current = _owner[_index];
					return new DictionaryEntry(current.Name, current);
				}
			}

			public object Key => _owner[_index].Name;

			public object? Value => _owner[_index].Name;

			public bool MoveNext()
			{
				if (_index < _owner.Count - 1)
				{
					++_index;
					return true;
				}
				return false;
			}

			public void Reset() => _index = -1;
		}
	}
}
