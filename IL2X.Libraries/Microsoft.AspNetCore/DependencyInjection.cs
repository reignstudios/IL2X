using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using IL2X.Runtime;
using Microsoft.Extensions.Options;

// Services: the objects a program is made of, described in a collection and made when they are asked for.
//
// Deviations from .NET (Microsoft.Extensions.DependencyInjection):
// - A service is made by code the compiler generates for the type that the program names in AddSingleton<T>(),
//   AddScoped<TService, TImplementation>() and so on (see IL2X.Runtime.ServiceActivator): it calls the public
//   constructor with the most parameters that are all services. There is no reflection, so there are no
//   registrations of types that are only known when the program runs (AddSingleton(Type, Type)), and no
//   default values for constructor parameters that are no services.
// - Types of generic definitions are not made for the type that is asked for (ILogger<T>, IOptions<T> of
//   options nobody configured, IEnumerable<T> of all services of a type): what is asked for has to be
//   registered as it is.
// - No keyed services, no validation of scopes, no check for services that need each other in a circle.

namespace Microsoft.Extensions.DependencyInjection
{
	/// <summary>How long a service lives.</summary>
	public enum ServiceLifetime
	{
		/// <summary>One object for the program.</summary>
		Singleton,

		/// <summary>One object for every scope: for every request of a web application.</summary>
		Scoped,

		/// <summary>A new object every time.</summary>
		Transient
	}

	/// <summary>A service: its type, how long it lives and where its object comes from.</summary>
	public class ServiceDescriptor
	{
		internal readonly Func<ServiceResolver, object>? Activator;

		/// <summary>A service that is an object the program made.</summary>
		public ServiceDescriptor(Type serviceType, object instance)
		{
			ServiceType = serviceType ?? throw new ArgumentNullException("serviceType");
			ImplementationInstance = instance ?? throw new ArgumentNullException("instance");
			Lifetime = ServiceLifetime.Singleton;
		}

		/// <summary>A service that a function of the program makes.</summary>
		public ServiceDescriptor(Type serviceType, Func<IServiceProvider, object> factory, ServiceLifetime lifetime)
		{
			ServiceType = serviceType ?? throw new ArgumentNullException("serviceType");
			ImplementationFactory = factory ?? throw new ArgumentNullException("factory");
			Lifetime = lifetime;
		}

		/// <summary>A service that is made by calling a constructor of a type (see ServiceActivator).</summary>
		internal ServiceDescriptor(Type serviceType, Type implementationType, Func<ServiceResolver, object> activator, ServiceLifetime lifetime)
		{
			ServiceType = serviceType;
			ImplementationType = implementationType;
			Activator = activator;
			Lifetime = lifetime;
		}

		public Type ServiceType { get; }
		public Type? ImplementationType { get; }
		public object? ImplementationInstance { get; }
		public Func<IServiceProvider, object>? ImplementationFactory { get; }
		public ServiceLifetime Lifetime { get; }

		public static ServiceDescriptor Describe<TService, TImplementation>(ServiceLifetime lifetime)
			where TService : class
			where TImplementation : class, TService
		{
			return new ServiceDescriptor(typeof(TService), typeof(TImplementation), resolver => ServiceActivator.Create(typeof(TImplementation), resolver), lifetime);
		}

		public static ServiceDescriptor Singleton<TService, TImplementation>() where TService : class where TImplementation : class, TService
			=> Describe<TService, TImplementation>(ServiceLifetime.Singleton);

		public static ServiceDescriptor Scoped<TService, TImplementation>() where TService : class where TImplementation : class, TService
			=> Describe<TService, TImplementation>(ServiceLifetime.Scoped);

		public static ServiceDescriptor Transient<TService, TImplementation>() where TService : class where TImplementation : class, TService
			=> Describe<TService, TImplementation>(ServiceLifetime.Transient);

		public static ServiceDescriptor Singleton<TService>(TService implementationInstance) where TService : class
			=> new ServiceDescriptor(typeof(TService), implementationInstance);

		public static ServiceDescriptor Describe(Type serviceType, Func<IServiceProvider, object> implementationFactory, ServiceLifetime lifetime)
			=> new ServiceDescriptor(serviceType, implementationFactory, lifetime);

		public override string ToString()
		{
			string text = "ServiceType: " + ServiceType + " Lifetime: " + Lifetime + " ";
			if (ImplementationType != null) return text + "ImplementationType: " + ImplementationType;
			if (ImplementationFactory != null) return text + "ImplementationFactory";
			return text + "ImplementationInstance: " + ImplementationInstance;
		}
	}

	/// <summary>The services of a program, in the order they were added. For a type that was added more than once the last counts.</summary>
	public interface IServiceCollection : IList<ServiceDescriptor>
	{
	}

	public class ServiceCollection : IServiceCollection
	{
		private readonly List<ServiceDescriptor> _descriptors = new List<ServiceDescriptor>();
		private bool _readOnly;

		public int Count => _descriptors.Count;
		public bool IsReadOnly => _readOnly;

		public ServiceDescriptor this[int index]
		{
			get => _descriptors[index];
			set
			{
				CheckReadOnly();
				_descriptors[index] = value;
			}
		}

		private void CheckReadOnly()
		{
			if (_readOnly) throw new InvalidOperationException("The service collection cannot be modified because it is read-only.");
		}

		/// <summary>No more changes: the services of the collection are in use.</summary>
		public void MakeReadOnly() => _readOnly = true;

		public void Add(ServiceDescriptor item)
		{
			if (item == null) throw new ArgumentNullException("item");
			CheckReadOnly();
			_descriptors.Add(item);
		}

		public void Clear()
		{
			CheckReadOnly();
			_descriptors.Clear();
		}

		public bool Contains(ServiceDescriptor item) => _descriptors.Contains(item);
		public void CopyTo(ServiceDescriptor[] array, int arrayIndex) => _descriptors.CopyTo(array, arrayIndex);
		public int IndexOf(ServiceDescriptor item) => _descriptors.IndexOf(item);

		public void Insert(int index, ServiceDescriptor item)
		{
			CheckReadOnly();
			_descriptors.Insert(index, item);
		}

		public bool Remove(ServiceDescriptor item)
		{
			CheckReadOnly();
			return _descriptors.Remove(item);
		}

		public void RemoveAt(int index)
		{
			CheckReadOnly();
			_descriptors.RemoveAt(index);
		}

		public IEnumerator<ServiceDescriptor> GetEnumerator() => _descriptors.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _descriptors.GetEnumerator();
	}

	/// <summary>A scope: services that live as long as it does (<see cref="ServiceLifetime.Scoped"/>).</summary>
	public interface IServiceScope : IDisposable
	{
		IServiceProvider ServiceProvider { get; }
	}

	public interface IServiceScopeFactory
	{
		IServiceScope CreateScope();
	}

	public interface ISupportRequiredService
	{
		object GetRequiredService(Type serviceType);
	}

	/// <summary>Tells whether a type is a service, without making it.</summary>
	public interface IServiceProviderIsService
	{
		bool IsService(Type serviceType);
	}

	/// <summary>The descriptions of the services of a provider, by type.</summary>
	internal sealed class ServiceTable
	{
		private readonly Dictionary<Type, List<ServiceDescriptor>> _services = new Dictionary<Type, List<ServiceDescriptor>>();

		internal ServiceTable(IEnumerable<ServiceDescriptor> descriptors)
		{
			foreach (ServiceDescriptor descriptor in descriptors)
			{
				if (!_services.TryGetValue(descriptor.ServiceType, out List<ServiceDescriptor>? list))
				{
					list = new List<ServiceDescriptor>();
					_services.Add(descriptor.ServiceType, list);
				}
				list.Add(descriptor);
			}
		}

		internal ServiceDescriptor? Last(Type type)
		{
			return _services.TryGetValue(type, out List<ServiceDescriptor>? list) ? list[list.Count - 1] : null;
		}

		internal List<ServiceDescriptor>? All(Type type)
		{
			return _services.TryGetValue(type, out List<ServiceDescriptor>? list) ? list : null;
		}
	}

	/// <summary>The services of a scope; the first one of a provider has the ones that live as long as the program.</summary>
	internal sealed class ServiceScope : ServiceResolver, IServiceProvider, IServiceScope, IServiceScopeFactory, IServiceProviderIsService, ISupportRequiredService, IAsyncDisposable
	{
		private readonly ServiceTable _table;
		private readonly ServiceScope _root;
		private readonly Dictionary<ServiceDescriptor, object> _instances = new Dictionary<ServiceDescriptor, object>();
		private List<object>? _disposables;
		private bool _disposed;

		internal ServiceScope(ServiceTable table, ServiceScope? root)
		{
			_table = table;
			_root = root ?? this;
		}

		public IServiceProvider ServiceProvider => this;

		public IServiceScope CreateScope()
		{
			if (_root._disposed) throw new ObjectDisposedException("IServiceProvider");
			return new ServiceScope(_table, _root);
		}

		public bool IsService(Type serviceType)
		{
			if (serviceType == null) throw new ArgumentNullException("serviceType");
			return serviceType == typeof(IServiceProvider) || serviceType == typeof(IServiceScopeFactory) || serviceType == typeof(IServiceProviderIsService)
				|| _table.Last(serviceType) != null;
		}

		public object? GetService(Type serviceType)
		{
			if (serviceType == null) throw new ArgumentNullException("serviceType");
			if (_disposed) throw new ObjectDisposedException("IServiceProvider");

			if (serviceType == typeof(IServiceProvider)) return this;
			if (serviceType == typeof(IServiceScopeFactory) || serviceType == typeof(IServiceProviderIsService)) return _root;

			ServiceDescriptor? descriptor = _table.Last(serviceType);
			return descriptor == null ? null : Get(descriptor);
		}

		public object GetRequiredService(Type serviceType)
		{
			object? service = GetService(serviceType);
			if (service == null) throw new InvalidOperationException("No service for type '" + serviceType + "' has been registered.");
			return service;
		}

		/// <summary>All services of a type, in the order they were added.</summary>
		internal object[] GetServices(Type serviceType)
		{
			List<ServiceDescriptor>? descriptors = _table.All(serviceType);
			if (descriptors == null) return new object[0];

			var services = new object[descriptors.Count];
			for (int i = 0; i != services.Length; ++i) services[i] = Get(descriptors[i]);
			return services;
		}

		// what the constructors of services are given (ServiceResolver)
		public override bool CanResolve(Type type) => IsService(type);
		public override object? Resolve(Type type) => GetService(type);

		private object Get(ServiceDescriptor descriptor)
		{
			if (descriptor.ImplementationInstance != null) return descriptor.ImplementationInstance;

			switch (descriptor.Lifetime)
			{
				case ServiceLifetime.Singleton: return _root.GetOrCreate(descriptor);
				case ServiceLifetime.Scoped: return GetOrCreate(descriptor);
			}

			object service = Create(descriptor);
			if (service is IDisposable || service is IAsyncDisposable)
			{
				lock (_instances)
				{
					Keep(service);
				}
			}
			return service;
		}

		/// <summary>The one object of a service in this scope. Making it may ask for other services of the scope: the lock is taken again then.</summary>
		private object GetOrCreate(ServiceDescriptor descriptor)
		{
			lock (_instances)
			{
				if (_instances.TryGetValue(descriptor, out object? service)) return service;

				service = Create(descriptor);
				_instances.Add(descriptor, service);
				if (service is IDisposable || service is IAsyncDisposable) Keep(service);
				return service;
			}
		}

		private void Keep(object service)
		{
			if (_disposed) throw new ObjectDisposedException("IServiceProvider");
			if (ReferenceEquals(service, this)) return;
			if (_disposables == null) _disposables = new List<object>();
			_disposables.Add(service);
		}

		private object Create(ServiceDescriptor descriptor)
		{
			object? service = descriptor.Activator != null ? descriptor.Activator(this) : descriptor.ImplementationFactory!(this);
			if (service == null) throw new InvalidOperationException("The factory of the service '" + descriptor.ServiceType + "' returned null.");
			return service;
		}

		private List<object>? BeginDispose()
		{
			lock (_instances)
			{
				if (_disposed) return null;
				_disposed = true;

				List<object>? disposables = _disposables;
				_disposables = null;
				_instances.Clear();
				return disposables;
			}
		}

		/// <summary>Disposes the services this scope made, the last one first.</summary>
		public void Dispose()
		{
			List<object>? disposables = BeginDispose();
			if (disposables == null) return;

			for (int i = disposables.Count - 1; i >= 0; --i)
			{
				if (disposables[i] is IDisposable disposable) disposable.Dispose();
				else ((IAsyncDisposable)disposables[i]).DisposeAsync().AsTask().GetAwaiter().GetResult();
			}
		}

		public async ValueTask DisposeAsync()
		{
			List<object>? disposables = BeginDispose();
			if (disposables == null) return;

			for (int i = disposables.Count - 1; i >= 0; --i)
			{
				if (disposables[i] is IAsyncDisposable asynchronous) await asynchronous.DisposeAsync().ConfigureAwait(false);
				else ((IDisposable)disposables[i]).Dispose();
			}
		}
	}

	/// <summary>The services of a program. Disposing it disposes the services it made.</summary>
	public sealed class ServiceProvider : IServiceProvider, IServiceScopeFactory, IServiceProviderIsService, ISupportRequiredService, IDisposable, IAsyncDisposable
	{
		private readonly ServiceScope _root;

		internal ServiceProvider(IEnumerable<ServiceDescriptor> descriptors)
		{
			_root = new ServiceScope(new ServiceTable(descriptors), null);
		}

		internal ServiceScope Root => _root;

		public object? GetService(Type serviceType) => _root.GetService(serviceType);
		public object GetRequiredService(Type serviceType) => _root.GetRequiredService(serviceType);
		public bool IsService(Type serviceType) => _root.IsService(serviceType);
		public IServiceScope CreateScope() => _root.CreateScope();
		public void Dispose() => _root.Dispose();
		public ValueTask DisposeAsync() => _root.DisposeAsync();
	}

	public static class ServiceCollectionContainerBuilderExtensions
	{
		public static ServiceProvider BuildServiceProvider(this IServiceCollection services)
		{
			if (services == null) throw new ArgumentNullException("services");
			return new ServiceProvider(new List<ServiceDescriptor>(services));
		}
	}

	public static class ServiceProviderServiceExtensions
	{
		public static T? GetService<T>(this IServiceProvider provider)
		{
			if (provider == null) throw new ArgumentNullException("provider");
			return (T?)provider.GetService(typeof(T));
		}

		public static object GetRequiredService(this IServiceProvider provider, Type serviceType)
		{
			if (provider == null) throw new ArgumentNullException("provider");
			if (serviceType == null) throw new ArgumentNullException("serviceType");

			object? service = provider.GetService(serviceType);
			if (service == null) throw new InvalidOperationException("No service for type '" + serviceType + "' has been registered.");
			return service;
		}

		public static T GetRequiredService<T>(this IServiceProvider provider) where T : notnull
		{
			return (T)GetRequiredService(provider, typeof(T));
		}

		/// <summary>
		/// All services of a type, in the order they were added. Deviation from .NET: a provider that is not
		/// the one of this library gives the last one only (there is no IEnumerable&lt;T&gt; to ask it for).
		/// </summary>
		public static IEnumerable<T> GetServices<T>(this IServiceProvider provider)
		{
			if (provider == null) throw new ArgumentNullException("provider");

			var services = new List<T>();
			ServiceScope? scope = provider as ServiceScope ?? (provider as ServiceProvider)?.Root;
			if (scope != null)
			{
				object[] all = scope.GetServices(typeof(T));
				for (int i = 0; i != all.Length; ++i) services.Add((T)all[i]);
			}
			else if (provider.GetService(typeof(T)) is T service)
			{
				services.Add(service);
			}
			return services;
		}

		public static IServiceScope CreateScope(this IServiceProvider provider)
		{
			return provider.GetRequiredService<IServiceScopeFactory>().CreateScope();
		}

		public static AsyncServiceScope CreateAsyncScope(this IServiceProvider provider)
		{
			return new AsyncServiceScope(provider.CreateScope());
		}
	}

	/// <summary>A scope that is disposed with 'await using'.</summary>
	public readonly struct AsyncServiceScope : IServiceScope, IAsyncDisposable
	{
		private readonly IServiceScope _scope;

		public AsyncServiceScope(IServiceScope serviceScope)
		{
			_scope = serviceScope ?? throw new ArgumentNullException("serviceScope");
		}

		public IServiceProvider ServiceProvider => _scope.ServiceProvider;

		public void Dispose() => _scope.Dispose();

		public ValueTask DisposeAsync()
		{
			if (_scope is IAsyncDisposable asynchronous) return asynchronous.DisposeAsync();
			_scope.Dispose();
			return default;
		}
	}

	/// <summary>Makes objects of types that are no services, with the services their constructors want.</summary>
	public static class ActivatorUtilities
	{
		/// <summary>
		/// A new object of a type the program names. Deviation from .NET: there are no further arguments for
		/// the constructor; all of its parameters are services.
		/// </summary>
		public static T CreateInstance<T>(IServiceProvider provider)
		{
			if (provider == null) throw new ArgumentNullException("provider");
			return (T)ServiceActivator.Create(typeof(T), ProviderResolver.Of(provider));
		}

		public static T GetServiceOrCreateInstance<T>(IServiceProvider provider)
		{
			if (provider == null) throw new ArgumentNullException("provider");
			object? service = provider.GetService(typeof(T));
			return service != null ? (T)service : CreateInstance<T>(provider);
		}
	}

	/// <summary>Any provider as what the constructors of services are given.</summary>
	internal sealed class ProviderResolver : ServiceResolver
	{
		private readonly IServiceProvider _provider;
		private readonly IServiceProviderIsService? _isService;

		private ProviderResolver(IServiceProvider provider)
		{
			_provider = provider;
			_isService = provider as IServiceProviderIsService ?? provider.GetService(typeof(IServiceProviderIsService)) as IServiceProviderIsService;
		}

		internal static ServiceResolver Of(IServiceProvider provider)
		{
			if (provider is ServiceScope scope) return scope;
			if (provider is ServiceProvider root) return root.Root;
			return new ProviderResolver(provider);
		}

		public override bool CanResolve(Type type) => _isService != null ? _isService.IsService(type) : _provider.GetService(type) != null;
		public override object? Resolve(Type type) => _provider.GetService(type);
	}

	public static class ServiceCollectionServiceExtensions
	{
		private static IServiceCollection Add(IServiceCollection services, ServiceDescriptor descriptor)
		{
			if (services == null) throw new ArgumentNullException("services");
			services.Add(descriptor);
			return services;
		}

		private static bool Has(IServiceCollection services, Type type)
		{
			if (services == null) throw new ArgumentNullException("services");
			for (int i = 0; i != services.Count; ++i)
			{
				if (services[i].ServiceType == type) return true;
			}
			return false;
		}

		// ---- singletons ----

		public static IServiceCollection AddSingleton<TService>(this IServiceCollection services) where TService : class
			=> Add(services, ServiceDescriptor.Describe<TService, TService>(ServiceLifetime.Singleton));

		public static IServiceCollection AddSingleton<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService
			=> Add(services, ServiceDescriptor.Describe<TService, TImplementation>(ServiceLifetime.Singleton));

		public static IServiceCollection AddSingleton<TService>(this IServiceCollection services, TService implementationInstance) where TService : class
			=> Add(services, new ServiceDescriptor(typeof(TService), implementationInstance));

		public static IServiceCollection AddSingleton(this IServiceCollection services, Type serviceType, object implementationInstance)
			=> Add(services, new ServiceDescriptor(serviceType, implementationInstance));

		public static IServiceCollection AddSingleton<TService>(this IServiceCollection services, Func<IServiceProvider, TService> implementationFactory) where TService : class
		{
			if (implementationFactory == null) throw new ArgumentNullException("implementationFactory");
			return Add(services, new ServiceDescriptor(typeof(TService), provider => implementationFactory(provider), ServiceLifetime.Singleton));
		}

		public static IServiceCollection AddSingleton<TService, TImplementation>(this IServiceCollection services, Func<IServiceProvider, TImplementation> implementationFactory)
			where TService : class where TImplementation : class, TService
		{
			if (implementationFactory == null) throw new ArgumentNullException("implementationFactory");
			return Add(services, new ServiceDescriptor(typeof(TService), provider => implementationFactory(provider), ServiceLifetime.Singleton));
		}

		// ---- one for every scope ----

		public static IServiceCollection AddScoped<TService>(this IServiceCollection services) where TService : class
			=> Add(services, ServiceDescriptor.Describe<TService, TService>(ServiceLifetime.Scoped));

		public static IServiceCollection AddScoped<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService
			=> Add(services, ServiceDescriptor.Describe<TService, TImplementation>(ServiceLifetime.Scoped));

		public static IServiceCollection AddScoped<TService>(this IServiceCollection services, Func<IServiceProvider, TService> implementationFactory) where TService : class
		{
			if (implementationFactory == null) throw new ArgumentNullException("implementationFactory");
			return Add(services, new ServiceDescriptor(typeof(TService), provider => implementationFactory(provider), ServiceLifetime.Scoped));
		}

		public static IServiceCollection AddScoped<TService, TImplementation>(this IServiceCollection services, Func<IServiceProvider, TImplementation> implementationFactory)
			where TService : class where TImplementation : class, TService
		{
			if (implementationFactory == null) throw new ArgumentNullException("implementationFactory");
			return Add(services, new ServiceDescriptor(typeof(TService), provider => implementationFactory(provider), ServiceLifetime.Scoped));
		}

		// ---- a new one every time ----

		public static IServiceCollection AddTransient<TService>(this IServiceCollection services) where TService : class
			=> Add(services, ServiceDescriptor.Describe<TService, TService>(ServiceLifetime.Transient));

		public static IServiceCollection AddTransient<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService
			=> Add(services, ServiceDescriptor.Describe<TService, TImplementation>(ServiceLifetime.Transient));

		public static IServiceCollection AddTransient<TService>(this IServiceCollection services, Func<IServiceProvider, TService> implementationFactory) where TService : class
		{
			if (implementationFactory == null) throw new ArgumentNullException("implementationFactory");
			return Add(services, new ServiceDescriptor(typeof(TService), provider => implementationFactory(provider), ServiceLifetime.Transient));
		}

		public static IServiceCollection AddTransient<TService, TImplementation>(this IServiceCollection services, Func<IServiceProvider, TImplementation> implementationFactory)
			where TService : class where TImplementation : class, TService
		{
			if (implementationFactory == null) throw new ArgumentNullException("implementationFactory");
			return Add(services, new ServiceDescriptor(typeof(TService), provider => implementationFactory(provider), ServiceLifetime.Transient));
		}

		// ---- only when the type is no service yet ----

		public static void TryAdd(this IServiceCollection services, ServiceDescriptor descriptor)
		{
			if (descriptor == null) throw new ArgumentNullException("descriptor");
			if (!Has(services, descriptor.ServiceType)) services.Add(descriptor);
		}

		public static void TryAddSingleton<TService>(this IServiceCollection services) where TService : class
		{
			if (!Has(services, typeof(TService))) AddSingleton<TService>(services);
		}

		public static void TryAddSingleton<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService
		{
			if (!Has(services, typeof(TService))) AddSingleton<TService, TImplementation>(services);
		}

		public static void TryAddSingleton<TService>(this IServiceCollection services, TService instance) where TService : class
		{
			if (!Has(services, typeof(TService))) AddSingleton(services, instance);
		}

		public static void TryAddScoped<TService>(this IServiceCollection services) where TService : class
		{
			if (!Has(services, typeof(TService))) AddScoped<TService>(services);
		}

		public static void TryAddScoped<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService
		{
			if (!Has(services, typeof(TService))) AddScoped<TService, TImplementation>(services);
		}

		public static void TryAddTransient<TService>(this IServiceCollection services) where TService : class
		{
			if (!Has(services, typeof(TService))) AddTransient<TService>(services);
		}

		public static void TryAddTransient<TService, TImplementation>(this IServiceCollection services) where TService : class where TImplementation : class, TService
		{
			if (!Has(services, typeof(TService))) AddTransient<TService, TImplementation>(services);
		}

		public static IServiceCollection RemoveAll<T>(this IServiceCollection services)
		{
			if (services == null) throw new ArgumentNullException("services");
			for (int i = services.Count - 1; i >= 0; --i)
			{
				if (services[i].ServiceType == typeof(T)) services.RemoveAt(i);
			}
			return services;
		}
	}

	public static class OptionsServiceCollectionExtensions
	{
		/// <summary>The options of a type in the services, added when they are not there.</summary>
		internal static ConfiguredOptions<TOptions> OptionsOf<TOptions>(IServiceCollection services) where TOptions : class
		{
			if (services == null) throw new ArgumentNullException("services");

			for (int i = services.Count - 1; i >= 0; --i)
			{
				if (services[i].ServiceType == typeof(IOptions<TOptions>) && services[i].ImplementationInstance is ConfiguredOptions<TOptions> found) return found;
			}

			var options = new ConfiguredOptions<TOptions>();
			services.Add(new ServiceDescriptor(typeof(IOptions<TOptions>), options));
			return options;
		}

		/// <summary>
		/// Makes IOptions&lt;TOptions&gt; a service and adds a function that sets the options up. The options
		/// are made with the first look at them, by their constructor without parameters; the functions
		/// are called in the order they were added.
		/// </summary>
		public static IServiceCollection Configure<TOptions>(this IServiceCollection services, Action<TOptions> configureOptions) where TOptions : class
		{
			if (configureOptions == null) throw new ArgumentNullException("configureOptions");
			OptionsOf<TOptions>(services).Add(configureOptions);
			return services;
		}

		/// <summary>Like <see cref="Configure"/>, called after all functions that set the options up.</summary>
		public static IServiceCollection PostConfigure<TOptions>(this IServiceCollection services, Action<TOptions> configureOptions) where TOptions : class
		{
			if (configureOptions == null) throw new ArgumentNullException("configureOptions");
			OptionsOf<TOptions>(services).AddLast(configureOptions);
			return services;
		}

		/// <summary>Deviation from .NET: nothing to do; options are services once they are configured (see the top of this file).</summary>
		public static IServiceCollection AddOptions(this IServiceCollection services)
		{
			if (services == null) throw new ArgumentNullException("services");
			return services;
		}
	}
}

namespace Microsoft.Extensions.Options
{
	/// <summary>The options of a part of a program, as a service.</summary>
	public interface IOptions<out TOptions> where TOptions : class
	{
		TOptions Value { get; }
	}

	public class OptionsWrapper<TOptions> : IOptions<TOptions> where TOptions : class
	{
		public OptionsWrapper(TOptions options)
		{
			Value = options;
		}

		public TOptions Value { get; }
	}

	public static class Options
	{
		public static readonly string DefaultName = string.Empty;

		public static IOptions<TOptions> Create<TOptions>(TOptions options) where TOptions : class => new OptionsWrapper<TOptions>(options);
	}

	/// <summary>Options that functions of the program set up when they are first looked at.</summary>
	internal sealed class ConfiguredOptions<TOptions> : IOptions<TOptions> where TOptions : class
	{
		private readonly List<Action<TOptions>> _configure = new List<Action<TOptions>>();
		private readonly List<Action<TOptions>> _postConfigure = new List<Action<TOptions>>();
		private TOptions? _value;

		internal void Add(Action<TOptions> configure)
		{
			lock (_configure)
			{
				_configure.Add(configure);
			}
		}

		internal void AddLast(Action<TOptions> configure)
		{
			lock (_configure)
			{
				_postConfigure.Add(configure);
			}
		}

		public TOptions Value
		{
			get
			{
				lock (_configure)
				{
					if (_value != null) return _value;

					var value = (TOptions)IL2X.Runtime.ServiceActivator.Create(typeof(TOptions), NoServices.Instance);
					for (int i = 0; i != _configure.Count; ++i) _configure[i](value);
					for (int i = 0; i != _postConfigure.Count; ++i) _postConfigure[i](value);
					_value = value;
					return value;
				}
			}
		}
	}

	/// <summary>Nothing is a service: for options, which have a constructor without parameters.</summary>
	internal sealed class NoServices : IL2X.Runtime.ServiceResolver
	{
		internal static readonly NoServices Instance = new NoServices();

		public override bool CanResolve(Type type) => false;
		public override object? Resolve(Type type) => null;
	}
}
