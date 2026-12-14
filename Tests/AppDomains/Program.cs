// The application domain of a program: what it tells about the program, the assemblies the program is made
// of, the data kept with it, and that there is only one.
using System;
using System.Reflection;
using System.Runtime.ExceptionServices;

internal static class Program
{
	private static void Main()
	{
		Domain();
		Assemblies();
		Data();
		OnlyOne();
		Events();
	}

	private static void Domain()
	{
		Console.WriteLine("-- the domain");
		AppDomain domain = AppDomain.CurrentDomain;
		Console.WriteLine("same object: " + ReferenceEquals(domain, AppDomain.CurrentDomain) + ", is a MarshalByRefObject: " + (domain is MarshalByRefObject));
		Console.WriteLine("name: " + domain.FriendlyName + ", id: " + domain.Id + ", default: " + domain.IsDefaultAppDomain() + ", trusted: " + domain.IsFullyTrusted + ", homogenous: " + domain.IsHomogenous);
		Console.WriteLine("base directory: " + (domain.BaseDirectory == AppContext.BaseDirectory) + ", of the setup: " + (domain.SetupInformation.ApplicationBase == AppContext.BaseDirectory));
		Console.WriteLine("search path: " + (domain.RelativeSearchPath ?? "null") + ", dynamic directory: " + (domain.DynamicDirectory ?? "null") + ", shadow copies: " + domain.ShadowCopyFiles
			+ ", unloading: " + domain.IsFinalizingForUnload());
		Console.WriteLine("text: " + domain.ToString().Replace("\r\n", " | ").Replace("\n", " | "));
	}

	// how a serializer looks for an assembly it has the name of
	private static string Find(string name)
	{
		foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
		{
			if (assembly.FullName == name || assembly.GetName().Name == name) return assembly.GetName().Name!;
		}
		return "not found";
	}

	private static void Assemblies()
	{
		Console.WriteLine("-- assemblies");
		AppDomain domain = AppDomain.CurrentDomain;
		Assembly[] assemblies = domain.GetAssemblies();
		Assembly entry = Assembly.GetEntryAssembly()!;
		int entries = 0, cores = 0, nulls = 0;
		foreach (Assembly assembly in assemblies)
		{
			if (assembly == null) ++nulls;
			else if (assembly == entry) ++entries;
			else if (assembly == typeof(object).Assembly) ++cores;
		}
		Console.WriteLine("the program: " + entries + ", the core library: " + cores + ", nothing: " + nulls + ", a new array every time: " + !ReferenceEquals(assemblies, domain.GetAssemblies()));
		Console.WriteLine("by name: " + Find("AppDomains") + ", by full name: " + Find(entry.FullName!) + ", unknown: " + Find("NoSuchAssembly"));
		Console.WriteLine("reflection only: " + domain.ReflectionOnlyGetAssemblies().Length);
		Console.WriteLine("loaded: " + (domain.Load("AppDomains") == entry) + " " + (domain.Load(entry.GetName()) == entry));
		try
		{
			domain.Load("NoSuchAssembly");
		}
		catch (Exception exception)
		{
			Console.WriteLine("unknown: " + exception.GetType().Name);
		}
	}

	private static void Data()
	{
		Console.WriteLine("-- data");
		AppDomain domain = AppDomain.CurrentDomain;
		Console.WriteLine("before: " + (domain.GetData("answer") ?? "null"));
		domain.SetData("answer", 42);
		AppContext.SetData("text", "of the context");
		Console.WriteLine("after: " + domain.GetData("answer") + ", " + AppContext.GetData("answer") + ", " + domain.GetData("text") + ", " + (domain.GetData("Answer") ?? "null"));
		domain.SetData("answer", "changed");
		domain.SetData("text", null);
		for (int i = 0; i != 10; ++i) domain.SetData("name " + i, i);
		Console.WriteLine("changed: " + domain.GetData("answer") + ", " + (domain.GetData("text") ?? "null") + ", " + domain.GetData("name 0") + ", " + domain.GetData("name 9"));
		try
		{
			domain.GetData(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("no name: " + exception.GetType().Name + " " + exception.ParamName);
		}

		Console.WriteLine("switch: " + (domain.IsCompatibilitySwitchSet("Test.Switch")?.ToString() ?? "null"));
		AppContext.SetSwitch("Test.Switch", true);
		Console.WriteLine("switch: " + (domain.IsCompatibilitySwitchSet("Test.Switch")?.ToString() ?? "null"));
	}

	private static void OnlyOne()
	{
		Console.WriteLine("-- only one");
		try
		{
			AppDomain.CreateDomain("other");
		}
		catch (PlatformNotSupportedException exception)
		{
			Console.WriteLine("create: " + exception.GetType().Name + ": " + exception.Message);
		}
		try
		{
			AppDomain.Unload(AppDomain.CurrentDomain);
		}
		catch (CannotUnloadAppDomainException exception)
		{
			Console.WriteLine("unload: " + exception.GetType().Name + ": " + exception.Message + ", a SystemException: " + (exception is SystemException));
		}
		try
		{
			AppDomain.CreateDomain(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("create without a name: " + exception.ParamName);
		}
		try
		{
			AppDomain.Unload(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("unload nothing: " + exception.ParamName);
		}

		Console.WriteLine("policy: " + AppDomain.CurrentDomain.ApplyPolicy("Some.Assembly, Version=1.0.0.0"));
		try
		{
			AppDomain.CurrentDomain.ApplyPolicy("");
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("policy of nothing: " + exception.GetType().Name + " " + exception.ParamName);
		}
		Console.WriteLine("default message: " + new CannotUnloadAppDomainException().Message);
	}

	private static void Events()
	{
		Console.WriteLine("-- events");
		AppDomain domain = AppDomain.CurrentDomain;
		Assembly entry = Assembly.GetEntryAssembly()!;

		UnhandledExceptionEventHandler unhandled = (sender, e) => { };
		EventHandler ended = (sender, e) => { };
		ResolveEventHandler resolve = (sender, e) => null;
		AssemblyLoadEventHandler loaded = (sender, e) => { };
		EventHandler<FirstChanceExceptionEventArgs> thrown = (sender, e) => { };

		domain.UnhandledException += unhandled;
		domain.ProcessExit += ended;
		domain.DomainUnload += ended;
		domain.AssemblyResolve += resolve;
		domain.TypeResolve += resolve;
		domain.ResourceResolve += resolve;
		domain.AssemblyLoad += loaded;
		domain.FirstChanceException += thrown;
		Console.WriteLine("handlers added");

		domain.UnhandledException -= unhandled;
		domain.ProcessExit -= ended;
		domain.DomainUnload -= ended;
		domain.AssemblyResolve -= resolve;
		domain.TypeResolve -= resolve;
		domain.ResourceResolve -= resolve;
		domain.AssemblyLoad -= loaded;
		domain.FirstChanceException -= thrown;
		Console.WriteLine("handlers removed");

		var failure = new InvalidOperationException("failed");
		var unhandledData = new UnhandledExceptionEventArgs(failure, true);
		Console.WriteLine("unhandled: " + ReferenceEquals(unhandledData.ExceptionObject, failure) + " " + unhandledData.IsTerminating + " " + (unhandledData is EventArgs));
		var resolveData = new ResolveEventArgs("Some.Name", entry);
		Console.WriteLine("resolve: " + resolveData.Name + " " + (resolveData.RequestingAssembly == entry) + " " + (new ResolveEventArgs("Other").RequestingAssembly == null));
		Console.WriteLine("load: " + (new AssemblyLoadEventArgs(entry).LoadedAssembly == entry) + ", first chance: " + new FirstChanceExceptionEventArgs(failure).Exception.Message);
		Console.WriteLine("resolved: " + (resolve(domain, resolveData) == null));
	}
}
