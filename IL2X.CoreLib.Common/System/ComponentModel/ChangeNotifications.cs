using System.Collections;

namespace System.ComponentModel
{
	/// <summary>Data of the event an object raises after one of its properties changed.</summary>
	public class PropertyChangedEventArgs : EventArgs
	{
		public PropertyChangedEventArgs(string? propertyName)
		{
			PropertyName = propertyName;
		}

		/// <summary>The name of the property; null or empty when all properties may have changed.</summary>
		public virtual string? PropertyName { get; }
	}

	public delegate void PropertyChangedEventHandler(object? sender, PropertyChangedEventArgs e);

	/// <summary>An object that tells when one of its properties changed.</summary>
	public interface INotifyPropertyChanged
	{
		event PropertyChangedEventHandler? PropertyChanged;
	}

	/// <summary>Data of the event an object raises before one of its properties changes.</summary>
	public class PropertyChangingEventArgs : EventArgs
	{
		public PropertyChangingEventArgs(string? propertyName)
		{
			PropertyName = propertyName;
		}

		/// <summary>The name of the property; null or empty when all properties may be about to change.</summary>
		public virtual string? PropertyName { get; }
	}

	public delegate void PropertyChangingEventHandler(object? sender, PropertyChangingEventArgs e);

	/// <summary>An object that tells when one of its properties is about to change.</summary>
	public interface INotifyPropertyChanging
	{
		event PropertyChangingEventHandler? PropertyChanging;
	}

	/// <summary>Data of the event an object raises when the errors of one of its properties changed.</summary>
	public class DataErrorsChangedEventArgs : EventArgs
	{
		public DataErrorsChangedEventArgs(string? propertyName)
		{
			PropertyName = propertyName;
		}

		/// <summary>The name of the property; null or empty for the errors of the object as a whole.</summary>
		public virtual string? PropertyName { get; }
	}

	/// <summary>An object that tells what is wrong with the values of its properties.</summary>
	public interface INotifyDataErrorInfo
	{
		bool HasErrors { get; }

		IEnumerable GetErrors(string? propertyName);

		event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
	}

	/// <summary>How a list changed.</summary>
	public enum ListChangedType
	{
		Reset = 0,
		ItemAdded = 1,
		ItemDeleted = 2,
		ItemMoved = 3,
		ItemChanged = 4,
		PropertyDescriptorAdded = 5,
		PropertyDescriptorDeleted = 6,
		PropertyDescriptorChanged = 7
	}

	/// <summary>
	/// Data of the event a list raises after it changed.
	/// </summary>
	public class ListChangedEventArgs : EventArgs
	{
		public ListChangedEventArgs(ListChangedType listChangedType, int newIndex) : this(listChangedType, newIndex, -1) { }

		/// <summary>An item changed in one of its properties.</summary>
		public ListChangedEventArgs(ListChangedType listChangedType, int newIndex, PropertyDescriptor? propDesc) : this(listChangedType, newIndex)
		{
			PropertyDescriptor = propDesc;
			OldIndex = newIndex;
		}

		/// <summary>The properties of the items changed: one was added, removed or is another now.</summary>
		public ListChangedEventArgs(ListChangedType listChangedType, PropertyDescriptor? propDesc)
		{
			ListChangedType = listChangedType;
			PropertyDescriptor = propDesc;
		}

		public ListChangedEventArgs(ListChangedType listChangedType, int newIndex, int oldIndex)
		{
			ListChangedType = listChangedType;
			NewIndex = newIndex;
			OldIndex = oldIndex;
		}

		public ListChangedType ListChangedType { get; }

		/// <summary>The index of the item that was added, changed or deleted, or where a moved item is now.</summary>
		public int NewIndex { get; }

		/// <summary>The index a moved item had before; -1 for every other change.</summary>
		public int OldIndex { get; }

		/// <summary>The property that changed, or null.</summary>
		public PropertyDescriptor? PropertyDescriptor { get; }
	}

	public delegate void ListChangedEventHandler(object? sender, ListChangedEventArgs e);

	/// <summary>Data of the event a list raises before it adds a new item: a handler can provide the item.</summary>
	public class AddingNewEventArgs : EventArgs
	{
		public AddingNewEventArgs() { }

		public AddingNewEventArgs(object? newObject)
		{
			NewObject = newObject;
		}

		/// <summary>The item to add; null to let the list create one.</summary>
		public object? NewObject { get; set; }
	}

	public delegate void AddingNewEventHandler(object? sender, AddingNewEventArgs e);
}
