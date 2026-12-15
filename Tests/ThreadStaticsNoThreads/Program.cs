using System;
using System.Collections.Generic;

// Thread static fields in a program that never starts a thread: they are the fields of its one thread.
internal static class Program
{
	[ThreadStatic] private static int t_count;
	[ThreadStatic] private static string? t_name;
	[ThreadStatic] private static List<string>? t_list;
	[ThreadStatic] private static decimal t_money = 12.5m;
	[ThreadStatic] private static (int Left, object? Right) t_pair;

	private static int s_shared = 3;

	private static void Main()
	{
		Console.WriteLine("at first: " + t_count + ", " + (t_name ?? "null") + ", " + (t_list == null ? "null" : "a list") + ", " + t_money + ", " + t_pair.Left + " " + (t_pair.Right ?? "null"));
		for (int i = 0; i < 10; i++)
		{
			t_count += i;
			(t_list ??= new List<string>()).Add("item " + i);
		}
		t_name = "the main thread";
		t_money *= 2;
		t_pair = (t_count, t_list);
		GC.Collect();
		Console.WriteLine("then: " + t_count + ", " + t_name + ", " + string.Join(" ", t_list!) + ", " + t_money + ", " + t_pair.Left + " " + ReferenceEquals(t_pair.Right, t_list) + ", shared " + s_shared);
	}
}