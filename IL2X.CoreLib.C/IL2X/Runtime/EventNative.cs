using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_memberevent.h: the events of the types the program was published with as reflectable
	/// (--reflect), which System.Reflection.EventInfo is built on. Types are named by their row in the table
	/// of <see cref="MemberNative"/>, the methods of an event by their index in the table of
	/// <see cref="MethodNative"/>.
	/// </summary>
	internal static unsafe class EventNative
	{
		/// <summary>
		/// The number of events the type declares. Only a program that calls this keeps the events of its
		/// reflectable types, and with them their methods (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_member_event_count", Header = "il2x_memberevent.h")]
		internal static extern int Count(int row);

		/// <summary>The name as UTF-8; null when names are stripped.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_event_name", Header = "il2x_memberevent.h")]
		internal static extern byte* Name(int row, int index);

		/// <summary>The method that adds a handler to the event, or -1.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_event_adder", Header = "il2x_memberevent.h")]
		internal static extern int Adder(int row, int index);

		/// <summary>The method that removes a handler from the event, or -1.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_event_remover", Header = "il2x_memberevent.h")]
		internal static extern int Remover(int row, int index);
	}
}
