using System;
using System.Runtime.InteropServices;
using System.Threading;

// IDynamicInterfaceCastable objects used by several threads at once: each thread casts objects of its own
// and one that all share to interfaces their class does not implement, and calls through them. The code
// that runs waits for a lock, allocates and throws, as any other code of the program may.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal interface ICounter
{
	int Next();
	string Name();
}

internal interface IShared
{
	long Add(long value);
	void Fail(int code);
}

[DynamicInterfaceCastableImplementation]
internal interface ICounterImpl : ICounter
{
	int ICounter.Next() => ((Source)(object)this).Step();
	string ICounter.Name() => "counter " + ((Source)(object)this).Id;
}

[DynamicInterfaceCastableImplementation]
internal interface ISharedImpl : IShared
{
	long IShared.Add(long value)
	{
		var source = (Source)(object)this;
		lock (source)
		{
			source.Total += value;
			return source.Total;
		}
	}

	void IShared.Fail(int code) => throw new InvalidOperationException("code " + code);
}

internal sealed class Source : IDynamicInterfaceCastable
{
	private int step;

	public Source(int id)
	{
		Id = id;
	}

	public int Id { get; }
	public long Total;

	public int Step() => ++step;

	public bool IsInterfaceImplemented(RuntimeTypeHandle interfaceType, bool throwIfNotImplemented)
	{
		Type type = Type.GetTypeFromHandle(interfaceType);
		return type == typeof(ICounter) || type == typeof(IShared);
	}

	public RuntimeTypeHandle GetInterfaceImplementation(RuntimeTypeHandle interfaceType)
	{
		Type type = Type.GetTypeFromHandle(interfaceType);
		if (type == typeof(ICounter)) return typeof(ICounterImpl).TypeHandle;
		if (type == typeof(IShared)) return typeof(ISharedImpl).TypeHandle;
		return default;
	}
}

internal static class Program
{
	private const int Threads = 4;
	private const int Rounds = 2000;

	private static readonly object shared = new Source(0);
	private static readonly long[] sums = new long[Threads];
	private static readonly int[] caught = new int[Threads];
	private static readonly string[] names = new string[Threads];

	private static void Main()
	{
		var threads = new Thread[Threads];
		for (int i = 0; i < Threads; ++i)
		{
			int index = i;
			threads[i] = new Thread(() => Work(index));
			threads[i].Start();
		}
		foreach (Thread thread in threads) thread.Join();

		for (int i = 0; i < Threads; ++i)
		{
			Console.WriteLine("thread " + i + ": " + names[i] + ", sum " + sums[i] + ", caught " + caught[i]);
		}
		Console.WriteLine("shared total: " + ((Source)shared).Total);
		Console.WriteLine("shared is ICounter: " + (shared is ICounter) + ", is IDisposable: " + (shared is IDisposable));
	}

	private static void Work(int index)
	{
		long sum = 0;
		object own = new Source(index + 1);
		for (int round = 0; round < Rounds; ++round)
		{
			// a new object every so often, so that the collector has something to do while others call
			if (round % 500 == 499) own = new Source(index + 1);

			var counter = (ICounter)own;
			sum += counter.Next();
			if (own is IShared mine) sum += mine.Add(1) > 0 ? 1 : 0;

			((IShared)shared).Add(index + 1);
			if (round % 400 == 0)
			{
				try
				{
					((IShared)shared).Fail(round);
				}
				catch (InvalidOperationException exception) when (exception.Message == "code " + round)
				{
					++caught[index];
				}
			}
		}
		names[index] = ((ICounter)own).Name();
		sums[index] = sum;
	}
}
