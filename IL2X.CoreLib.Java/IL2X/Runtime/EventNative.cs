using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// The events of the types the program was published with as reflectable (--reflect), which
	/// System.Reflection.EventInfo is built on. Types are named by their row (see <see cref="MemberNative"/>),
	/// the methods of an event by their index in the table of <see cref="MethodNative"/>.
	/// </summary>
	internal static class EventNative
	{
		/// <summary>
		/// The number of events the type declares. Only a program that calls this keeps the events of its
		/// reflectable types, and with them their methods (the compiler looks for calls of this method).
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Count(int row) => RuntimeType.FromHandle(row).Rows(RuntimeType.EventsField).Length;

		internal static string Name(int row, int index) => RuntimeType.FromHandle(row).Rows(RuntimeType.EventsField)[index][0];

		/// <summary>The method that adds a handler to the event, or -1.</summary>
		internal static int Adder(int row, int index) => TableText.Int(RuntimeType.FromHandle(row).Rows(RuntimeType.EventsField)[index][1]);

		/// <summary>The method that removes a handler from the event, or -1.</summary>
		internal static int Remover(int row, int index) => TableText.Int(RuntimeType.FromHandle(row).Rows(RuntimeType.EventsField)[index][2]);
	}
}
