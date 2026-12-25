using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace System.ComponentModel
{
	/// <summary>
	/// The attributes of a member or a type as a list that can be asked for the attribute of a type.
	///
	/// Deviation from .NET: asked for an attribute type it has no attribute of, the list answers with the
	/// default attribute of that type only for the attribute types of the core library that have one
	/// (BrowsableAttribute, ReadOnlyAttribute, DisplayNameAttribute, DescriptionAttribute, CategoryAttribute,
	/// DesignOnlyAttribute, LocalizableAttribute, DesignerSerializationVisibilityAttribute,
	/// TypeConverterAttribute) and with null for every other type: .NET finds the static field 'Default' of
	/// any attribute class by reflection.
	/// </summary>
	public class AttributeCollection : ICollection, IEnumerable
	{
		public static readonly AttributeCollection Empty = new AttributeCollection((Attribute[]?)null);

		private readonly Attribute[] _attributes;

		protected AttributeCollection() : this(new Attribute[0])
		{
		}

		public AttributeCollection(params Attribute[]? attributes)
		{
			_attributes = attributes ?? new Attribute[0];
			for (int i = 0; i != _attributes.Length; ++i)
			{
				if (_attributes[i] == null) throw new ArgumentNullException("attributes");
			}
		}

		/// <summary>The attributes of a list with others added; an added attribute replaces the one of the same type.</summary>
		public static AttributeCollection FromExisting(AttributeCollection existing, params Attribute[]? newAttributes)
		{
			if (existing == null) throw new ArgumentNullException("existing");
			if (newAttributes == null) newAttributes = new Attribute[0];

			var merged = new Attribute[existing.Count + newAttributes.Length];
			int actualCount = existing.Count;
			existing.CopyTo(merged, 0);

			for (int i = 0; i != newAttributes.Length; ++i)
			{
				if (newAttributes[i] == null) throw new ArgumentNullException("newAttributes");

				bool match = false;
				for (int existingIndex = 0; existingIndex != existing.Count; ++existingIndex)
				{
					if (merged[existingIndex].TypeId.Equals(newAttributes[i].TypeId))
					{
						match = true;
						merged[existingIndex] = newAttributes[i];
						break;
					}
				}
				if (!match) merged[actualCount++] = newAttributes[i];
			}

			if (actualCount != merged.Length)
			{
				var trimmed = new Attribute[actualCount];
				Array.Copy(merged, trimmed, actualCount);
				merged = trimmed;
			}
			return new AttributeCollection(merged);
		}

		protected virtual Attribute[] Attributes => _attributes;

		public int Count => Attributes.Length;

		public virtual Attribute this[int index] => Attributes[index];

		/// <summary>The attribute of the type, one of a derived type when there is none, otherwise the default attribute of the type or null.</summary>
		public virtual Attribute? this[Type attributeType]
		{
			get
			{
				if (attributeType == null) throw new ArgumentNullException("attributeType");

				Attribute[] attributes = Attributes;
				for (int i = 0; i != attributes.Length; ++i)
				{
					if (attributes[i].GetType() == attributeType) return attributes[i];
				}
				for (int i = 0; i != attributes.Length; ++i)
				{
					if (attributeType.IsAssignableFrom(attributes[i].GetType())) return attributes[i];
				}
				return GetDefaultAttribute(attributeType);
			}
		}

		public bool Contains(Attribute? attribute)
		{
			if (attribute == null) return false;
			Attribute? found = this[attribute.GetType()];
			return found != null && found.Equals(attribute);
		}

		public bool Contains(Attribute[]? attributes)
		{
			if (attributes == null) return true;
			for (int i = 0; i != attributes.Length; ++i)
			{
				if (!Contains(attributes[i])) return false;
			}
			return true;
		}

		/// <summary>The attribute an attribute type stands for where none is applied; see the class for which types have one.</summary>
		protected Attribute? GetDefaultAttribute(Type attributeType)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			if (attributeType == typeof(BrowsableAttribute)) return BrowsableAttribute.Default;
			if (attributeType == typeof(ReadOnlyAttribute)) return ReadOnlyAttribute.Default;
			if (attributeType == typeof(DisplayNameAttribute)) return DisplayNameAttribute.Default;
			if (attributeType == typeof(DescriptionAttribute)) return DescriptionAttribute.Default;
			if (attributeType == typeof(CategoryAttribute)) return CategoryAttribute.Default;
			if (attributeType == typeof(DesignOnlyAttribute)) return DesignOnlyAttribute.Default;
			if (attributeType == typeof(LocalizableAttribute)) return LocalizableAttribute.Default;
			if (attributeType == typeof(DesignerSerializationVisibilityAttribute)) return DesignerSerializationVisibilityAttribute.Default;
			if (attributeType == typeof(TypeConverterAttribute)) return TypeConverterAttribute.Default;
			return null;
		}

		public IEnumerator GetEnumerator() => Attributes.GetEnumerator();

		public bool Matches(Attribute? attribute)
		{
			Attribute[] attributes = Attributes;
			for (int i = 0; i != attributes.Length; ++i)
			{
				if (attributes[i].Match(attribute)) return true;
			}
			return false;
		}

		public bool Matches(Attribute[]? attributes)
		{
			if (attributes == null) return true;
			for (int i = 0; i != attributes.Length; ++i)
			{
				if (!Matches(attributes[i])) return false;
			}
			return true;
		}

		public void CopyTo(Array array, int index)
		{
			Attribute[] attributes = Attributes;
			Array.Copy(attributes, 0, array, index, attributes.Length);
		}

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => null!;

		int ICollection.Count => Count;

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	/// <summary>
	/// What a property or an event is to code that does not know the type it belongs to: its name and its attributes.
	///
	/// Deviations from .NET: GetSite and GetInvokee are missing, and GetInvocationTarget returns the object
	/// it is given; there are no components, sites and associated objects.
	/// </summary>
	public abstract class MemberDescriptor
	{
		private readonly string _name;
		private readonly string _displayName;
		private readonly int _nameHash;
		private AttributeCollection? _attributeCollection;
		private Attribute[]? _attributes;
		private Attribute[]? _originalAttributes;
		private bool _attributesFiltered;
		private string? _category;
		private string? _description;

		protected MemberDescriptor(string name) : this(name, null)
		{
		}

		protected MemberDescriptor(string name, Attribute[]? attributes)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (name.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "name");

			_name = name;
			_displayName = name;
			_nameHash = name.GetHashCode();
			if (attributes != null) _attributes = attributes;
			_originalAttributes = _attributes;
		}

		protected MemberDescriptor(MemberDescriptor descr)
		{
			if (descr == null) throw new ArgumentNullException("descr");

			_name = descr._name;
			_displayName = _name;
			_nameHash = _name.GetHashCode();
			_attributes = new Attribute[descr.Attributes.Count];
			descr.Attributes.CopyTo(_attributes, 0);
			_attributesFiltered = true;
			_originalAttributes = _attributes;
		}

		/// <summary>A descriptor like another with more attributes; an added attribute replaces the one of the same type.</summary>
		protected MemberDescriptor(MemberDescriptor oldMemberDescriptor, Attribute[]? newAttributes)
		{
			if (oldMemberDescriptor == null) throw new ArgumentNullException("oldMemberDescriptor");

			_name = oldMemberDescriptor.Name;
			_displayName = oldMemberDescriptor.DisplayName;
			_nameHash = _name.GetHashCode();

			var merged = new List<Attribute>();
			AttributeCollection existing = oldMemberDescriptor.Attributes;
			for (int i = 0; i != existing.Count; ++i) merged.Add(existing[i]);
			if (newAttributes != null)
			{
				for (int i = 0; i != newAttributes.Length; ++i) merged.Add(newAttributes[i]);
			}

			_attributes = merged.ToArray();
			_originalAttributes = _attributes;
		}

		protected virtual Attribute[]? AttributeArray
		{
			get
			{
				FilterAttributesIfNeeded();
				return _attributes;
			}
			set
			{
				_attributes = value;
				_originalAttributes = value;
				_attributesFiltered = false;
				_attributeCollection = null;
			}
		}

		public virtual AttributeCollection Attributes => _attributeCollection ??= CreateAttributeCollection();

		public virtual string Category => _category ??= ((CategoryAttribute)Attributes[typeof(CategoryAttribute)]!).Category;

		public virtual string Description => _description ??= ((DescriptionAttribute)Attributes[typeof(DescriptionAttribute)]!).Description;

		public virtual bool IsBrowsable => ((BrowsableAttribute)Attributes[typeof(BrowsableAttribute)]!).Browsable;

		public virtual string Name => _name ?? "";

		protected virtual int NameHashCode => _nameHash;

		public virtual bool DesignTimeOnly => DesignOnlyAttribute.Yes.Equals(Attributes[typeof(DesignOnlyAttribute)]);

		public virtual string DisplayName
		{
			get
			{
				if (!(Attributes[typeof(DisplayNameAttribute)] is DisplayNameAttribute displayName) || displayName.IsDefaultAttribute()) return _displayName;
				return displayName.DisplayName;
			}
		}

		protected virtual AttributeCollection CreateAttributeCollection() => new AttributeCollection(AttributeArray);

		public override bool Equals(object? obj)
		{
			if (ReferenceEquals(this, obj)) return true;
			if (obj == null || obj.GetType() != GetType()) return false;

			var other = (MemberDescriptor)obj;
			FilterAttributesIfNeeded();
			other.FilterAttributesIfNeeded();

			if (other._nameHash != _nameHash) return false;
			if ((other._category == null) != (_category == null) || (_category != null && !other._category!.Equals(_category))) return false;
			if ((other._description == null) != (_description == null) || (_description != null && !other._description!.Equals(_description))) return false;
			if ((other._attributes == null) != (_attributes == null)) return false;

			if (_attributes != null)
			{
				if (_attributes.Length != other._attributes!.Length) return false;
				for (int i = 0; i != _attributes.Length; ++i)
				{
					if (!_attributes[i].Equals(other._attributes[i])) return false;
				}
			}
			return true;
		}

		/// <summary>Adds the attributes of the member to a list; a later attribute replaces an earlier one of the same type.</summary>
		protected virtual void FillAttributes(IList attributeList)
		{
			if (attributeList == null) throw new ArgumentNullException("attributeList");
			if (_originalAttributes != null)
			{
				for (int i = 0; i != _originalAttributes.Length; ++i) attributeList.Add(_originalAttributes[i]);
			}
		}

		private void FilterAttributesIfNeeded()
		{
			if (_attributesFiltered) return;

			var list = new List<Attribute>();
			FillAttributes(list);

			var positions = new Dictionary<object, int>();
			for (int i = 0; i < list.Count;)
			{
				object? typeId = list[i]?.TypeId;
				if (typeId == null)
				{
					list.RemoveAt(i);
				}
				else if (!positions.TryGetValue(typeId, out int saved))
				{
					positions.Add(typeId, i);
					++i;
				}
				else
				{
					list[saved] = list[i];
					list.RemoveAt(i);
				}
			}

			_attributes = list.ToArray();
			_attributesFiltered = true;
		}

		public override int GetHashCode() => _nameHash;

		protected static MethodInfo? FindMethod(Type componentClass, string name, Type[] args, Type returnType) => FindMethod(componentClass, name, args, returnType, true);

		/// <summary>
		/// The method of a type with the name, exactly these parameter types and this return type, or null.
		/// Only a type the program was published with as reflectable (--reflect) has methods to find.
		/// </summary>
		protected static MethodInfo? FindMethod(Type componentClass, string name, Type[] args, Type returnType, bool publicOnly)
		{
			if (componentClass == null) throw new ArgumentNullException("componentClass");

			MethodInfo? found = publicOnly
				? componentClass.GetMethod(name, args)
				: componentClass.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, args, null);
			if (found is not null && found.ReturnType != returnType) found = null;
			return found;
		}

		/// <summary>The object a member is read from or written to for an object that stands for another.</summary>
		protected virtual object? GetInvocationTarget(Type type, object instance)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (instance == null) throw new ArgumentNullException("instance");
			return instance;
		}
	}
}
