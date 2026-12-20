using System.Collections.Generic;
using System.Threading;

namespace System
{
	/// <summary>
	/// A place where every thread keeps a value of its own, see Thread.AllocateDataSlot, Thread.GetData and
	/// Thread.SetData.
	/// Deviation from .NET: the number of a slot is not used again, so the values threads stored in a slot
	/// stay alive after the slot itself is gone.
	/// </summary>
	public sealed class LocalDataStoreSlot
	{
		private static int s_lastIndex = -1;

		/// <summary>The slots that were given a name; guarded by its own lock.</summary>
		internal static readonly Dictionary<string, LocalDataStoreSlot> Named = new Dictionary<string, LocalDataStoreSlot>();

		/// <summary>Where the value of the slot is in the array of values of a thread.</summary>
		internal readonly int Index;

		internal LocalDataStoreSlot()
		{
			Index = Interlocked.Increment(ref s_lastIndex);
		}
	}
}
