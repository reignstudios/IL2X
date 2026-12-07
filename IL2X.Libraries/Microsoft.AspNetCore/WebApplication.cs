using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

// The web application: ASP.NET Core's "Minimal API" (WebApplication.CreateBuilder, app.MapGet, app.Run) on the
// HTTP server of the runtime (System.Net.HttpListener).
//
// This library has the name of the shared framework of ASP.NET Core and the namespaces of its assemblies, so a
// program that is written against it reads like one for ASP.NET Core. It is a subset, made for IL2X: programs
// are compiled against this library, not against the assemblies of ASP.NET Core.
//
// Deviations from ASP.NET Core:
// - The server is HTTP/1.1 without TLS: addresses are "http://host:port". There is no Kestrel and none of its
//   options; UseHttpsRedirection does nothing.
// - The routes are matched before the first middleware of the application runs, wherever UseRouting is called;
//   UseAuthentication and UseAuthorization are added in front of the other middleware when the application has
//   their services and does not call them (like WebApplication does).
// - Middleware is functions (app.Use, app.Run, UseWhen, MapWhen); there are no middleware classes
//   (UseMiddleware<T>), no exception handler pages, no static files, no CORS, no rate limiting, no OpenAPI.
// - The application does not stop on Ctrl+C (the runtime has no signal for it): Run returns when the program
//   calls StopAsync or IHostApplicationLifetime.StopApplication.
// - An exception of the application answers the request with status 500 and nothing else, in every environment.

namespace Microsoft.AspNetCore.Builder
{
	/// <summary>The middleware of an application: functions that every request passes, in the order they were added.</summary>
	public interface IApplicationBuilder
	{
		IServiceProvider ApplicationServices { get; set; }

		/// <summary>Whatever the parts of the application want to tell each other while it is set up.</summary>
		IDictionary<string, object?> Properties { get; }

		/// <summary>Adds a function that is given the rest of the middleware and returns what handles a request.</summary>
		IApplicationBuilder Use(Func<RequestDelegate, RequestDelegate> middleware);

		/// <summary>A builder for middleware of some of the requests: with the same services, and nothing added yet.</summary>
		IApplicationBuilder New();

		/// <summary>The middleware as one function; a request that passes all of it is answered with status 404.</summary>
		RequestDelegate Build();
	}

	internal sealed class ApplicationBuilder : IApplicationBuilder
	{
		private readonly List<Func<RequestDelegate, RequestDelegate>> _middleware = new List<Func<RequestDelegate, RequestDelegate>>();

		internal ApplicationBuilder(IServiceProvider services, IDictionary<string, object?> properties)
		{
			ApplicationServices = services;
			Properties = properties;
		}

		public IServiceProvider ApplicationServices { get; set; }
		public IDictionary<string, object?> Properties { get; }

		public IApplicationBuilder Use(Func<RequestDelegate, RequestDelegate> middleware)
		{
			if (middleware == null) throw new ArgumentNullException("middleware");
			_middleware.Add(middleware);
			return this;
		}

		public IApplicationBuilder New() => new ApplicationBuilder(ApplicationServices, new Dictionary<string, object?>(Properties, StringComparer.Ordinal));

		public RequestDelegate Build() => Build(NotFound);

		private static Task NotFound(HttpContext context)
		{
			context.Response.StatusCode = 404;
			return Task.CompletedTask;
		}

		/// <summary>The middleware in front of what handles the requests that pass all of it.</summary>
		internal RequestDelegate Build(RequestDelegate last)
		{
			RequestDelegate next = last;
			for (int i = _middleware.Count - 1; i >= 0; --i) next = _middleware[i](next);
			return next;
		}
	}

	public static class UseExtensions
	{
		/// <summary>Adds a function that is given the request and the rest of the middleware: it calls 'next(context)' to pass the request on.</summary>
		public static IApplicationBuilder Use(this IApplicationBuilder app, Func<HttpContext, RequestDelegate, Task> middleware)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (middleware == null) throw new ArgumentNullException("middleware");
			return app.Use(next => context => middleware(context, next));
		}

		/// <summary>Adds a function that is given the request and the rest of the middleware: it calls 'next()' to pass the request on.</summary>
		public static IApplicationBuilder Use(this IApplicationBuilder app, Func<HttpContext, Func<Task>, Task> middleware)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (middleware == null) throw new ArgumentNullException("middleware");
			return app.Use(next => context => middleware(context, () => next(context)));
		}

		/// <summary>Adds a function that answers every request that gets to it.</summary>
		public static void Run(this IApplicationBuilder app, RequestDelegate handler)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (handler == null) throw new ArgumentNullException("handler");
			app.Use(next => handler);
		}

		/// <summary>Middleware for some of the requests; they pass the rest of the middleware of the application after it.</summary>
		public static IApplicationBuilder UseWhen(this IApplicationBuilder app, Func<HttpContext, bool> predicate, Action<IApplicationBuilder> configuration)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (predicate == null) throw new ArgumentNullException("predicate");
			if (configuration == null) throw new ArgumentNullException("configuration");

			IApplicationBuilder branch = app.New();
			configuration(branch);
			return app.Use(main =>
			{
				branch.Run(main);
				RequestDelegate some = branch.Build();
				return context => predicate(context) ? some(context) : main(context);
			});
		}

		/// <summary>Middleware for some of the requests, which do not pass the rest of the middleware of the application.</summary>
		public static IApplicationBuilder MapWhen(this IApplicationBuilder app, Func<HttpContext, bool> predicate, Action<IApplicationBuilder> configuration)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (predicate == null) throw new ArgumentNullException("predicate");
			if (configuration == null) throw new ArgumentNullException("configuration");

			IApplicationBuilder branch = app.New();
			configuration(branch);
			RequestDelegate some = branch.Build();
			return app.Use(next => context => predicate(context) ? some(context) : next(context));
		}
	}

	public static class AuthAppBuilderExtensions
	{
		internal const string AuthenticationSet = "__AuthenticationMiddlewareSet";
		internal const string AuthorizationSet = "__AuthorizationMiddlewareSet";

		internal static RequestDelegate Authentication(RequestDelegate next)
		{
			return async context =>
			{
				SchemeHandler? handler = AuthenticationSchemes.Of(context).DefaultAuthenticate();
				if (handler != null)
				{
					AuthenticateResult result = await handler.AuthenticateOnceAsync(context).ConfigureAwait(false);
					if (result.Principal != null) context.User = result.Principal;
					if (context is DefaultHttpContext known) known.Authentication = result;
				}
				await next(context).ConfigureAwait(false);
			};
		}

		internal static RequestDelegate Authorization(RequestDelegate next)
		{
			return context => Authorizer.InvokeAsync(context, next);
		}

		/// <summary>From here on the application knows who sends a request (HttpContext.User): the default scheme of AddAuthentication looks at it.</summary>
		public static IApplicationBuilder UseAuthentication(this IApplicationBuilder app)
		{
			if (app == null) throw new ArgumentNullException("app");
			app.Properties[AuthenticationSet] = true;
			return app.Use(Authentication);
		}

		/// <summary>
		/// From here on requests only pass when their sender may do what they are for: what the endpoint asks
		/// for (RequireAuthorization, [Authorize]). Others are answered with status 401 or 403.
		/// </summary>
		public static IApplicationBuilder UseAuthorization(this IApplicationBuilder app)
		{
			if (app == null) throw new ArgumentNullException("app");
			app.Properties[AuthorizationSet] = true;
			return app.Use(Authorization);
		}

		/// <summary>Deviation from ASP.NET Core: nothing to do; the routes are matched before the first middleware.</summary>
		public static IApplicationBuilder UseRouting(this IApplicationBuilder app)
		{
			if (app == null) throw new ArgumentNullException("app");
			return app;
		}

		/// <summary>Maps endpoints; the same as mapping them with the application.</summary>
		public static IApplicationBuilder UseEndpoints(this IApplicationBuilder app, Action<IEndpointRouteBuilder> configure)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (configure == null) throw new ArgumentNullException("configure");

			var endpoints = app as IEndpointRouteBuilder;
			if (endpoints == null) throw new NotSupportedException("Endpoints are mapped with a WebApplication.");
			configure(endpoints);
			return app;
		}

		/// <summary>Deviation from ASP.NET Core: does nothing; the server has no HTTPS to send requests to.</summary>
		public static IApplicationBuilder UseHttpsRedirection(this IApplicationBuilder app)
		{
			if (app == null) throw new ArgumentNullException("app");
			return app;
		}
	}

	/// <summary>What <see cref="WebApplication.CreateBuilder(WebApplicationOptions)"/> starts with.</summary>
	public class WebApplicationOptions
	{
		public string[]? Args { get; init; }
		public string? EnvironmentName { get; init; }
		public string? ApplicationName { get; init; }
		public string? ContentRootPath { get; init; }
		public string? WebRootPath { get; init; }
	}

	/// <summary>The settings of the server of an application.</summary>
	public sealed class ConfigureWebHostBuilder
	{
		private readonly ConfigurationManager _configuration;

		internal ConfigureWebHostBuilder(ConfigurationManager configuration)
		{
			_configuration = configuration;
		}

		/// <summary>The addresses the server listens on: "http://host:port".</summary>
		public ConfigureWebHostBuilder UseUrls(params string[] urls)
		{
			if (urls == null) throw new ArgumentNullException("urls");
			_configuration["urls"] = string.Join(";", urls);
			return this;
		}

		public ConfigureWebHostBuilder UseSetting(string key, string? value)
		{
			_configuration[key] = value;
			return this;
		}
	}

	/// <summary>Sets a web application up: its services, its settings, its logging.</summary>
	public sealed class WebApplicationBuilder
	{
		private readonly ServiceCollection _services = new ServiceCollection();
		private readonly LoggingBuilder _logging;
		private readonly WebHostEnvironment _environment = new WebHostEnvironment();
		private bool _built;

		internal WebApplicationBuilder(WebApplicationOptions options)
		{
			string[]? args = options.Args;
			Configuration = new ConfigurationManager();

			// the environment decides which settings file is read, so the arguments are looked at first
			var early = new ConfigurationManager().AddCommandLine(args);
			_environment.EnvironmentName = options.EnvironmentName ?? early["environment"] ?? Environments.Production;
			_environment.ApplicationName = options.ApplicationName ?? early["applicationName"] ?? string.Empty;

			string root = options.ContentRootPath ?? early["contentRoot"] ?? string.Empty;
			if (root.Length == 0)
			{
				try
				{
					root = Directory.GetCurrentDirectory();
				}
				catch (Exception)
				{
					// a platform without directories
					root = string.Empty;
				}
			}
			_environment.ContentRootPath = root;
			_environment.WebRootPath = options.WebRootPath ?? (root.Length == 0 ? "wwwroot" : Path.Combine(root, "wwwroot"));

			try
			{
				Configuration.AddJsonFile(root.Length == 0 ? "appsettings.json" : Path.Combine(root, "appsettings.json"), true);
				string specific = "appsettings." + _environment.EnvironmentName + ".json";
				Configuration.AddJsonFile(root.Length == 0 ? specific : Path.Combine(root, specific), true);
			}
			catch (IOException)
			{
				// settings files that cannot be read are like none
			}
			Configuration.AddCommandLine(args);

			_logging = new LoggingBuilder(_services);
			_logging.AddConsole();
			if (Enum.TryParse(typeof(LogLevel), Configuration["Logging:LogLevel:Default"], true, out object? level) && level != null) _logging.Settings.MinimumLevel = (LogLevel)level;

			WebHost = new ConfigureWebHostBuilder(Configuration);
		}

		/// <summary>The services of the application: what handlers and other services are given.</summary>
		public IServiceCollection Services => _services;

		/// <summary>The settings of the application (see Microsoft.Extensions.Configuration for where they come from).</summary>
		public ConfigurationManager Configuration { get; }

		public IWebHostEnvironment Environment => _environment;

		/// <summary>Where the messages of the application go: to the console, unless the program says otherwise.</summary>
		public ILoggingBuilder Logging => _logging;

		public ConfigureWebHostBuilder WebHost { get; }

		public WebApplication Build()
		{
			if (_built) throw new InvalidOperationException("Build can only be called once.");
			_built = true;

			var lifetime = new ApplicationLifetime();
			var loggerFactory = new LoggerFactory(_logging.Settings);

			// what the host adds; services of the program for the same types come later and win
			_services.Insert(0, new ServiceDescriptor(typeof(IConfiguration), Configuration));
			_services.Insert(1, new ServiceDescriptor(typeof(IWebHostEnvironment), _environment));
			_services.Insert(2, new ServiceDescriptor(typeof(IHostEnvironment), _environment));
			_services.Insert(3, new ServiceDescriptor(typeof(IHostApplicationLifetime), lifetime));
			_services.Insert(4, new ServiceDescriptor(typeof(ILoggerFactory), loggerFactory));
			_services.MakeReadOnly();

			return new WebApplication(_services.BuildServiceProvider(), _services, Configuration, _environment, lifetime, loggerFactory);
		}
	}

	/// <summary>A web application: its middleware, its endpoints and the server that passes requests to them.</summary>
	public sealed class WebApplication : IApplicationBuilder, IEndpointRouteBuilder, IEndpointRegistrar, IHost, IAsyncDisposable
	{
		private readonly ServiceProvider _services;
		private readonly IServiceCollection _descriptors;
		private readonly ApplicationLifetime _lifetime;
		private readonly LoggerFactory _loggerFactory;
		private readonly ApplicationBuilder _middleware;
		private readonly EndpointRegistry _endpoints = new EndpointRegistry();
		private readonly List<string> _urls = new List<string>();
		private readonly object _lock = new object();
		private CancellationTokenSource? _requests;
		private HttpListener? _listener;
		private Task? _accepting;
		private ILogger? _logger;
		private int _active;
		private bool _disposed;

		internal WebApplication(ServiceProvider services, IServiceCollection descriptors, ConfigurationManager configuration, IWebHostEnvironment environment, ApplicationLifetime lifetime, LoggerFactory loggerFactory)
		{
			_services = services;
			_descriptors = descriptors;
			_lifetime = lifetime;
			_loggerFactory = loggerFactory;
			_middleware = new ApplicationBuilder(services, new Dictionary<string, object?>(StringComparer.Ordinal));
			Configuration = configuration;
			Environment = environment;

			string? urls = configuration["urls"];
			if (!string.IsNullOrEmpty(urls))
			{
				string[] all = urls.Split(';');
				for (int i = 0; i != all.Length; ++i)
				{
					string url = all[i].Trim();
					if (url.Length != 0) _urls.Add(url);
				}
			}
		}

		// ---- making one ----

		public static WebApplicationBuilder CreateBuilder() => new WebApplicationBuilder(new WebApplicationOptions());
		public static WebApplicationBuilder CreateBuilder(string[] args) => new WebApplicationBuilder(new WebApplicationOptions { Args = args });
		public static WebApplicationBuilder CreateBuilder(WebApplicationOptions options) => new WebApplicationBuilder(options ?? throw new ArgumentNullException("options"));

		/// <summary>Like <see cref="CreateBuilder()"/>: this library has nothing to leave out.</summary>
		public static WebApplicationBuilder CreateSlimBuilder() => CreateBuilder();
		public static WebApplicationBuilder CreateSlimBuilder(string[] args) => CreateBuilder(args);
		public static WebApplicationBuilder CreateSlimBuilder(WebApplicationOptions options) => CreateBuilder(options);

		/// <summary>Like <see cref="CreateBuilder()"/>: this library has nothing to leave out.</summary>
		public static WebApplicationBuilder CreateEmptyBuilder(WebApplicationOptions options) => CreateBuilder(options);

		public static WebApplication Create(string[]? args = null) => new WebApplicationBuilder(new WebApplicationOptions { Args = args }).Build();

		// ---- what it is made of ----

		public IServiceProvider Services => _services;
		public IConfiguration Configuration { get; }
		public IWebHostEnvironment Environment { get; }
		public IHostApplicationLifetime Lifetime => _lifetime;

		/// <summary>The addresses the server listens on ("http://host:port"); "http://localhost:5000" when there is none.</summary>
		public ICollection<string> Urls => _urls;

		public ILogger Logger
		{
			get
			{
				if (_logger == null) _logger = _loggerFactory.CreateLogger(Environment.ApplicationName.Length != 0 ? Environment.ApplicationName : "WebApplication");
				return _logger;
			}
		}

		IServiceProvider IApplicationBuilder.ApplicationServices
		{
			get => _middleware.ApplicationServices;
			set => _middleware.ApplicationServices = value;
		}

		IDictionary<string, object?> IApplicationBuilder.Properties => _middleware.Properties;
		IServiceProvider IEndpointRouteBuilder.ServiceProvider => _services;
		EndpointRegistry IEndpointRegistrar.Registry => _endpoints;
		RouteGroupBuilder? IEndpointRegistrar.Group => null;

		public IApplicationBuilder Use(Func<RequestDelegate, RequestDelegate> middleware)
		{
			_middleware.Use(middleware);
			return this;
		}

		IApplicationBuilder IApplicationBuilder.New() => _middleware.New();
		RequestDelegate IApplicationBuilder.Build() => BuildPipeline();

		private bool HasService(Type type)
		{
			for (int i = 0; i != _descriptors.Count; ++i)
			{
				if (_descriptors[i].ServiceType == type) return true;
			}
			return false;
		}

		/// <summary>Everything a request passes: the routes, then the middleware, then the endpoint.</summary>
		private bool PropertiesHasWebSockets()
		{
			return _middleware.Properties.ContainsKey("__WebSocketsEnabled");
		}

		private RequestDelegate BuildPipeline()
		{
			RequestDelegate middleware = _middleware.Build(Endpoint);

			// like ASP.NET Core: an application that has the services but does not say where they are used gets them first
			if (HasService(typeof(Microsoft.Extensions.Options.IOptions<AuthorizationOptions>)) && !_middleware.Properties.ContainsKey(AuthAppBuilderExtensions.AuthorizationSet))
			{
				middleware = AuthAppBuilderExtensions.Authorization(middleware);
			}
			if (HasService(typeof(AuthenticationSchemes)) && !_middleware.Properties.ContainsKey(AuthAppBuilderExtensions.AuthenticationSet))
			{
				middleware = AuthAppBuilderExtensions.Authentication(middleware);
			}

			// the endpoints are made now: a handler that cannot be one is told when the application starts
			_endpoints.Endpoints(_services);

			return context =>
			{
				if (context is DefaultHttpContext known && known.Endpoint == null) _endpoints.Match(known, _services);
				return middleware(context);
			};
		}

		private static Task Endpoint(HttpContext context)
		{
			Endpoint? endpoint = context.GetEndpoint();
			if (endpoint == null || endpoint.RequestDelegate == null)
			{
				context.Response.StatusCode = 404;
				return Task.CompletedTask;
			}
			return endpoint.RequestDelegate(context);
		}

		// ---- running ----

		/// <summary>An address of the application as the server wants it.</summary>
		private static string Prefix(string url)
		{
			if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			{
				throw new NotSupportedException("The address '" + url + "' is HTTPS: the web server of IL2X has no TLS. Use an 'http://' address (behind a proxy that does HTTPS).");
			}
			if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) throw new FormatException("The address '" + url + "' is not 'http://host:port'.");

			string prefix = url.EndsWith("/") ? url : url + "/";
			prefix = prefix.Replace("://0.0.0.0", "://+").Replace("://[::]", "://+");
			return prefix;
		}

		/// <summary>Starts the server: requests are answered from now on.</summary>
		public Task StartAsync(CancellationToken cancellationToken = default)
		{
			lock (_lock)
			{
				if (_disposed) throw new ObjectDisposedException("WebApplication");
				if (_listener != null) throw new InvalidOperationException("The application is running already.");

				RequestDelegate pipeline = BuildPipeline();
				if (_urls.Count == 0) _urls.Add("http://localhost:5000");

				var listener = new HttpListener();
				for (int i = 0; i != _urls.Count; ++i) listener.Prefixes.Add(Prefix(_urls[i]));
				listener.Start();

				_listener = listener;
				_requests = new CancellationTokenSource();
				_accepting = AcceptAsync(listener, pipeline, _requests.Token);
			}

			ILogger logger = _loggerFactory.CreateLogger("Microsoft.Hosting.Lifetime");
			for (int i = 0; i != _urls.Count; ++i) logger.LogInformation(14, "Now listening on: {address}", _urls[i]);
			_lifetime.NotifyStarted();
			logger.LogInformation("Application started.");
			logger.LogInformation("Hosting environment: {EnvName}", Environment.EnvironmentName);
			logger.LogInformation("Content root path: {ContentRoot}", Environment.ContentRootPath);
			return Task.CompletedTask;
		}

		private async Task AcceptAsync(HttpListener listener, RequestDelegate pipeline, CancellationToken stopping)
		{
			for (;;)
			{
				HttpListenerContext request;
				try
				{
					request = await listener.GetContextAsync().ConfigureAwait(false);
				}
				catch (Exception)
				{
					if (!listener.IsListening) return;
					continue;
				}

				Interlocked.Increment(ref _active);
				_ = ProcessAsync(request, pipeline, stopping);
			}
		}

		private static void Fill(DefaultHttpContext context, HttpListenerRequest source)
		{
			DefaultHttpRequest request = context.DefaultRequest;
			request.Method = source.HttpMethod;
			request.Protocol = "HTTP/" + source.ProtocolVersion.Major + "." + source.ProtocolVersion.Minor;
			request.Host = new HostString(source.UserHostName);

			string raw = source.RawUrl ?? "/";
			int query = raw.IndexOf('?');
			string path = query < 0 ? raw : raw.Substring(0, query);
			if (path.Length == 0 || path[0] != '/')
			{
				// the whole address in the first line of the request: its path is what counts
				int host = path.IndexOf("://", StringComparison.Ordinal);
				int start = host < 0 ? -1 : path.IndexOf('/', host + 3);
				path = start < 0 ? "/" : path.Substring(start);
			}
			request.Path = new PathString(UrlText.DecodePath(path));
			request.QueryString = query < 0 ? QueryString.Empty : new QueryString(raw.Substring(query));

			System.Collections.Specialized.NameValueCollection headers = source.Headers;
			for (int i = 0; i != headers.Count; ++i)
			{
				string? name = headers.GetKey(i);
				string[]? values = headers.GetValues(i);
				if (name == null || values == null) continue;
				request.Headers[name] = values.Length == 1 ? new StringValues(values[0]) : new StringValues(values);
			}

			request.Body = source.InputStream;
			request.CanHaveBody = source.HasEntityBody;

			ConnectionInfo connection = context.Connection;
			connection.RemoteIpAddress = source.RemoteEndPoint.Address;
			connection.RemotePort = source.RemoteEndPoint.Port;
			connection.LocalIpAddress = source.LocalEndPoint.Address;
			connection.LocalPort = source.LocalEndPoint.Port;
		}

		/// <summary>Sends what the application made of a request: the status, the headers and the body, with its length.</summary>
		private static async Task SendAsync(DefaultHttpContext context, HttpListenerResponse target)
		{
			DefaultHttpResponse response = context.DefaultResponse;
			await response.StartAsync().ConfigureAwait(false);

			int status = response.StatusCode;
			target.StatusCode = status;
			foreach (KeyValuePair<string, StringValues> header in response.Headers)
			{
				if (string.Equals(header.Key, "Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
				StringValues values = header.Value;
				for (int i = 0; i != values.Count; ++i)
				{
					if (values[i] != null) target.AppendHeader(header.Key, values[i]!);
				}
			}

			byte[] body = response.Buffer.ToArray();
			if (status == 204 || status == 304 || status < 200)
			{
				target.Close();
			}
			else
			{
				target.ContentLength64 = body.Length;
				if (body.Length != 0) await target.OutputStream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
				target.Close();
			}
			await response.CompletedAsync().ConfigureAwait(false);
		}

		private async Task ProcessAsync(HttpListenerContext request, RequestDelegate pipeline, CancellationToken stopping)
		{
			IServiceScope? scope = null;
			try
			{
				var context = new DefaultHttpContext();
				Fill(context, request.Request);
				context.ListenerContext = request;
				context.RequestAborted = stopping;
				if (PropertiesHasWebSockets()) context.WebSocketsEnabled = true;

				scope = _services.CreateScope();
				context.RequestServices = scope.ServiceProvider;

				try
				{
					await pipeline(context).ConfigureAwait(false);
				}
				catch (Exception error)
				{
					_loggerFactory.CreateLogger("Microsoft.AspNetCore.Server").LogError(13, error, "An unhandled exception was thrown by the application.");

					// like ASP.NET Core: what the application did to the response before it failed is not sent
					if (!context.WebSocketAccepted)
					{
						context.DefaultResponse.Reset();
						context.Response.StatusCode = 500;
					}
				}

				if (context.WebSocketAccepted)
				{
					// the connection belongs to the WebSocket now
				}
				else if (context.Aborted) request.Response.Abort();
				else await SendAsync(context, request.Response).ConfigureAwait(false);
			}
			catch (Exception)
			{
				// the client is gone, or the response cannot be sent as it is: the connection ends
				try
				{
					request.Response.Abort();
				}
				catch (Exception)
				{
				}
			}
			finally
			{
				if (scope != null)
				{
					try
					{
						if (scope is IAsyncDisposable asynchronous) await asynchronous.DisposeAsync().ConfigureAwait(false);
						else scope.Dispose();
					}
					catch (Exception)
					{
					}
				}
				Interlocked.Decrement(ref _active);
			}
		}

		/// <summary>Stops the server: no more requests are taken; the ones that are being answered get some time to finish.</summary>
		public async Task StopAsync(CancellationToken cancellationToken = default)
		{
			HttpListener? listener;
			Task? accepting;
			CancellationTokenSource? requests;
			lock (_lock)
			{
				listener = _listener;
				accepting = _accepting;
				requests = _requests;
				_listener = null;
				_accepting = null;
				_requests = null;
			}
			if (listener == null) return;

			_lifetime.StopApplication();
			_loggerFactory.CreateLogger("Microsoft.Hosting.Lifetime").LogInformation("Application is shutting down...");

			listener.Stop();
			if (accepting != null) await accepting.ConfigureAwait(false);

			for (int waited = 0; Volatile.Read(ref _active) != 0 && waited < 5000 && !cancellationToken.IsCancellationRequested; waited += 10)
			{
				await Task.Delay(10).ConfigureAwait(false);
			}
			if (requests != null) requests.Cancel();
			listener.Close();
			_lifetime.NotifyStopped();
		}

		/// <summary>Runs the application until it is stopped (see the top of this file).</summary>
		public async Task RunAsync(string? url = null)
		{
			if (url != null)
			{
				_urls.Clear();
				_urls.Add(url);
			}

			await StartAsync().ConfigureAwait(false);

			var stopping = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			using (_lifetime.ApplicationStopping.Register(() => stopping.TrySetResult(true)))
			{
				await stopping.Task.ConfigureAwait(false);
			}

			await StopAsync().ConfigureAwait(false);
			await DisposeAsync().ConfigureAwait(false);
		}

		public void Run(string? url = null) => RunAsync(url).GetAwaiter().GetResult();

		public async ValueTask DisposeAsync()
		{
			lock (_lock)
			{
				if (_disposed) return;
				_disposed = true;
			}

			await StopAsync().ConfigureAwait(false);
			await _services.DisposeAsync().ConfigureAwait(false);
			_loggerFactory.Dispose();
		}

		void IDisposable.Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();
	}
}

namespace Microsoft.Extensions.DependencyInjection
{
	public static class HttpJsonServiceExtensions
	{
		/// <summary>Sets up how the application reads and writes JSON: the bodies of requests, and what handlers return.</summary>
		public static IServiceCollection ConfigureHttpJsonOptions(this IServiceCollection services, Action<JsonOptions> configureOptions)
		{
			return services.Configure(configureOptions);
		}
	}
}
