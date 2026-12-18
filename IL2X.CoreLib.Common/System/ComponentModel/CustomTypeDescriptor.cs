using System.Collections;

namespace System.ComponentModel
{
	/// <summary>
	/// An object that says itself which properties, events and attributes it has: TypeDescriptor asks it
	/// instead of its type.
	/// </summary>
	public interface ICustomTypeDescriptor
	{
		AttributeCollection GetAttributes();

		/// <summary>The name of the class of the object, or null for the name of its type.</summary>
		string? GetClassName();

		/// <summary>The name of the object, or null when it has none.</summary>
		string? GetComponentName();

		TypeConverter? GetConverter();

		EventDescriptor? GetDefaultEvent();

		PropertyDescriptor? GetDefaultProperty();

		object? GetEditor(Type editorBaseType);

		EventDescriptorCollection GetEvents();

		EventDescriptorCollection GetEvents(Attribute[]? attributes);

		PropertyDescriptorCollection GetProperties();

		PropertyDescriptorCollection GetProperties(Attribute[]? attributes);

		/// <summary>The object a property is read from and written to.</summary>
		object? GetPropertyOwner(PropertyDescriptor? pd);
	}

	/// <summary>
	/// A description of an object that passes every question on to another description, or answers with
	/// nothing when it has none: a class derives from it and answers the questions it knows about.
	/// </summary>
	public abstract class CustomTypeDescriptor : ICustomTypeDescriptor
	{
		private readonly ICustomTypeDescriptor? _parent;

		protected CustomTypeDescriptor()
		{
		}

		protected CustomTypeDescriptor(ICustomTypeDescriptor? parent)
		{
			_parent = parent;
		}

		public virtual AttributeCollection GetAttributes() => _parent != null ? _parent.GetAttributes() : AttributeCollection.Empty;

		public virtual string? GetClassName() => _parent?.GetClassName();

		public virtual string? GetComponentName() => _parent?.GetComponentName();

		public virtual TypeConverter? GetConverter() => _parent != null ? _parent.GetConverter() : new TypeConverter();

		public virtual EventDescriptor? GetDefaultEvent() => _parent?.GetDefaultEvent();

		public virtual PropertyDescriptor? GetDefaultProperty() => _parent?.GetDefaultProperty();

		public virtual object? GetEditor(Type editorBaseType) => _parent?.GetEditor(editorBaseType);

		public virtual EventDescriptorCollection GetEvents() => _parent != null ? _parent.GetEvents() : EventDescriptorCollection.Empty;

		public virtual EventDescriptorCollection GetEvents(Attribute[]? attributes) => _parent != null ? _parent.GetEvents(attributes) : EventDescriptorCollection.Empty;

		public virtual PropertyDescriptorCollection GetProperties() => _parent != null ? _parent.GetProperties() : PropertyDescriptorCollection.Empty;

		public virtual PropertyDescriptorCollection GetProperties(Attribute[]? attributes) => _parent != null ? _parent.GetProperties(attributes) : PropertyDescriptorCollection.Empty;

		public virtual object? GetPropertyOwner(PropertyDescriptor? pd) => _parent?.GetPropertyOwner(pd);
	}

	/// <summary>The order a list is sorted in.</summary>
	public enum ListSortDirection
	{
		Ascending = 0,
		Descending = 1
	}

	/// <summary>A list that tells when it changes and that can be sorted and searched by a property of its items.</summary>
	public interface IBindingList : IList, ICollection, IEnumerable
	{
		bool AllowNew { get; }

		/// <summary>Adds a new item to the list and returns it.</summary>
		object? AddNew();

		bool AllowEdit { get; }

		bool AllowRemove { get; }

		bool SupportsChangeNotification { get; }

		bool SupportsSearching { get; }

		bool SupportsSorting { get; }

		bool IsSorted { get; }

		PropertyDescriptor? SortProperty { get; }

		ListSortDirection SortDirection { get; }

		event ListChangedEventHandler ListChanged;

		void AddIndex(PropertyDescriptor property);

		void ApplySort(PropertyDescriptor property, ListSortDirection direction);

		/// <summary>The index of the item whose property has the value, or -1.</summary>
		int Find(PropertyDescriptor property, object key);

		void RemoveIndex(PropertyDescriptor property);

		void RemoveSort();
	}

	/// <summary>A list that says which properties its items have, also while it is empty.</summary>
	public interface ITypedList
	{
		string GetListName(PropertyDescriptor[]? listAccessors);

		PropertyDescriptorCollection GetItemProperties(PropertyDescriptor[]? listAccessors);
	}
}
