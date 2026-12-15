using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;

// The interfaces user interface libraries are built on: IObservable<T> and IObserver<T> with their variance,
// ICommand and ISupportInitialize.
internal sealed class Subject<T> : IObservable<T>
{
	private readonly List<IObserver<T>> observers = new List<IObserver<T>>();

	public int Count => observers.Count;

	public IDisposable Subscribe(IObserver<T> observer)
	{
		observers.Add(observer);
		return new Subscription(this, observer);
	}

	public void Next(T value)
	{
		foreach (IObserver<T> observer in observers.ToArray()) observer.OnNext(value);
	}

	public void Complete()
	{
		foreach (IObserver<T> observer in observers.ToArray()) observer.OnCompleted();
		observers.Clear();
	}

	public void Fail(Exception error)
	{
		foreach (IObserver<T> observer in observers.ToArray()) observer.OnError(error);
		observers.Clear();
	}

	private sealed class Subscription : IDisposable
	{
		private readonly Subject<T> subject;
		private readonly IObserver<T> observer;

		public Subscription(Subject<T> subject, IObserver<T> observer)
		{
			this.subject = subject;
			this.observer = observer;
		}

		public void Dispose() => subject.observers.Remove(observer);
	}
}

internal sealed class Printer<T> : IObserver<T>
{
	private readonly string name;

	public Printer(string name) => this.name = name;

	public void OnCompleted() => Console.WriteLine(name + ": completed");
	public void OnError(Exception error) => Console.WriteLine(name + ": error " + error.Message);
	public void OnNext(T value) => Console.WriteLine(name + ": " + value);
}

// an observer as a struct: the interface methods are reached through a box
internal struct Summing : IObserver<int>
{
	public static int Total;

	public void OnCompleted() => Console.WriteLine("sum: " + Total);
	public void OnError(Exception error) { }
	public void OnNext(int value) => Total += value;
}

// a value that is made of another observable
internal sealed class Lengths : IObservable<int>, IObserver<string>
{
	private readonly Subject<int> output = new Subject<int>();

	public Lengths(IObservable<string> source) => source.Subscribe(this);

	public IDisposable Subscribe(IObserver<int> observer) => output.Subscribe(observer);

	public void OnCompleted() => output.Complete();
	public void OnError(Exception error) => output.Fail(error);
	public void OnNext(string value) => output.Next(value.Length);
}

internal sealed class RelayCommand : ICommand
{
	private readonly Action<object?> run;
	private bool enabled;

	public RelayCommand(Action<object?> run) => this.run = run;

	public event EventHandler? CanExecuteChanged;

	public bool Enabled
	{
		get => enabled;
		set
		{
			if (enabled == value) return;
			enabled = value;
			CanExecuteChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	public bool CanExecute(object? parameter) => enabled && parameter != null;
	public void Execute(object? parameter) => run(parameter);
}

internal sealed class Settings : ISupportInitialize
{
	private int depth;
	private int pending;

	public int Width { get; private set; }

	public void BeginInit() => depth++;

	public void EndInit()
	{
		if (--depth == 0)
		{
			Width = pending;
			Console.WriteLine("applied " + Width);
		}
	}

	public void SetWidth(int value)
	{
		if (depth > 0) pending = value;
		else Width = value;
	}
}

internal static class Program
{
	private static void Initialize(object target, int width)
	{
		var initialize = target as ISupportInitialize;
		initialize?.BeginInit();
		((Settings)target).SetWidth(width);
		Console.WriteLine("during: " + ((Settings)target).Width);
		initialize?.EndInit();
	}

	private static void Press(ICommand command, object? parameter)
	{
		if (command.CanExecute(parameter)) command.Execute(parameter);
		else Console.WriteLine("cannot run with " + (parameter ?? "null"));
	}

	private static int Main()
	{
		// subscribe, values, unsubscribe
		var numbers = new Subject<int>();
		IDisposable first = numbers.Subscribe(new Printer<int>("first"));
		IDisposable second = numbers.Subscribe(new Printer<int>("second"));
		numbers.Next(1);
		first.Dispose();
		numbers.Next(2);
		Console.WriteLine(numbers.Count);
		numbers.Subscribe(new Summing());
		numbers.Next(40);
		numbers.Complete();
		Console.WriteLine(numbers.Count);
		second.Dispose();

		// errors
		var failing = new Subject<string>();
		failing.Subscribe(new Printer<string>("text"));
		failing.Next("before");
		failing.Fail(new InvalidOperationException("broken"));
		failing.Next("after");

		// IObserver<in T>: an observer of objects takes strings; IObservable<out T>: a source of strings is one of objects
		var words = new Subject<string>();
		IObserver<object> anything = new Printer<object>("object");
		IObserver<string> narrowed = anything;
		words.Subscribe(narrowed);
		IObservable<object> widened = words;
		widened.Subscribe(new Printer<object>("widened"));
		words.Next("variance");
		Console.WriteLine(widened is IObservable<string>);
		Console.WriteLine((object)words is IObservable<int>);

		// one observable made of another
		var lengths = new Lengths(words);
		lengths.Subscribe(new Printer<int>("length"));
		words.Next("four");
		words.Complete();

		// ICommand
		int runs = 0;
		var command = new RelayCommand(parameter => Console.WriteLine("run " + ++runs + " with " + parameter));
		int changes = 0;
		EventHandler changed = (sender, e) => changes++;
		command.CanExecuteChanged += changed;
		Press(command, "a");
		command.Enabled = true;
		Press(command, "b");
		Press(command, null);
		command.Enabled = true;
		command.CanExecuteChanged -= changed;
		command.Enabled = false;
		Press(command, "c");
		Console.WriteLine(changes);

		// ISupportInitialize
		var settings = new Settings();
		settings.SetWidth(3);
		Console.WriteLine(settings.Width);
		Initialize(settings, 8);
		Console.WriteLine(settings.Width);
		return runs == 1 ? 0 : 1;
	}
}
