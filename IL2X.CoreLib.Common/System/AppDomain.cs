using System.Reflection;
using System.Runtime.ExceptionServices;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// The one application domain of the program.
	///
	/// Deviations from .NET:
	/// - <see cref="GetAssemblies"/> returns every assembly the program was compiled from, from the start:
	///   nothing is loaded while the program runs, so the list never grows.
	/// - The events take handlers, but none of them is ever raised: an exception nobody catches is reported
	///   by the runtime without running managed code (<see cref="UnhandledException"/>,
	///   <see cref="FirstChanceException"/>), no code runs after Main returns (<see cref="ProcessExit"/>),
	///   and nothing is loaded or looked for at run time (<see cref="AssemblyLoad"/>,
	///   <see cref="AssemblyResolve"/>, <see cref="TypeResolve"/>, <see cref="ResourceResolve"/>).
	/// - Running the program of another assembly, creating objects by the names of their assembly and type,
	///   principals and the monitoring counters are left out.
	/// </summary>
	public sealed class AppDomain : MarshalByRefObject
	{
		private static readonly AppDomain s_domain = new AppDomain();

		private AppDomain() { }

		public static AppDomain CurrentDomain => s_domain;

		/// <summary>The directory of the executable: <see cref="AppContext.BaseDirectory"/>.</summary>
		public string BaseDirectory => AppContext.BaseDirectory;

		public string? RelativeSearchPath => null;

		public string? DynamicDirectory => null;

		public AppDomainSetup SetupInformation => new AppDomainSetup();

		/// <summary>The name of the assembly with the entry point of the program.</summary>
		public string FriendlyName
		{
			get
			{
				Assembly? assembly = Assembly.GetEntryAssembly();
				return assembly != null ? assembly.GetName().Name! : "DefaultDomain";
			}
		}

		public int Id => 1;

		public bool IsFullyTrusted => true;

		public bool IsHomogenous => true;

		public bool ShadowCopyFiles => false;

#pragma warning disable CS0067 // the events are never raised, see above
		public event UnhandledExceptionEventHandler? UnhandledException;

		public event EventHandler<FirstChanceExceptionEventArgs>? FirstChanceException;

		public event EventHandler? ProcessExit;

		public event EventHandler? DomainUnload;

		public event AssemblyLoadEventHandler? AssemblyLoad;

		public event ResolveEventHandler? AssemblyResolve;

		public event ResolveEventHandler? TypeResolve;

		public event ResolveEventHandler? ResourceResolve;
#pragma warning restore CS0067

		public bool IsDefaultAppDomain() => true;

		public bool IsFinalizingForUnload() => false;

		/// <summary>The assemblies the program was compiled from, the core library first.</summary>
		public Assembly[] GetAssemblies()
		{
			var assemblies = new Assembly[AssemblyNative.Count()];
			for (int i = 0; i != assemblies.Length; ++i) assemblies[i] = RuntimeAssembly.Get(i);
			return assemblies;
		}

		public Assembly[] ReflectionOnlyGetAssemblies() => new Assembly[0];

		/// <summary>The assembly of the program with the name: <see cref="Assembly.Load(string)"/>.</summary>
		public Assembly Load(string assemblyString) => Assembly.Load(assemblyString);

		public Assembly Load(AssemblyName assemblyRef) => Assembly.Load(assemblyRef);

		public string ApplyPolicy(string assemblyName)
		{
			if (assemblyName == null) throw new ArgumentNullException("assemblyName");
			if (assemblyName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "assemblyName");
			return assemblyName;
		}

		/// <summary>A value <see cref="SetData"/> has stored: <see cref="AppContext.GetData"/>.</summary>
		public object? GetData(string name) => AppContext.GetData(name);

		public void SetData(string name, object? data) => AppContext.SetData(name, data);

		public bool? IsCompatibilitySwitchSet(string value)
		{
			return AppContext.TryGetSwitch(value, out bool result) ? result : default(bool?);
		}

		/// <summary>There is one domain: always throws PlatformNotSupportedException.</summary>
		public static AppDomain CreateDomain(string friendlyName)
		{
			if (friendlyName == null) throw new ArgumentNullException("friendlyName");
			throw new PlatformNotSupportedException("Secondary AppDomains are not supported on this platform.");
		}

		/// <summary>The domain cannot be unloaded: always throws CannotUnloadAppDomainException.</summary>
		public static void Unload(AppDomain domain)
		{
			if (domain == null) throw new ArgumentNullException("domain");
			throw new CannotUnloadAppDomainException("Operation is not supported on this platform.");
		}

		[Obsolete("AppDomain.GetCurrentThreadId has been deprecated because it does not provide a stable Id when managed threads are running on fibers (aka lightweight threads). To get a stable identifier for a managed thread, use the ManagedThreadId property on Thread instead.")]
		public static int GetCurrentThreadId() => Environment.CurrentManagedThreadId;

		public override string ToString() => "Name:" + FriendlyName + Environment.NewLine + "There are no context policies.";
	}

	/// <summary>How the domain was set up: where the program is.</summary>
	public sealed class AppDomainSetup
	{
		internal AppDomainSetup() { }

		public string? ApplicationBase => AppContext.BaseDirectory;

		public string? TargetFrameworkName => AppContext.TargetFrameworkName;
	}

	/// <summary>The base class of objects that .NET Framework could reach from another application domain.</summary>
	public abstract class MarshalByRefObject
	{
		protected MarshalByRefObject() { }

		protected MarshalByRefObject MemberwiseClone(bool cloneIdentity) => (MarshalByRefObject)MemberwiseClone();
	}

	public class CannotUnloadAppDomainException : SystemException
	{
		public CannotUnloadAppDomainException() : base("Attempt to unload the AppDomain failed.") { }
		public CannotUnloadAppDomainException(string? message) : base(message) { }
		public CannotUnloadAppDomainException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>Data of the event for an exception nobody caught.</summary>
	public class UnhandledExceptionEventArgs : EventArgs
	{
		public UnhandledExceptionEventArgs(object exception, bool isTerminating)
		{
			ExceptionObject = exception;
			IsTerminating = isTerminating;
		}

		public object ExceptionObject { get; }

		public bool IsTerminating { get; }
	}

	public delegate void UnhandledExceptionEventHandler(object sender, UnhandledExceptionEventArgs e);

	/// <summary>Data of the events for an assembly, a type or a resource that was not found.</summary>
	public class ResolveEventArgs : EventArgs
	{
		public ResolveEventArgs(string name)
		{
			Name = name;
		}

		public ResolveEventArgs(string name, Assembly? requestingAssembly)
		{
			Name = name;
			RequestingAssembly = requestingAssembly;
		}

		public string Name { get; }

		public Assembly? RequestingAssembly { get; }
	}

	public delegate Assembly? ResolveEventHandler(object? sender, ResolveEventArgs args);

	/// <summary>Data of the event for an assembly that was loaded.</summary>
	public class AssemblyLoadEventArgs : EventArgs
	{
		public AssemblyLoadEventArgs(Assembly loadedAssembly)
		{
			LoadedAssembly = loadedAssembly;
		}

		public Assembly LoadedAssembly { get; }
	}

	public delegate void AssemblyLoadEventHandler(object? sender, AssemblyLoadEventArgs args);
}

namespace System.Runtime.ExceptionServices
{
	/// <summary>Data of the event for an exception that was thrown, before anything handles it.</summary>
	public class FirstChanceExceptionEventArgs : EventArgs
	{
		public FirstChanceExceptionEventArgs(Exception exception)
		{
			Exception = exception;
		}

		public Exception Exception { get; }
	}
}
