namespace System.Threading.Tasks
{
	/// <summary>
	/// What runs tasks.
	/// Deviations from .NET:
	/// - There are two schedulers: the one of the thread pool (<see cref="Default"/>, see <see cref="Task"/>)
	///   and the one of a SynchronizationContext (<see cref="FromCurrentSynchronizationContext"/>), which
	///   posts its tasks to the context. A program cannot write its own.
	/// - <see cref="Current"/> is always <see cref="Default"/>, also inside a task of the other scheduler.
	/// </summary>
	public abstract class TaskScheduler
	{
		private static readonly TaskScheduler s_default = new ThreadPoolTaskScheduler();
		private static int s_lastId;

		private readonly int _id;

		internal TaskScheduler()
		{
			_id = Interlocked.Increment(ref s_lastId);
		}

		/// <summary>The scheduler that runs tasks on the thread pool.</summary>
		public static TaskScheduler Default => s_default;

		/// <summary>The scheduler of the running task; always <see cref="Default"/>.</summary>
		public static TaskScheduler Current => s_default;

		/// <summary>
		/// A scheduler that posts its tasks to the SynchronizationContext of the calling thread, so that they
		/// run where the context runs its callbacks: on the thread of a user interface, usually.
		/// </summary>
		public static TaskScheduler FromCurrentSynchronizationContext()
		{
			SynchronizationContext? context = SynchronizationContext.Current;
			if (context == null) throw new InvalidOperationException("The current SynchronizationContext may not be used as a TaskScheduler.");
			return new SynchronizationContextTaskScheduler(context);
		}

		/// <summary>How many tasks the scheduler runs at the same time at most.</summary>
		public virtual int MaximumConcurrencyLevel => int.MaxValue;

		public int Id => _id;

		/// <summary>Checks the scheduler a task is started with. Returns what the creation options of the task have to say about it.</summary>
		internal static TaskCreationOptions Check(TaskScheduler scheduler)
		{
			if (scheduler == null) throw new ArgumentNullException("scheduler");
			return scheduler == s_default ? TaskCreationOptions.None : Task.OwnScheduler;
		}

		/// <summary>Has the task, which waits to run, run later.</summary>
		internal abstract void Queue(Task task);

		/// <summary>Whether the calling thread may run a task of the scheduler itself, right away.</summary>
		internal abstract bool CanRunInline { get; }

		private sealed class ThreadPoolTaskScheduler : TaskScheduler
		{
			internal override void Queue(Task task) => task.Schedule();

			internal override bool CanRunInline => true;
		}

		private sealed class SynchronizationContextTaskScheduler : TaskScheduler
		{
			private static readonly SendOrPostCallback s_run = Run;

			private readonly SynchronizationContext _context;

			internal SynchronizationContextTaskScheduler(SynchronizationContext context)
			{
				_context = context;
			}

			public override int MaximumConcurrencyLevel => 1;

			internal override void Queue(Task task) => _context.Post(s_run, task);

			internal override bool CanRunInline => SynchronizationContext.Current == _context;

			private static void Run(object? task) => ((Task)task!).Execute();
		}
	}
}
