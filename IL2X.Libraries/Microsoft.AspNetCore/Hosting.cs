using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

// What a host gives the program around its services: logging, configuration, the environment and the
// lifetime of the application.
//
// Deviations from .NET:
// - Logging: ILogger<T> is no service by itself (types of generic definitions are not made when the program
//   runs): register it with services.AddSingleton<ILogger<MyType>, Logger<MyType>>(), or ask for ILoggerFactory.
//   Messages are formatted by position ("{Name}" is the next argument); there are no filters by category
//   and no scopes. The console logger writes the plain text of .NET's simple console format.
// - Configuration: the values come from appsettings.json and appsettings.{Environment}.json next to the
//   program, from the arguments of the program ("--key=value", "--key value") and from what the program
//   adds; environment variables are not read (the runtime has no access to them yet). Values are texts and
//   the simple types made of them (GetValue<T>); objects are not bound to sections (no reflection).

namespace Microsoft.Extensions.Logging
{
	public enum LogLevel
	{
		Trace = 0,
		Debug = 1,
		Information = 2,
		Warning = 3,
		Error = 4,
		Critical = 5,
		None = 6
	}

	public readonly struct EventId : IEquatable<EventId>
	{
		public EventId(int id, string? name = null)
		{
			Id = id;
			Name = name;
		}

		public int Id { get; }
		public string? Name { get; }

		public static implicit operator EventId(int i) => new EventId(i);

		public bool Equals(EventId other) => Id == other.Id;
		public override bool Equals(object? obj) => obj is EventId other && Equals(other);
		public override int GetHashCode() => Id;
		public override string ToString() => Name ?? Id.ToString();

		public static bool operator ==(EventId left, EventId right) => left.Equals(right);
		public static bool operator !=(EventId left, EventId right) => !left.Equals(right);
	}

	public interface ILogger
	{
		void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter);
		bool IsEnabled(LogLevel logLevel);
		IDisposable? BeginScope<TState>(TState state) where TState : notnull;
	}

	/// <summary>A logger whose category is the name of a type.</summary>
	public interface ILogger<out TCategoryName> : ILogger
	{
	}

	public interface ILoggerProvider : IDisposable
	{
		ILogger CreateLogger(string categoryName);
	}

	public interface ILoggerFactory : IDisposable
	{
		ILogger CreateLogger(string categoryName);
		void AddProvider(ILoggerProvider provider);
	}

	/// <summary>The logger of a type: its category is the full name of the type.</summary>
	public class Logger<T> : ILogger<T>
	{
		private readonly ILogger _logger;

		public Logger(ILoggerFactory factory)
		{
			if (factory == null) throw new ArgumentNullException("factory");
			_logger = factory.CreateLogger(typeof(T).FullName ?? typeof(T).Name);
		}

		void ILogger.Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			_logger.Log(logLevel, eventId, state, exception, formatter);
		}

		bool ILogger.IsEnabled(LogLevel logLevel) => _logger.IsEnabled(logLevel);
		IDisposable? ILogger.BeginScope<TState>(TState state) => _logger.BeginScope(state);
	}

	public interface ILoggingBuilder
	{
		IServiceCollection Services { get; }
	}

	/// <summary>Where the messages of a program go and which ones are written.</summary>
	internal sealed class LoggingSettings
	{
		internal readonly List<ILoggerProvider> Providers = new List<ILoggerProvider>();
		internal LogLevel MinimumLevel = LogLevel.Information;
	}

	internal sealed class LoggingBuilder : ILoggingBuilder
	{
		internal readonly LoggingSettings Settings = new LoggingSettings();

		internal LoggingBuilder(IServiceCollection services)
		{
			Services = services;
		}

		public IServiceCollection Services { get; }
	}

	public static class LoggingBuilderExtensions
	{
		private static LoggingSettings Settings(ILoggingBuilder builder)
		{
			if (builder == null) throw new ArgumentNullException("builder");
			var known = builder as LoggingBuilder;
			if (known == null) throw new NotSupportedException("This logging builder is not the one of a WebApplicationBuilder.");
			return known.Settings;
		}

		/// <summary>No messages are written any more, until a provider is added.</summary>
		public static ILoggingBuilder ClearProviders(this ILoggingBuilder builder)
		{
			Settings(builder).Providers.Clear();
			return builder;
		}

		public static ILoggingBuilder AddProvider(this ILoggingBuilder builder, ILoggerProvider provider)
		{
			if (provider == null) throw new ArgumentNullException("provider");
			Settings(builder).Providers.Add(provider);
			return builder;
		}

		/// <summary>Messages are written to the console.</summary>
		public static ILoggingBuilder AddConsole(this ILoggingBuilder builder)
		{
			List<ILoggerProvider> providers = Settings(builder).Providers;
			for (int i = 0; i != providers.Count; ++i)
			{
				if (providers[i] is ConsoleLoggerProvider) return builder;
			}
			providers.Add(new ConsoleLoggerProvider());
			return builder;
		}

		public static ILoggingBuilder SetMinimumLevel(this ILoggingBuilder builder, LogLevel level)
		{
			Settings(builder).MinimumLevel = level;
			return builder;
		}
	}

	internal sealed class LoggerFactory : ILoggerFactory
	{
		private readonly LoggingSettings _settings;
		private readonly Dictionary<string, ILogger> _loggers = new Dictionary<string, ILogger>();

		internal LoggerFactory(LoggingSettings settings)
		{
			_settings = settings;
		}

		internal LoggingSettings Settings => _settings;

		public ILogger CreateLogger(string categoryName)
		{
			if (categoryName == null) throw new ArgumentNullException("categoryName");
			lock (_loggers)
			{
				if (!_loggers.TryGetValue(categoryName, out ILogger? logger))
				{
					logger = new CategoryLogger(this, categoryName);
					_loggers.Add(categoryName, logger);
				}
				return logger;
			}
		}

		public void AddProvider(ILoggerProvider provider)
		{
			if (provider == null) throw new ArgumentNullException("provider");
			lock (_loggers)
			{
				_settings.Providers.Add(provider);
				foreach (KeyValuePair<string, ILogger> pair in _loggers) ((CategoryLogger)pair.Value).Reset();
			}
		}

		public void Dispose()
		{
			for (int i = 0; i != _settings.Providers.Count; ++i) _settings.Providers[i].Dispose();
		}
	}

	/// <summary>The logger of a category: passes the messages on to the logger of every provider.</summary>
	internal sealed class CategoryLogger : ILogger
	{
		private readonly LoggerFactory _factory;
		private readonly string _category;
		private ILogger[]? _loggers;

		internal CategoryLogger(LoggerFactory factory, string category)
		{
			_factory = factory;
			_category = category;
		}

		internal void Reset() => _loggers = null;

		private ILogger[] Loggers()
		{
			ILogger[]? loggers = _loggers;
			if (loggers == null)
			{
				List<ILoggerProvider> providers = _factory.Settings.Providers;
				loggers = new ILogger[providers.Count];
				for (int i = 0; i != loggers.Length; ++i) loggers[i] = providers[i].CreateLogger(_category);
				_loggers = loggers;
			}
			return loggers;
		}

		public bool IsEnabled(LogLevel logLevel)
		{
			if (logLevel == LogLevel.None || logLevel < _factory.Settings.MinimumLevel) return false;

			ILogger[] loggers = Loggers();
			for (int i = 0; i != loggers.Length; ++i)
			{
				if (loggers[i].IsEnabled(logLevel)) return true;
			}
			return false;
		}

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			if (logLevel == LogLevel.None || logLevel < _factory.Settings.MinimumLevel) return;

			ILogger[] loggers = Loggers();
			for (int i = 0; i != loggers.Length; ++i)
			{
				if (loggers[i].IsEnabled(logLevel)) loggers[i].Log(logLevel, eventId, state, exception, formatter);
			}
		}

		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
	}

	internal sealed class ConsoleLoggerProvider : ILoggerProvider
	{
		public ILogger CreateLogger(string categoryName) => new ConsoleLogger(categoryName);

		public void Dispose()
		{
		}
	}

	/// <summary>Writes messages the way .NET's console logger does: "info: Category[0]" and the message on the next line.</summary>
	internal sealed class ConsoleLogger : ILogger
	{
		private static readonly object s_lock = new object();
		private readonly string _category;

		internal ConsoleLogger(string category)
		{
			_category = category;
		}

		public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

		public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

		private static string Name(LogLevel level)
		{
			switch (level)
			{
				case LogLevel.Trace: return "trce";
				case LogLevel.Debug: return "dbug";
				case LogLevel.Information: return "info";
				case LogLevel.Warning: return "warn";
				case LogLevel.Error: return "fail";
				default: return "crit";
			}
		}

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
		{
			if (logLevel == LogLevel.None) return;
			if (formatter == null) throw new ArgumentNullException("formatter");

			string message = formatter(state, exception);
			if (string.IsNullOrEmpty(message) && exception == null) return;

			var text = new StringBuilder();
			text.Append(Name(logLevel)).Append(": ").Append(_category).Append('[').Append(eventId.Id).Append(']').Append(Environment.NewLine);
			if (!string.IsNullOrEmpty(message)) text.Append("      ").Append(message.Replace(Environment.NewLine, Environment.NewLine + "      ")).Append(Environment.NewLine);
			if (exception != null) text.Append("      ").Append(exception.ToString().Replace(Environment.NewLine, Environment.NewLine + "      ")).Append(Environment.NewLine);

			lock (s_lock)
			{
				Console.Write(text.ToString());
			}
		}
	}

	public static class LoggerExtensions
	{
		/// <summary>The message with its "{Name}" parts replaced by the arguments, in their order.</summary>
		internal static string Format(string? message, object?[]? args)
		{
			if (message == null) return "[null]";
			if (args == null || args.Length == 0 || message.IndexOf('{') < 0) return message;

			var text = new StringBuilder(message.Length + 16);
			int next = 0;
			int i = 0;
			while (i < message.Length)
			{
				char c = message[i];
				if (c == '{' && i + 1 < message.Length && message[i + 1] == '{')
				{
					text.Append('{');
					i += 2;
				}
				else if (c == '}' && i + 1 < message.Length && message[i + 1] == '}')
				{
					text.Append('}');
					i += 2;
				}
				else if (c == '{')
				{
					int end = message.IndexOf('}', i);
					if (end < 0 || next >= args.Length)
					{
						text.Append(message, i, message.Length - i);
						break;
					}

					string name = message.Substring(i + 1, end - i - 1);
					int colon = name.IndexOf(':');
					object? value = args[next++];
					if (value == null) text.Append("(null)");
					else if (colon >= 0 && value is IFormattable formattable) text.Append(formattable.ToString(name.Substring(colon + 1), null));
					else text.Append(value.ToString());
					i = end + 1;
				}
				else
				{
					text.Append(c);
					++i;
				}
			}
			return text.ToString();
		}

		private static readonly Func<string, Exception?, string> s_formatter = (state, exception) => state;

		public static void Log(this ILogger logger, LogLevel logLevel, EventId eventId, Exception? exception, string? message, params object?[] args)
		{
			if (logger == null) throw new ArgumentNullException("logger");
			if (!logger.IsEnabled(logLevel)) return;
			logger.Log(logLevel, eventId, Format(message, args), exception, s_formatter);
		}

		public static void Log(this ILogger logger, LogLevel logLevel, string? message, params object?[] args) => Log(logger, logLevel, 0, null, message, args);
		public static void Log(this ILogger logger, LogLevel logLevel, Exception? exception, string? message, params object?[] args) => Log(logger, logLevel, 0, exception, message, args);
		public static void Log(this ILogger logger, LogLevel logLevel, EventId eventId, string? message, params object?[] args) => Log(logger, logLevel, eventId, null, message, args);

		public static void LogTrace(this ILogger logger, string? message, params object?[] args) => Log(logger, LogLevel.Trace, 0, null, message, args);
		public static void LogTrace(this ILogger logger, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Trace, 0, exception, message, args);
		public static void LogTrace(this ILogger logger, EventId eventId, string? message, params object?[] args) => Log(logger, LogLevel.Trace, eventId, null, message, args);

		public static void LogDebug(this ILogger logger, string? message, params object?[] args) => Log(logger, LogLevel.Debug, 0, null, message, args);
		public static void LogDebug(this ILogger logger, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Debug, 0, exception, message, args);
		public static void LogDebug(this ILogger logger, EventId eventId, string? message, params object?[] args) => Log(logger, LogLevel.Debug, eventId, null, message, args);

		public static void LogInformation(this ILogger logger, string? message, params object?[] args) => Log(logger, LogLevel.Information, 0, null, message, args);
		public static void LogInformation(this ILogger logger, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Information, 0, exception, message, args);
		public static void LogInformation(this ILogger logger, EventId eventId, string? message, params object?[] args) => Log(logger, LogLevel.Information, eventId, null, message, args);

		public static void LogWarning(this ILogger logger, string? message, params object?[] args) => Log(logger, LogLevel.Warning, 0, null, message, args);
		public static void LogWarning(this ILogger logger, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Warning, 0, exception, message, args);
		public static void LogWarning(this ILogger logger, EventId eventId, string? message, params object?[] args) => Log(logger, LogLevel.Warning, eventId, null, message, args);

		public static void LogError(this ILogger logger, string? message, params object?[] args) => Log(logger, LogLevel.Error, 0, null, message, args);
		public static void LogError(this ILogger logger, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Error, 0, exception, message, args);
		public static void LogError(this ILogger logger, EventId eventId, string? message, params object?[] args) => Log(logger, LogLevel.Error, eventId, null, message, args);
		public static void LogError(this ILogger logger, EventId eventId, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Error, eventId, exception, message, args);

		public static void LogCritical(this ILogger logger, string? message, params object?[] args) => Log(logger, LogLevel.Critical, 0, null, message, args);
		public static void LogCritical(this ILogger logger, Exception? exception, string? message, params object?[] args) => Log(logger, LogLevel.Critical, 0, exception, message, args);
		public static void LogCritical(this ILogger logger, EventId eventId, string? message, params object?[] args) => Log(logger, LogLevel.Critical, eventId, null, message, args);
	}

	public static class LoggerFactoryExtensions
	{
		public static ILogger<T> CreateLogger<T>(this ILoggerFactory factory) => new Logger<T>(factory);
	}
}

namespace Microsoft.Extensions.Configuration
{
	/// <summary>The settings of a program: texts by key. The parts of a key are separated by ':'; upper and lower case are the same.</summary>
	public interface IConfiguration
	{
		string? this[string key] { get; set; }
		IConfigurationSection GetSection(string key);
		IEnumerable<IConfigurationSection> GetChildren();
	}

	/// <summary>The settings below a key.</summary>
	public interface IConfigurationSection : IConfiguration
	{
		string Key { get; }
		string Path { get; }
		string? Value { get; set; }
	}

	public interface IConfigurationRoot : IConfiguration
	{
	}

	/// <summary>The settings of an application. What is added later replaces what was there for the same key.</summary>
	public sealed class ConfigurationManager : IConfigurationRoot
	{
		private readonly Dictionary<string, string?> _values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

		public string? this[string key]
		{
			get
			{
				if (key == null) throw new ArgumentNullException("key");
				lock (_values)
				{
					return _values.TryGetValue(key, out string? value) ? value : null;
				}
			}
			set
			{
				if (key == null) throw new ArgumentNullException("key");
				lock (_values)
				{
					_values[key] = value;
				}
			}
		}

		public IConfigurationSection GetSection(string key) => new ConfigurationSection(this, key);

		public IEnumerable<IConfigurationSection> GetChildren() => Children(string.Empty);

		internal IEnumerable<IConfigurationSection> Children(string path)
		{
			string prefix = path.Length == 0 ? string.Empty : path + ":";
			var names = new List<string>();
			lock (_values)
			{
				foreach (KeyValuePair<string, string?> pair in _values)
				{
					if (pair.Key.Length <= prefix.Length || !pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;

					int end = pair.Key.IndexOf(':', prefix.Length);
					string name = end < 0 ? pair.Key.Substring(prefix.Length) : pair.Key.Substring(prefix.Length, end - prefix.Length);

					bool known = false;
					for (int i = 0; i != names.Count && !known; ++i) known = string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase);
					if (!known) names.Add(name);
				}
			}

			// like .NET: numbers (the places of a list) by their value, before names
			names.Sort(CompareKeys);

			var children = new List<IConfigurationSection>();
			for (int i = 0; i != names.Count; ++i) children.Add(new ConfigurationSection(this, prefix + names[i]));
			return children;
		}

		private static int CompareKeys(string x, string y)
		{
			bool xNumber = int.TryParse(x, out int xValue);
			bool yNumber = int.TryParse(y, out int yValue);
			if (xNumber && yNumber) return xValue.CompareTo(yValue);
			if (xNumber) return -1;
			if (yNumber) return 1;
			return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
		}

		// ---- where settings come from ----

		public ConfigurationManager AddInMemoryCollection(IEnumerable<KeyValuePair<string, string?>>? initialData)
		{
			if (initialData == null) return this;
			foreach (KeyValuePair<string, string?> pair in initialData) this[pair.Key] = pair.Value;
			return this;
		}

		/// <summary>The arguments of a program: "--key=value", "/key=value", "key=value", "--key value".</summary>
		public ConfigurationManager AddCommandLine(string[]? args)
		{
			if (args == null) return this;

			for (int i = 0; i != args.Length; ++i)
			{
				string arg = args[i];
				if (string.IsNullOrEmpty(arg)) continue;

				int start = 0;
				if (arg.StartsWith("--")) start = 2;
				else if (arg[0] == '-' || arg[0] == '/') start = 1;

				int equals = arg.IndexOf('=');
				if (equals >= 0)
				{
					if (equals > start) this[arg.Substring(start, equals - start)] = arg.Substring(equals + 1);
				}
				else if (start != 0 && i + 1 != args.Length)
				{
					this[arg.Substring(start)] = args[++i];
				}
			}
			return this;
		}

		/// <summary>The values of a JSON file: the names of nested objects and the places of lists become the parts of the keys.</summary>
		public ConfigurationManager AddJsonFile(string path, bool optional = false)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (!File.Exists(path))
			{
				if (optional) return this;
				throw new FileNotFoundException("The configuration file '" + path + "' was not found and is not optional.", path);
			}

			byte[] bytes = File.ReadAllBytes(path);
			int start = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
			var options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
			using (JsonDocument document = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, start, bytes.Length - start), options))
			{
				if (document.RootElement.ValueKind != JsonValueKind.Object) throw new FormatException("The top of the configuration file '" + path + "' is not a JSON object.");
				AddJson(string.Empty, document.RootElement);
			}
			return this;
		}

		private void AddJson(string path, JsonElement element)
		{
			switch (element.ValueKind)
			{
				case JsonValueKind.Object:
					foreach (JsonProperty property in element.EnumerateObject()) AddJson(path.Length == 0 ? property.Name : path + ":" + property.Name, property.Value);
					break;

				case JsonValueKind.Array:
					int index = 0;
					foreach (JsonElement item in element.EnumerateArray()) AddJson(path + ":" + index++, item);
					break;

				case JsonValueKind.Null:
					this[path] = null;
					break;

				case JsonValueKind.String:
					this[path] = element.GetString();
					break;

				case JsonValueKind.True:
					this[path] = "True";
					break;

				case JsonValueKind.False:
					this[path] = "False";
					break;

				default:
					this[path] = element.GetRawText();
					break;
			}
		}
	}

	internal sealed class ConfigurationSection : IConfigurationSection
	{
		private readonly ConfigurationManager _root;

		internal ConfigurationSection(ConfigurationManager root, string path)
		{
			_root = root;
			Path = path ?? throw new ArgumentNullException("path");
		}

		public string Path { get; }

		public string Key
		{
			get
			{
				int last = Path.LastIndexOf(':');
				return last < 0 ? Path : Path.Substring(last + 1);
			}
		}

		public string? Value
		{
			get => _root[Path];
			set => _root[Path] = value;
		}

		public string? this[string key]
		{
			get => _root[Path + ":" + key];
			set => _root[Path + ":" + key] = value;
		}

		public IConfigurationSection GetSection(string key) => new ConfigurationSection(_root, Path + ":" + key);
		public IEnumerable<IConfigurationSection> GetChildren() => _root.Children(Path);
	}

	public static class ConfigurationExtensions
	{
		public static string? GetConnectionString(this IConfiguration configuration, string name)
		{
			if (configuration == null) throw new ArgumentNullException("configuration");
			return configuration["ConnectionStrings:" + name];
		}

		/// <summary>Whether a section has a value or anything below it.</summary>
		public static bool Exists(this IConfigurationSection? section)
		{
			if (section == null) return false;
			if (section.Value != null) return true;
			foreach (IConfigurationSection child in section.GetChildren()) return true;
			return false;
		}

		public static IConfigurationSection GetRequiredSection(this IConfiguration configuration, string key)
		{
			if (configuration == null) throw new ArgumentNullException("configuration");
			IConfigurationSection section = configuration.GetSection(key);
			if (!section.Exists()) throw new InvalidOperationException("Section '" + key + "' not found in configuration.");
			return section;
		}

		/// <summary>
		/// The value of a key as a simple type (a text, a number, a bool, an enum, a Guid, a time); the
		/// default when there is none. InvalidOperationException for a text that is no value of the type.
		/// </summary>
		public static T? GetValue<T>(this IConfiguration configuration, string key) => GetValue(configuration, key, default(T));

		public static T? GetValue<T>(this IConfiguration configuration, string key, T? defaultValue)
		{
			if (configuration == null) throw new ArgumentNullException("configuration");

			string? text = configuration[key];
			if (text == null) return defaultValue;

			Type type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
			if (text.Length == 0 && type != typeof(string)) return defaultValue;
			if (!Microsoft.AspNetCore.Http.SimpleValues.TryParse(type, text, out object? value))
			{
				throw new InvalidOperationException("Failed to convert configuration value at '" + key + "' to type '" + typeof(T) + "'.");
			}
			return (T?)value;
		}
	}
}

namespace Microsoft.Extensions.Hosting
{
	/// <summary>The names of the usual environments.</summary>
	public static class Environments
	{
		public static readonly string Development = "Development";
		public static readonly string Staging = "Staging";
		public static readonly string Production = "Production";
	}

	/// <summary>Where and as what an application runs.</summary>
	public interface IHostEnvironment
	{
		string EnvironmentName { get; set; }
		string ApplicationName { get; set; }
		string ContentRootPath { get; set; }
	}

	public static class HostEnvironmentEnvExtensions
	{
		public static bool IsEnvironment(this IHostEnvironment hostEnvironment, string environmentName)
		{
			if (hostEnvironment == null) throw new ArgumentNullException("hostEnvironment");
			return string.Equals(hostEnvironment.EnvironmentName, environmentName, StringComparison.OrdinalIgnoreCase);
		}

		public static bool IsDevelopment(this IHostEnvironment hostEnvironment) => IsEnvironment(hostEnvironment, Environments.Development);
		public static bool IsStaging(this IHostEnvironment hostEnvironment) => IsEnvironment(hostEnvironment, Environments.Staging);
		public static bool IsProduction(this IHostEnvironment hostEnvironment) => IsEnvironment(hostEnvironment, Environments.Production);
	}

	/// <summary>Tells when an application has started and when it stops, and stops it.</summary>
	public interface IHostApplicationLifetime
	{
		CancellationToken ApplicationStarted { get; }
		CancellationToken ApplicationStopping { get; }
		CancellationToken ApplicationStopped { get; }
		void StopApplication();
	}

	public interface IHost : IDisposable
	{
		IServiceProvider Services { get; }
		Task StartAsync(CancellationToken cancellationToken = default);
		Task StopAsync(CancellationToken cancellationToken = default);
	}

	internal sealed class ApplicationLifetime : IHostApplicationLifetime
	{
		private readonly CancellationTokenSource _started = new CancellationTokenSource();
		private readonly CancellationTokenSource _stopping = new CancellationTokenSource();
		private readonly CancellationTokenSource _stopped = new CancellationTokenSource();

		public CancellationToken ApplicationStarted => _started.Token;
		public CancellationToken ApplicationStopping => _stopping.Token;
		public CancellationToken ApplicationStopped => _stopped.Token;

		public void StopApplication()
		{
			lock (_stopping)
			{
				if (!_stopping.IsCancellationRequested) _stopping.Cancel();
			}
		}

		internal void NotifyStarted()
		{
			if (!_started.IsCancellationRequested) _started.Cancel();
		}

		internal void NotifyStopped()
		{
			lock (_stopping)
			{
				if (!_stopped.IsCancellationRequested) _stopped.Cancel();
			}
		}
	}
}

namespace Microsoft.AspNetCore.Hosting
{
	/// <summary>Where and as what a web application runs.</summary>
	public interface IWebHostEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
	{
		string WebRootPath { get; set; }
	}

	internal sealed class WebHostEnvironment : IWebHostEnvironment
	{
		public string EnvironmentName { get; set; } = Microsoft.Extensions.Hosting.Environments.Production;
		public string ApplicationName { get; set; } = string.Empty;
		public string ContentRootPath { get; set; } = string.Empty;
		public string WebRootPath { get; set; } = string.Empty;
	}
}
