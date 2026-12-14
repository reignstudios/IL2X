namespace System.Threading.Tasks
{
	/// <summary>
	/// What runs tasks.
	/// Deviation from .NET: there is one scheduler, the one of the thread pool (see <see cref="Task"/>), and a
	/// program cannot write its own. The class is there for code that passes <see cref="Default"/> or
	/// <see cref="Current"/> along.
	/// </summary>
	public abstract class TaskScheduler
	{
		private static readonly TaskScheduler s_default = new ThreadPoolTaskScheduler();

		internal TaskScheduler()
		{
		}

		/// <summary>The scheduler that runs tasks on the thread pool.</summary>
		public static TaskScheduler Default => s_default;

		/// <summary>The scheduler of the running task; always <see cref="Default"/>.</summary>
		public static TaskScheduler Current => s_default;

		/// <summary>How many tasks the scheduler runs at the same time at most.</summary>
		public virtual int MaximumConcurrencyLevel => int.MaxValue;

		public int Id => 1;

		internal static void Check(TaskScheduler scheduler)
		{
			if (scheduler == null) throw new ArgumentNullException("scheduler");
		}

		private sealed class ThreadPoolTaskScheduler : TaskScheduler
		{
		}
	}
}
