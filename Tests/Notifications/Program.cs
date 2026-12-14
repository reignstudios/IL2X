using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

// The interfaces and event data objects use to tell that they changed: INotifyPropertyChanged and
// INotifyPropertyChanging, INotifyCollectionChanged with ObservableCollection<T>, INotifyDataErrorInfo, and the
// data of the events of lists that are bound to something (ListChanged, AddingNew).

internal sealed class Person : INotifyPropertyChanged, INotifyPropertyChanging, INotifyDataErrorInfo
{
	private string _name = "";
	private int _age;

	public event PropertyChangedEventHandler? PropertyChanged;
	public event PropertyChangingEventHandler? PropertyChanging;
	public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

	public string Name
	{
		get => _name;
		set
		{
			if (_name == value) return;
			PropertyChanging?.Invoke(this, new PropertyChangingEventArgs(nameof(Name)));
			_name = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
		}
	}

	public int Age
	{
		get => _age;
		set
		{
			PropertyChanging?.Invoke(this, new PropertyChangingEventArgs(nameof(Age)));
			bool hadErrors = HasErrors;
			_age = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Age)));
			if (hadErrors != HasErrors) ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Age)));
		}
	}

	public bool HasErrors => _age < 0;

	public IEnumerable GetErrors(string? propertyName)
	{
		if (HasErrors && (string.IsNullOrEmpty(propertyName) || propertyName == nameof(Age))) return new[] { "Age cannot be negative" };
		return new string[0];
	}

	public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}

internal sealed class Blocking : ObservableCollection<int>
{
	public void AddQuietly(int value)
	{
		using (BlockReentrancy())
		{
			try
			{
				CheckReentrancy();
				Console.WriteLine("blocked with one handler: no");
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("blocked with one handler: yes");
			}
		}
		Add(value);
	}

	public void Check(string when)
	{
		using (BlockReentrancy())
		{
			try
			{
				CheckReentrancy();
				Console.WriteLine(when + ": allowed");
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine(when + ": refused");
			}
		}
	}
}

internal static class Program
{
	private static void Main()
	{
		Properties();
		EventData();
		Observable();
		Reentrancy();
		ReadOnly();
		Lists();
	}

	private static void Properties()
	{
		Console.WriteLine("-- properties");
		var person = new Person();
		Console.WriteLine((person is INotifyPropertyChanged) + " " + (person is INotifyPropertyChanging) + " " + (person is INotifyDataErrorInfo) + " " + (person is INotifyCollectionChanged));

		PropertyChangedEventHandler changed = (sender, e) => Console.WriteLine("changed " + (e.PropertyName ?? "(all)") + " of " + (ReferenceEquals(sender, person) ? "person" : "?") + ": " + person.Name + " " + person.Age);
		PropertyChangingEventHandler changing = (sender, e) => Console.WriteLine("changing " + e.PropertyName + ": " + person.Name + " " + person.Age);
		person.PropertyChanged += changed;
		person.PropertyChanging += changing;
		((INotifyDataErrorInfo)person).ErrorsChanged += (sender, e) => Console.WriteLine("errors of " + e.PropertyName + ": [" + string.Join("; ", Texts(person.GetErrors(e.PropertyName))) + "]");

		person.Name = "Ada";
		person.Name = "Ada";
		person.Age = 36;
		person.Age = -1;
		Console.WriteLine("errors: " + person.HasErrors + " " + string.Join("; ", Texts(person.GetErrors(null))) + " / " + string.Join("; ", Texts(person.GetErrors("Name"))) + ".");
		person.Age = 37;
		person.Refresh();

		person.PropertyChanged -= changed;
		person.PropertyChanging -= changing;
		person.Name = "Grace";
		Console.WriteLine("unsubscribed: " + person.Name);

		INotifyPropertyChanged notifier = person;
		int count = 0;
		notifier.PropertyChanged += (sender, e) => ++count;
		notifier.PropertyChanged += (sender, e) => ++count;
		person.Name = "Edsger";
		Console.WriteLine("two handlers: " + count);
	}

	private static List<string> Texts(IEnumerable items)
	{
		var texts = new List<string>();
		foreach (object? item in items) texts.Add(item?.ToString() ?? "null");
		return texts;
	}

	private static void EventData()
	{
		Console.WriteLine("-- event data");
		Console.WriteLine(new PropertyChangedEventArgs("Size").PropertyName + " " + (new PropertyChangedEventArgs(null).PropertyName == null)
			+ " " + new PropertyChangingEventArgs("Size").PropertyName + " " + new DataErrorsChangedEventArgs("Size").PropertyName
			+ " " + (new PropertyChangedEventArgs("x") is EventArgs));

		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, "a"));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, "a"));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset, (object?)null));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object?)null, 2));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, 5, 3));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, new List<string> { "a", "b" }));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, new[] { 1, 2, 3 }, 4));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset, (IList?)null, -1));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, "new", "old"));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, "new", "old", 1));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, new[] { "n1", "n2" }, new[] { "o1" }));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, new List<object> { 1 }, new List<object> { 2, 3 }, 7));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, "m", 5, 2));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, new[] { "m1", "m2" }, 0, 3));
		Show(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, (IList?)null, 1, 2));

		Refused("add as reset", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add));
		Refused("replace with one item", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, "a"));
		Refused("reset with an item", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset, "a"));
		Refused("reset with an index", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset, (object?)null, 0));
		Refused("move with a list only", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, new[] { 1 }));
		Refused("add without a list", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (IList?)null));
		Refused("add before the start", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, new[] { 1 }, -2));
		Refused("reset with a list", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset, new[] { 1 }));
		Refused("add as replace", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, "new", "old"));
		Refused("replace without new items", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, null!, new[] { 1 }));
		Refused("replace without old items", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, new[] { 1 }, null!));
		Refused("add as move", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, "a", 1, 2));
		Refused("move to a negative index", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, "a", -1, 2));
		Refused("lists moved to a negative index", () => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, new[] { 1 }, -1, 2));

		// the items of an event cannot be changed, and follow the list they were made of
		var source = new List<string> { "a" };
		IList items = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, source).NewItems!;
		source.Add("b");
		Console.WriteLine("items: " + items.Count + " read-only " + items.IsReadOnly + " fixed " + items.IsFixedSize + " contains b " + items.Contains("b") + " at " + items.IndexOf("b"));
		Refused("adding to the items", () => items.Add("c"));
		Refused("setting an item", () => items[0] = "z");
		Refused("clearing the items", () => { items.Clear(); return null; });
		IList single = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, "only").NewItems!;
		var copy = new object[2];
		single.CopyTo(copy, 1);
		Console.WriteLine("single: " + single.Count + " " + single[0] + " contains " + single.Contains("only") + " " + single.Contains("other") + " copied " + copy[1]);
		Refused("removing from one item", () => { single.RemoveAt(0); return null; });

		Console.WriteLine((int)NotifyCollectionChangedAction.Add + " " + (int)NotifyCollectionChangedAction.Remove + " " + (int)NotifyCollectionChangedAction.Replace
			+ " " + (int)NotifyCollectionChangedAction.Move + " " + (int)NotifyCollectionChangedAction.Reset + " " + NotifyCollectionChangedAction.Move);
	}

	private static void Show(NotifyCollectionChangedEventArgs e)
	{
		Console.WriteLine(e.Action + ": new " + Items(e.NewItems) + " at " + e.NewStartingIndex + ", old " + Items(e.OldItems) + " at " + e.OldStartingIndex);
	}

	private static string Items(IList? items)
	{
		if (items == null) return "none";
		var texts = new List<string>();
		foreach (object? item in items) texts.Add(item?.ToString() ?? "null");
		return "[" + string.Join(",", texts) + "]";
	}

	private static void Refused(string what, Func<object?> action)
	{
		try
		{
			action();
			Console.WriteLine(what + ": accepted");
		}
		catch (Exception exception)
		{
			Console.WriteLine(what + ": " + exception.GetType().Name);
		}
	}

	private static void Observable()
	{
		Console.WriteLine("-- observable collection");
		var collection = new ObservableCollection<string>();
		Console.WriteLine((collection is INotifyCollectionChanged) + " " + (collection is INotifyPropertyChanged) + " " + (collection is Collection<string>) + " " + (collection is IList));
		collection.CollectionChanged += (sender, e) =>
		{
			Console.Write("  " + (ReferenceEquals(sender, collection) ? "" : "? "));
			Show(e);
		};
		((INotifyPropertyChanged)collection).PropertyChanged += (sender, e) => Console.WriteLine("  property " + e.PropertyName);

		Console.WriteLine("add");
		collection.Add("b");
		Console.WriteLine("insert");
		collection.Insert(0, "a");
		collection.Add("c");
		Console.WriteLine("set");
		collection[1] = "B";
		Console.WriteLine("move");
		collection.Move(0, 2);
		Console.WriteLine("now " + string.Join(",", collection));
		Console.WriteLine("remove");
		Console.WriteLine(collection.Remove("B") + " " + collection.Remove("missing"));
		Console.WriteLine("remove at");
		collection.RemoveAt(0);
		Console.WriteLine("through IList");
		((IList)collection).Add("d");
		Console.WriteLine("clear");
		collection.Clear();
		Console.WriteLine("count " + collection.Count);

		var copied = new ObservableCollection<int>(new List<int> { 1, 2, 3 });
		var enumerated = new ObservableCollection<int>(Numbers());
		Console.WriteLine("copies: " + string.Join(",", copied) + " and " + string.Join(",", enumerated));
		Refused("no list", () => new ObservableCollection<int>((List<int>)null!));
		Refused("no items", () => new ObservableCollection<int>((IEnumerable<int>)null!));
		Refused("moving past the end", () => { copied.Move(0, 9); return null; });
		Refused("removing past the end", () => { copied.RemoveAt(9); return null; });

		// without handlers nothing happens but the change
		var quiet = new ObservableCollection<int> { 1, 2 };
		quiet.Move(1, 0);
		quiet[0] = 5;
		Console.WriteLine("quiet: " + string.Join(",", quiet));
	}

	private static IEnumerable<int> Numbers()
	{
		yield return 7;
		yield return 8;
	}

	private static void Reentrancy()
	{
		Console.WriteLine("-- changes from handlers");
		var collection = new ObservableCollection<int>();
		collection.CollectionChanged += (sender, e) =>
		{
			if (e.Action == NotifyCollectionChangedAction.Add && (int)e.NewItems![0]! == 1) collection.Add(2);
		};
		collection.Add(1);
		Console.WriteLine("one handler: " + string.Join(",", collection));

		collection.CollectionChanged += (sender, e) => { };
		try
		{
			collection.Add(1);
			Console.WriteLine("two handlers: " + string.Join(",", collection));
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("two handlers: InvalidOperationException, " + string.Join(",", collection));
		}

		var blocking = new Blocking();
		blocking.Check("no handler");
		blocking.CollectionChanged += (sender, e) => { };
		blocking.AddQuietly(4);
		blocking.CollectionChanged += (sender, e) => { };
		blocking.Check("two handlers");
		blocking.Add(5);
		Console.WriteLine("after the block: " + string.Join(",", blocking));
	}

	private static void ReadOnly()
	{
		Console.WriteLine("-- read-only view");
		var collection = new ObservableCollection<string> { "a" };
		var view = new ReadOnlyObservableCollection<string>(collection);
		((INotifyCollectionChanged)view).CollectionChanged += (sender, e) =>
		{
			Console.Write("  " + (ReferenceEquals(sender, view) ? "view " : "? "));
			Show(e);
		};
		((INotifyPropertyChanged)view).PropertyChanged += (sender, e) => Console.WriteLine("  view property " + e.PropertyName);
		collection.Add("b");
		collection[0] = "A";
		Console.WriteLine(view.Count + " " + view[0] + " " + view.Contains("b") + " " + ((IList)view).IsReadOnly);
		Refused("adding to the view", () => ((IList)view).Add("c"));
	}

	private static void Lists()
	{
		Console.WriteLine("-- lists");
		var added = new ListChangedEventArgs(ListChangedType.ItemAdded, 3);
		var moved = new ListChangedEventArgs(ListChangedType.ItemMoved, 1, 4);
		Console.WriteLine(added.ListChangedType + " " + added.NewIndex + " " + added.OldIndex + ", " + moved.ListChangedType + " " + moved.NewIndex + " " + moved.OldIndex);
		Console.WriteLine((int)ListChangedType.Reset + " " + (int)ListChangedType.ItemDeleted + " " + (int)ListChangedType.ItemChanged + " " + (int)ListChangedType.PropertyDescriptorChanged);

		ListChangedEventHandler listChanged = (sender, e) => Console.WriteLine("list changed: " + e.ListChangedType + " at " + e.NewIndex + " by " + sender);
		listChanged("a list", new ListChangedEventArgs(ListChangedType.Reset, -1));

		AddingNewEventHandler addingNew = (sender, e) => e.NewObject ??= "made by the handler";
		var adding = new AddingNewEventArgs();
		Console.WriteLine(adding.NewObject == null);
		addingNew(null, adding);
		Console.WriteLine(adding.NewObject);
		var given = new AddingNewEventArgs("given");
		addingNew(null, given);
		Console.WriteLine(given.NewObject);
	}
}
