using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using IL2X.Runtime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

// Routes: which handler answers which address.
//
// Deviations from ASP.NET Core:
// - A part of a route between two '/' is a text or one parameter ("{id}", "{id:int}", "{name?}", "{*rest}",
//   "{page=1}"): parts that mix both ("{name}.{ext}") are refused when the route is mapped.
// - The constraints are int, long, bool, guid, double, float, decimal, datetime, alpha, required, min(n),
//   max(n), range(a,b), minlength(n), maxlength(n) and length(n) or length(a,b). There is no regex
//   constraint (it would put the regular expressions into every web application) and there are no
//   constraints of the program.
// - No addresses are made of routes (LinkGenerator, names of endpoints are kept as metadata only), and there
//   is no matching by host.
// - The routes are compared one after the other for every request, the more specific ones first.

namespace Microsoft.AspNetCore.Http
{
	/// <summary>What a request can be for: a handler and what is known about it.</summary>
	public class Endpoint
	{
		public Endpoint(RequestDelegate? requestDelegate, EndpointMetadataCollection? metadata, string? displayName)
		{
			RequestDelegate = requestDelegate;
			Metadata = metadata ?? EndpointMetadataCollection.Empty;
			DisplayName = displayName;
		}

		public RequestDelegate? RequestDelegate { get; }
		public EndpointMetadataCollection Metadata { get; }
		public string? DisplayName { get; }

		public override string? ToString() => DisplayName ?? base.ToString();
	}

	/// <summary>What is known about an endpoint: the attributes of its handler and what was added when it was mapped, the most general first.</summary>
	public sealed class EndpointMetadataCollection : IReadOnlyList<object>
	{
		public static readonly EndpointMetadataCollection Empty = new EndpointMetadataCollection(new object[0]);

		private readonly object[] _items;

		public EndpointMetadataCollection(IEnumerable<object> items)
		{
			if (items == null) throw new ArgumentNullException("items");
			_items = new List<object>(items).ToArray();
		}

		public EndpointMetadataCollection(params object[] items)
		{
			if (items == null) throw new ArgumentNullException("items");
			_items = items;
		}

		public int Count => _items.Length;
		public object this[int index] => _items[index];

		/// <summary>The most specific metadata of a type: the last one.</summary>
		public T? GetMetadata<T>() where T : class
		{
			for (int i = _items.Length - 1; i >= 0; --i)
			{
				if (_items[i] is T found) return found;
			}
			return null;
		}

		/// <summary>All metadata of a type, the most general first.</summary>
		public IReadOnlyList<T> GetOrderedMetadata<T>() where T : class
		{
			var found = new List<T>();
			for (int i = 0; i != _items.Length; ++i)
			{
				if (_items[i] is T item) found.Add(item);
			}
			return found;
		}

		public IEnumerator<object> GetEnumerator() => ((IEnumerable<object>)_items).GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
	}

	/// <summary>What a filter of an endpoint is given: the request and the arguments the handler is about to be called with.</summary>
	public abstract class EndpointFilterInvocationContext
	{
		public abstract HttpContext HttpContext { get; }
		public abstract IList<object?> Arguments { get; }

		/// <summary>An argument of the handler, by its place.</summary>
		public T GetArgument<T>(int index) => (T)Arguments[index]!;
	}

	internal sealed class DefaultEndpointFilterInvocationContext : EndpointFilterInvocationContext
	{
		private readonly HttpContext _context;
		private readonly object?[] _arguments;

		internal DefaultEndpointFilterInvocationContext(HttpContext context, object?[] arguments)
		{
			_context = context;
			_arguments = arguments;
		}

		public override HttpContext HttpContext => _context;
		public override IList<object?> Arguments => _arguments;
		internal object?[] ArgumentArray => _arguments;
	}

	/// <summary>Calls the next filter of an endpoint, or its handler; the value is what the handler returned.</summary>
	public delegate ValueTask<object?> EndpointFilterDelegate(EndpointFilterInvocationContext context);

	/// <summary>Code around the handler of an endpoint: it sees the arguments and the result, and can answer in place of the handler.</summary>
	public interface IEndpointFilter
	{
		ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next);
	}

	/// <summary>Names an endpoint belongs under in a description of the application.</summary>
	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class | AttributeTargets.Delegate, AllowMultiple = false)]
	public sealed class TagsAttribute : Attribute
	{
		public TagsAttribute(params string[] tags)
		{
			Tags = new List<string>(tags);
		}

		public IReadOnlyList<string> Tags { get; }
	}
}

namespace Microsoft.AspNetCore.Routing.Patterns
{
	/// <summary>A value of a part of a route has to be of a kind.</summary>
	internal sealed class RouteConstraint
	{
		private readonly string _name;
		private readonly long _first;
		private readonly long _second;

		private RouteConstraint(string name, long first, long second)
		{
			_name = name;
			_first = first;
			_second = second;
		}

		private static long Number(string constraint, string text)
		{
			if (!long.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long value))
			{
				throw new InvalidOperationException("The argument of the route constraint '" + constraint + "' is not a number.");
			}
			return value;
		}

		/// <summary>The constraint a route names: "int", "min(1)", "range(1,5)".</summary>
		internal static RouteConstraint Parse(string text)
		{
			string name = text;
			string? arguments = null;
			int open = text.IndexOf('(');
			if (open >= 0 && text[text.Length - 1] == ')')
			{
				name = text.Substring(0, open);
				arguments = text.Substring(open + 1, text.Length - open - 2);
			}

			switch (name)
			{
				case "int":
				case "long":
				case "bool":
				case "guid":
				case "double":
				case "float":
				case "decimal":
				case "datetime":
				case "alpha":
				case "required":
					if (arguments != null) break;
					return new RouteConstraint(name, 0, 0);

				case "min":
				case "max":
				case "minlength":
				case "maxlength":
					if (arguments == null) break;
					return new RouteConstraint(name, Number(text, arguments), 0);

				case "range":
				case "length":
					if (arguments == null) break;
					int comma = arguments.IndexOf(',');
					if (comma < 0)
					{
						if (name == "range") break;
						long length = Number(text, arguments);
						return new RouteConstraint(name, length, length);
					}
					return new RouteConstraint(name, Number(text, arguments.Substring(0, comma)), Number(text, arguments.Substring(comma + 1)));
			}

			throw new InvalidOperationException("The constraint reference '" + text + "' could not be resolved to a type. The route constraints of IL2X are: int, long, bool, guid, double, float, "
				+ "decimal, datetime, alpha, required, min(n), max(n), range(a,b), minlength(n), maxlength(n), length(n), length(a,b).");
		}

		internal bool Match(string value)
		{
			CultureInfo culture = CultureInfo.InvariantCulture;
			long number;
			switch (_name)
			{
				case "int": return int.TryParse(value, NumberStyles.Integer, culture, out _);
				case "long": return long.TryParse(value, NumberStyles.Integer, culture, out _);
				case "bool": return bool.TryParse(value, out _);
				case "guid": return Guid.TryParse(value, out _);
				case "double":
				case "decimal": return double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, culture, out _);
				case "float": return float.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, culture, out _);
				case "datetime": return DateTimeOffset.TryParse(value, out _);
				case "required": return value.Length != 0;

				case "alpha":
					for (int i = 0; i != value.Length; ++i)
					{
						char c = value[i];
						if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))) return false;
					}
					return true;

				case "min": return long.TryParse(value, NumberStyles.Integer, culture, out number) && number >= _first;
				case "max": return long.TryParse(value, NumberStyles.Integer, culture, out number) && number <= _first;
				case "range": return long.TryParse(value, NumberStyles.Integer, culture, out number) && number >= _first && number <= _second;
				case "minlength": return value.Length >= _first;
				case "maxlength": return value.Length <= _first;
				case "length": return value.Length >= _first && value.Length <= _second;
			}
			return false;
		}
	}

	/// <summary>A part of a route between two '/': a text, or a parameter.</summary>
	internal sealed class RoutePatternPart
	{
		internal string? Literal;
		internal string? Parameter;
		internal bool Optional;
		internal bool CatchAll;
		internal string? Default;
		internal RouteConstraint[] Constraints = new RouteConstraint[0];

		/// <summary>How specific the part is, like ASP.NET Core counts: the lower the number, the earlier the route is tried.</summary>
		internal int Rank
		{
			get
			{
				if (Literal != null) return 1;
				if (CatchAll) return Constraints.Length != 0 ? 4 : 5;
				return Constraints.Length != 0 ? 2 : 3;
			}
		}
	}

	/// <summary>A route: "/todos/{id:int}".</summary>
	public sealed class RoutePattern
	{
		private readonly RoutePatternPart[] _parts;

		private RoutePattern(string rawText, RoutePatternPart[] parts)
		{
			RawText = rawText;
			_parts = parts;
		}

		/// <summary>The route as it was written, with the prefixes of its groups.</summary>
		public string RawText { get; }

		internal RoutePatternPart[] Parts => _parts;

		public override string ToString() => RawText;

		/// <summary>Whether the route has a parameter of a name.</summary>
		internal bool HasParameter(string name)
		{
			for (int i = 0; i != _parts.Length; ++i)
			{
				if (_parts[i].Parameter != null && string.Equals(_parts[i].Parameter, name, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}

		/// <summary>The names and constraints of a parameter: at the ':' that are not inside brackets.</summary>
		private static List<string> SplitConstraints(string text)
		{
			var pieces = new List<string>();
			int depth = 0;
			int start = 0;
			for (int i = 0; i != text.Length; ++i)
			{
				char c = text[i];
				if (c == '(') ++depth;
				else if (c == ')') --depth;
				else if (c == ':' && depth == 0)
				{
					pieces.Add(text.Substring(start, i - start));
					start = i + 1;
				}
			}
			pieces.Add(text.Substring(start));
			return pieces;
		}

		private static RoutePatternPart ParseParameter(string pattern, string text)
		{
			var part = new RoutePatternPart();

			if (text.StartsWith("**"))
			{
				part.CatchAll = true;
				text = text.Substring(2);
			}
			else if (text.StartsWith("*"))
			{
				part.CatchAll = true;
				text = text.Substring(1);
			}

			if (text.EndsWith("?"))
			{
				part.Optional = true;
				text = text.Substring(0, text.Length - 1);
			}

			int equals = text.IndexOf('=');
			if (equals >= 0)
			{
				part.Default = text.Substring(equals + 1);
				text = text.Substring(0, equals);
			}

			List<string> pieces = SplitConstraints(text);
			string name = pieces[0].Trim();
			if (name.Length == 0 || name.IndexOf('{') >= 0 || name.IndexOf('}') >= 0 || name.IndexOf('/') >= 0)
			{
				throw new ArgumentException("The route parameter name '" + name + "' in the route '" + pattern + "' is invalid.");
			}
			if (part.Optional && part.Default != null) throw new ArgumentException("An optional parameter cannot have default value, in the route '" + pattern + "'.");
			if (part.Optional && part.CatchAll) throw new ArgumentException("A catch-all parameter cannot be marked optional, in the route '" + pattern + "'.");

			part.Parameter = name;
			part.Constraints = new RouteConstraint[pieces.Count - 1];
			for (int i = 1; i != pieces.Count; ++i) part.Constraints[i - 1] = RouteConstraint.Parse(pieces[i]);
			return part;
		}

		public static RoutePattern Parse(string pattern)
		{
			if (pattern == null) throw new ArgumentNullException("pattern");

			string text = pattern;
			if (text.StartsWith("~/")) text = text.Substring(2);
			else if (text.StartsWith("/")) text = text.Substring(1);
			if (text.EndsWith("/")) text = text.Substring(0, text.Length - 1);

			var parts = new List<RoutePatternPart>();
			if (text.Length != 0)
			{
				string[] segments = text.Split('/');
				for (int i = 0; i != segments.Length; ++i)
				{
					string segment = segments[i];
					if (segment.Length == 0) throw new ArgumentException("The route '" + pattern + "' has an empty part: the separator '/' cannot appear twice in a row.");

					bool parameter = segment[0] == '{' && !segment.StartsWith("{{") && segment[segment.Length - 1] == '}' && segment.IndexOf('{', 1) < 0 && segment.IndexOf('}') == segment.Length - 1;
					if (parameter)
					{
						RoutePatternPart part = ParseParameter(pattern, segment.Substring(1, segment.Length - 2));
						if (part.CatchAll && i != segments.Length - 1) throw new ArgumentException("A catch-all parameter can only appear as the last part of the route '" + pattern + "'.");
						for (int n = 0; n != parts.Count; ++n)
						{
							if (parts[n].Parameter != null && string.Equals(parts[n].Parameter, part.Parameter, StringComparison.OrdinalIgnoreCase))
							{
								throw new ArgumentException("The route parameter name '" + part.Parameter + "' appears more than one time in the route '" + pattern + "'.");
							}
						}
						parts.Add(part);
						continue;
					}

					string literal = segment.Replace("{{", "\u0001").Replace("}}", "\u0002");
					if (literal.IndexOf('{') >= 0 || literal.IndexOf('}') >= 0)
					{
						throw new NotSupportedException("The part '" + segment + "' of the route '" + pattern + "' mixes text and parameters. IL2X supports parts that are a text or one parameter.");
					}
					parts.Add(new RoutePatternPart { Literal = literal.Replace('\u0001', '{').Replace('\u0002', '}') });
				}
			}

			for (int i = 0; i != parts.Count; ++i)
			{
				if (!parts[i].Optional) continue;
				for (int n = i + 1; n != parts.Count; ++n)
				{
					if (!parts[n].Optional && !parts[n].CatchAll && parts[n].Default == null)
					{
						throw new ArgumentException("An optional parameter must be at the end of the route '" + pattern + "'.");
					}
				}
			}
			return new RoutePattern(pattern, parts.ToArray());
		}

		/// <summary>A route below another one: of an endpoint in a group.</summary>
		internal static string Combine(string prefix, string pattern)
		{
			if (string.IsNullOrEmpty(prefix)) return pattern;
			if (string.IsNullOrEmpty(pattern) || pattern == "/") return prefix.EndsWith("/") ? prefix : prefix + "/";
			if (prefix.EndsWith("/")) return prefix + (pattern[0] == '/' ? pattern.Substring(1) : pattern);
			return pattern[0] == '/' ? prefix + pattern : prefix + "/" + pattern;
		}

		/// <summary>The parts of the path of a request, without the '/' at its start and one at its end. Two '/' that follow each other give an empty part, which only the rest of a route ("{*rest}") takes.</summary>
		internal static string[] Split(string path)
		{
			int start = path.Length != 0 && path[0] == '/' ? 1 : 0;
			int end = path.Length;
			if (end > start && path[end - 1] == '/') --end;
			if (end <= start) return new string[0];
			return path.Substring(start, end - start).Split('/');
		}

		/// <summary>Whether the parts of a path are this route; the values of the parameters are put into <paramref name="values"/> then.</summary>
		internal bool Match(string[] segments, RouteValueDictionary values)
		{
			int i = 0;
			for (; i != _parts.Length; ++i)
			{
				RoutePatternPart part = _parts[i];
				if (part.Literal != null)
				{
					if (i >= segments.Length || !string.Equals(segments[i], part.Literal, StringComparison.OrdinalIgnoreCase)) return false;
					continue;
				}

				string? value;
				if (part.CatchAll)
				{
					value = i < segments.Length ? string.Join("/", segments, i, segments.Length - i) : null;
					if (string.IsNullOrEmpty(value)) value = part.Default;
					if (!Check(part, value, values)) return false;
					return true;
				}

				if (i < segments.Length)
				{
					value = segments[i];
					if (value.Length == 0) return false;
				}
				else
				{
					if (!part.Optional && part.Default == null) return false;
					value = part.Default;
				}
				if (!Check(part, value, values)) return false;
			}
			return i >= segments.Length;
		}

		private static bool Check(RoutePatternPart part, string? value, RouteValueDictionary values)
		{
			if (value == null) return true;

			// an escaped '/' was left as it is, to keep the parts of the path apart: it is one now
			if (value.IndexOf('%') >= 0) value = value.Replace("%2F", "/").Replace("%2f", "/");

			for (int i = 0; i != part.Constraints.Length; ++i)
			{
				if (!part.Constraints[i].Match(value)) return false;
			}
			values[part.Parameter!] = value;
			return true;
		}

		/// <summary>Which of two routes is tried first: the one whose parts are more specific, from the left.</summary>
		internal static int Compare(RoutePattern x, RoutePattern y)
		{
			int count = Math.Min(x._parts.Length, y._parts.Length);
			for (int i = 0; i != count; ++i)
			{
				int difference = x._parts[i].Rank - y._parts[i].Rank;
				if (difference != 0) return difference;
			}
			return x._parts.Length - y._parts.Length;
		}
	}
}

namespace Microsoft.AspNetCore.Routing
{
	/// <summary>The values of the parameters of a route, by name; upper and lower case are the same.</summary>
	public class RouteValueDictionary : Dictionary<string, object?>
	{
		public RouteValueDictionary() : base(StringComparer.OrdinalIgnoreCase)
		{
		}
	}

	/// <summary>An endpoint with a route.</summary>
	public sealed class RouteEndpoint : Endpoint
	{
		public RouteEndpoint(RequestDelegate requestDelegate, RoutePattern routePattern, int order, EndpointMetadataCollection? metadata, string? displayName)
			: base(requestDelegate, metadata, displayName)
		{
			RoutePattern = routePattern ?? throw new ArgumentNullException("routePattern");
			Order = order;
		}

		public RoutePattern RoutePattern { get; }
		public int Order { get; }

		/// <summary>The methods the endpoint answers; null for all.</summary>
		internal string[]? Methods;
	}

	/// <summary>The methods of HTTP an endpoint answers.</summary>
	public sealed class HttpMethodMetadata
	{
		public HttpMethodMetadata(IEnumerable<string> httpMethods)
		{
			if (httpMethods == null) throw new ArgumentNullException("httpMethods");
			HttpMethods = new List<string>(httpMethods);
		}

		public IReadOnlyList<string> HttpMethods { get; }
	}

	/// <summary>The name of an endpoint.</summary>
	public class EndpointNameMetadata
	{
		public EndpointNameMetadata(string endpointName)
		{
			EndpointName = endpointName ?? throw new ArgumentNullException("endpointName");
		}

		public string EndpointName { get; }
	}

	/// <summary>Where endpoints are added: an application, or a group of routes.</summary>
	public interface IEndpointRouteBuilder
	{
		IServiceProvider ServiceProvider { get; }
	}

	public static class RoutingHttpContextExtensions
	{
		/// <summary>The value of a parameter of the route of a request; null when the route has none of the name.</summary>
		public static object? GetRouteValue(this HttpContext httpContext, string key)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (key == null) throw new ArgumentNullException("key");
			return httpContext.Request.RouteValues.TryGetValue(key, out object? value) ? value : null;
		}
	}

	/// <summary>An endpoint as it was mapped: made into an <see cref="Endpoint"/> when the application starts.</summary>
	internal sealed class EndpointEntry
	{
		internal string Pattern = string.Empty;
		internal string[]? Methods;
		internal Delegate? Handler;
		internal RequestDelegate? RequestDelegate;
		internal RouteGroupBuilder? Group;
		internal readonly List<Action<EndpointBuilder>> Conventions = new List<Action<EndpointBuilder>>();
		internal readonly List<Action<EndpointBuilder>> FinallyConventions = new List<Action<EndpointBuilder>>();
	}

	/// <summary>The endpoints of an application.</summary>
	internal sealed class EndpointRegistry
	{
		private readonly List<EndpointEntry> _entries = new List<EndpointEntry>();
		private RouteEndpoint[]? _endpoints;

		internal EndpointEntry Add(RouteGroupBuilder? group, string pattern, string[]? methods, Delegate? handler, RequestDelegate? requestDelegate)
		{
			if (pattern == null) throw new ArgumentNullException("pattern");
			if (handler == null && requestDelegate == null) throw new ArgumentNullException("handler");

			var entry = new EndpointEntry
			{
				Pattern = group == null ? pattern : RoutePattern.Combine(group.Prefix, pattern),
				Methods = methods,
				Handler = handler,
				RequestDelegate = requestDelegate,
				Group = group
			};

			// a route that cannot be read is told where it is mapped
			RoutePattern.Parse(entry.Pattern);

			lock (_entries)
			{
				_entries.Add(entry);
				_endpoints = null;
			}
			return entry;
		}

		/// <summary>The endpoints, the ones with the more specific routes first.</summary>
		internal RouteEndpoint[] Endpoints(IServiceProvider services)
		{
			RouteEndpoint[]? endpoints = _endpoints;
			if (endpoints != null) return endpoints;

			lock (_entries)
			{
				if (_endpoints != null) return _endpoints;

				var built = new List<RouteEndpoint>();
				for (int i = 0; i != _entries.Count; ++i)
				{
					RouteEndpoint endpoint = Build(_entries[i], services);

					// like a stable sort: endpoints of equally specific routes stay in the order they were mapped
					int at = built.Count;
					while (at != 0 && RoutePattern.Compare(endpoint.RoutePattern, built[at - 1].RoutePattern) < 0) --at;
					built.Insert(at, endpoint);
				}
				_endpoints = built.ToArray();
				return _endpoints;
			}
		}

		private static void ApplyGroups(RouteGroupBuilder? group, EndpointBuilder builder, bool last)
		{
			if (group == null) return;

			if (!last)
			{
				// the outermost group first
				ApplyGroups(group.Parent, builder, false);
				for (int i = 0; i != group.Conventions.Count; ++i) group.Conventions[i](builder);
			}
			else
			{
				for (int i = 0; i != group.FinallyConventions.Count; ++i) group.FinallyConventions[i](builder);
				ApplyGroups(group.Parent, builder, true);
			}
		}

		private static RouteEndpoint Build(EndpointEntry entry, IServiceProvider services)
		{
			RoutePattern pattern = RoutePattern.Parse(entry.Pattern);
			var builder = new RouteEndpointBuilder(null, pattern, 0);
			builder.ApplicationServices = services;
			builder.DisplayName = (entry.Methods == null ? "HTTP: " : "HTTP: " + string.Join(", ", entry.Methods) + " ") + entry.Pattern;

			// what the handler says about itself
			Delegate described = entry.Handler ?? entry.RequestDelegate!;
			object[] attributes = EndpointAttributes.Of(described);
			for (int i = 0; i != attributes.Length; ++i) builder.Metadata.Add(attributes[i]);
			if (entry.Methods != null) builder.Metadata.Add(new HttpMethodMetadata(entry.Methods));

			ApplyGroups(entry.Group, builder, false);
			for (int i = 0; i != entry.Conventions.Count; ++i) entry.Conventions[i](builder);
			for (int i = 0; i != entry.FinallyConventions.Count; ++i) entry.FinallyConventions[i](builder);
			ApplyGroups(entry.Group, builder, true);

			RequestDelegate requestDelegate = entry.Handler != null
				? RouteHandler.Create(entry.Handler, pattern, entry.Methods, services, builder.Filters)
				: RouteHandler.Create(entry.RequestDelegate!, builder.Filters);

			var endpoint = new RouteEndpoint(requestDelegate, pattern, builder.Order, new EndpointMetadataCollection(builder.Metadata), builder.DisplayName);
			endpoint.Methods = entry.Methods;
			return endpoint;
		}

		private static bool Answers(RouteEndpoint endpoint, string method)
		{
			string[]? methods = endpoint.Methods;
			if (methods == null) return true;
			for (int i = 0; i != methods.Length; ++i)
			{
				if (string.Equals(methods[i], method, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}

		/// <summary>
		/// Finds the endpoint of a request and puts it and the values of its route into the context. Like
		/// ASP.NET Core, an address that only endpoints of other methods have gets an endpoint that answers
		/// with status 405 and the methods that are allowed.
		/// </summary>
		internal void Match(DefaultHttpContext context, IServiceProvider services)
		{
			RouteEndpoint[] endpoints = Endpoints(services);
			HttpRequest request = context.Request;
			string[] segments = RoutePattern.Split(request.Path.Value ?? string.Empty);
			string method = request.Method;

			List<string>? allowed = null;
			var values = new RouteValueDictionary();
			for (int i = 0; i != endpoints.Length; ++i)
			{
				RouteEndpoint endpoint = endpoints[i];
				values.Clear();
				if (!endpoint.RoutePattern.Match(segments, values)) continue;

				if (Answers(endpoint, method))
				{
					request.RouteValues = values;
					context.Endpoint = endpoint;
					return;
				}

				if (allowed == null) allowed = new List<string>();
				for (int n = 0; n != endpoint.Methods!.Length; ++n)
				{
					if (!allowed.Contains(endpoint.Methods[n])) allowed.Add(endpoint.Methods[n]);
				}
			}

			if (allowed != null)
			{
				allowed.Sort(StringComparer.Ordinal);
				string allow = string.Join(", ", allowed);
				context.Endpoint = new Endpoint(httpContext =>
				{
					httpContext.Response.StatusCode = 405;
					httpContext.Response.Headers["Allow"] = allow;
					return Task.CompletedTask;
				}, EndpointMetadataCollection.Empty, "405 HTTP Method Not Supported");
			}
		}
	}

	/// <summary>The attributes of the method behind a handler.</summary>
	internal static class EndpointAttributes
	{
		internal static object[] Of(Delegate handler)
		{
			try
			{
				return handler.Method.GetCustomAttributes(true);
			}
			catch (NotSupportedException)
			{
				// a method the runtime has no description of (see Delegate.Method): nothing is known about it
				return new object[0];
			}
		}
	}

	/// <summary>
	/// A group of routes: a prefix for the routes of the endpoints that are mapped with it, and what is said
	/// about the group (RequireAuthorization, AddEndpointFilter, ...) for all of them.
	/// </summary>
	public sealed class RouteGroupBuilder : IEndpointRouteBuilder, IEndpointConventionBuilder, IEndpointRegistrar
	{
		private readonly IEndpointRegistrar _owner;

		internal RouteGroupBuilder(IEndpointRegistrar owner, RouteGroupBuilder? parent, string prefix, IServiceProvider services)
		{
			_owner = owner;
			Parent = parent;
			Prefix = parent == null ? prefix : RoutePattern.Combine(parent.Prefix, prefix);
			ServiceProvider = services;
		}

		internal RouteGroupBuilder? Parent { get; }
		internal string Prefix { get; }
		internal readonly List<Action<EndpointBuilder>> Conventions = new List<Action<EndpointBuilder>>();
		internal readonly List<Action<EndpointBuilder>> FinallyConventions = new List<Action<EndpointBuilder>>();

		public IServiceProvider ServiceProvider { get; }

		public void Add(Action<EndpointBuilder> convention)
		{
			if (convention == null) throw new ArgumentNullException("convention");
			Conventions.Add(convention);
		}

		public void Finally(Action<EndpointBuilder> finallyConvention)
		{
			if (finallyConvention == null) throw new ArgumentNullException("finallyConvention");
			FinallyConventions.Add(finallyConvention);
		}

		EndpointRegistry IEndpointRegistrar.Registry => _owner.Registry;
		RouteGroupBuilder? IEndpointRegistrar.Group => this;
	}

	/// <summary>What endpoints are added to: the endpoints of the application, and the group they are in.</summary>
	internal interface IEndpointRegistrar
	{
		EndpointRegistry Registry { get; }
		RouteGroupBuilder? Group { get; }
	}

	/// <summary>
	/// Makes a handler (any function of the program) into what answers a request: finds out where the values
	/// of its parameters come from, calls it and writes what it returns.
	///
	/// Like ASP.NET Core:
	/// - A parameter is, in this order: what its attribute says ([FromRoute], [FromQuery], [FromHeader],
	///   [FromBody], [FromServices]); the context, the request, the response, the user (ClaimsPrincipal) or the
	///   CancellationToken of the request; for the simple types (texts, numbers, bools, enums, Guids, times) the
	///   part of the route of its name, else the value of the query of its name; a service; else the JSON of
	///   the body (not for GET, HEAD, DELETE and OPTIONS).
	/// - A parameter is optional when it can be null or has a default value. A request without a value for a
	///   parameter that is not optional, or with a text that is no value of its type, is answered with status
	///   400; a body that is not JSON with 415.
	/// - The result: an IResult writes the response; a text is "text/plain; charset=utf-8"; anything else is
	///   written as JSON; tasks are awaited first.
	///
	/// Deviations from ASP.NET Core: the handler is called by its description (Delegate.Method, DynamicInvoke)
	/// when the request comes, there is no generated code for it; it cannot be a method of a generic type or a
	/// generic method. Parameters cannot be lists of the query other than string[] and StringValues, nor
	/// types with their own TryParse or BindAsync, nor [AsParameters] objects, forms or files. When a request
	/// is answered with 400 because of its parameters, the filters of the endpoint are not called.
	/// </summary>
	internal sealed class RouteHandler
	{
		private const int FromContext = 0;
		private const int FromRequest = 1;
		private const int FromResponse = 2;
		private const int FromUser = 3;
		private const int FromCancellation = 4;
		private const int FromRoute = 5;
		private const int FromQuery = 6;
		private const int FromHeader = 7;
		private const int FromBody = 8;
		private const int FromServices = 9;

		private sealed class Parameter
		{
			internal int Source;
			internal string Name = string.Empty;

			/// <summary>The type of the parameter.</summary>
			internal Type Type = typeof(object);

			/// <summary>The type of the values that are read: for int? that is int.</summary>
			internal Type ValueType = typeof(object);

			internal bool Optional;
			internal bool HasDefault;
			internal object? Default;
		}

		private readonly Delegate _handler;
		private readonly Type _returnType;
		private readonly Parameter[] _parameters;
		private readonly int _body = -1;
		private EndpointFilterDelegate? _filtered;

		private RouteHandler(Delegate handler, RoutePattern pattern, string[]? methods, IServiceProvider services)
		{
			_handler = handler;

			System.Reflection.MethodInfo method;
			try
			{
				method = handler.Method;
			}
			catch (NotSupportedException error)
			{
				throw new NotSupportedException("The handler of the route '" + pattern.RawText + "' cannot be described: " + error.Message, error);
			}

			_returnType = method.ReturnType;
			var isService = services.GetService(typeof(IServiceProviderIsService)) as IServiceProviderIsService;
			var nullability = new System.Reflection.NullabilityInfoContext();

			System.Reflection.ParameterInfo[] parameters = method.GetParameters();
			_parameters = new Parameter[parameters.Length];
			for (int i = 0; i != parameters.Length; ++i)
			{
				System.Reflection.ParameterInfo info = parameters[i];
				Type type = info.ParameterType;
				Type? underlying = Nullable.GetUnderlyingType(type);

				var parameter = new Parameter();
				parameter.Name = info.Name ?? string.Empty;
				parameter.Type = type;
				parameter.ValueType = underlying ?? type;
				parameter.HasDefault = info.HasDefaultValue;
				if (parameter.HasDefault) parameter.Default = info.DefaultValue;
				parameter.Optional = parameter.HasDefault || underlying != null
					|| (!type.IsValueType && nullability.Create(info).ReadState != System.Reflection.NullabilityState.NotNull);

				parameter.Source = -1;
				object[] attributes = info.GetCustomAttributes(true);
				for (int n = 0; n != attributes.Length; ++n)
				{
					object attribute = attributes[n];
					if (attribute is Microsoft.AspNetCore.Mvc.FromRouteAttribute route)
					{
						parameter.Source = FromRoute;
						if (route.Name != null) parameter.Name = route.Name;
						if (!pattern.HasParameter(parameter.Name))
						{
							throw new InvalidOperationException("'" + parameter.Name + "' is not a route parameter of the route '" + pattern.RawText + "'.");
						}
					}
					else if (attribute is Microsoft.AspNetCore.Mvc.FromQueryAttribute query)
					{
						parameter.Source = FromQuery;
						if (query.Name != null) parameter.Name = query.Name;
					}
					else if (attribute is Microsoft.AspNetCore.Mvc.FromHeaderAttribute header)
					{
						parameter.Source = FromHeader;
						if (header.Name != null) parameter.Name = header.Name;
					}
					else if (attribute is Microsoft.AspNetCore.Mvc.FromBodyAttribute body)
					{
						parameter.Source = FromBody;
						if (body.EmptyBodyBehavior == Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow) parameter.Optional = true;
						else if (body.EmptyBodyBehavior == Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Disallow) parameter.Optional = false;
					}
					else if (attribute is Microsoft.AspNetCore.Mvc.FromServicesAttribute)
					{
						parameter.Source = FromServices;
					}
					else if (attribute is Microsoft.AspNetCore.Mvc.FromFormAttribute || attribute is AsParametersAttribute)
					{
						throw new NotSupportedException("The parameter '" + parameter.Name + "' of the handler of the route '" + pattern.RawText + "' is read from a form or is an object of parameters "
							+ "([FromForm], [AsParameters]): IL2X does not support that.");
					}
				}

				if (parameter.Source < 0)
				{
					if (type == typeof(HttpContext)) parameter.Source = FromContext;
					else if (type == typeof(HttpRequest)) parameter.Source = FromRequest;
					else if (type == typeof(HttpResponse)) parameter.Source = FromResponse;
					else if (type == typeof(System.Security.Claims.ClaimsPrincipal)) parameter.Source = FromUser;
					else if (type == typeof(System.Threading.CancellationToken)) parameter.Source = FromCancellation;
					else if (IsText(parameter)) parameter.Source = pattern.HasParameter(parameter.Name) ? FromRoute : FromQuery;
					else if (isService != null && isService.IsService(type)) parameter.Source = FromServices;
					else
					{
						if (!InfersBody(methods))
						{
							throw new InvalidOperationException("The parameter '" + parameter.Name + "' of the handler of the route '" + pattern.RawText + "' is neither a simple type nor a service: "
								+ "it would be the body of the request, but handlers of GET, HEAD, DELETE and OPTIONS have no body unless a parameter says so with [FromBody]. "
								+ "Did you mean to register '" + type + "' as a service?");
						}
						parameter.Source = FromBody;
					}
				}
				else if ((parameter.Source == FromRoute || parameter.Source == FromQuery || parameter.Source == FromHeader) && !IsText(parameter))
				{
					throw new NotSupportedException("The parameter '" + parameter.Name + "' of the handler of the route '" + pattern.RawText + "' has the type '" + type
						+ "', which cannot be made of a text. IL2X supports texts, numbers, bools, enums, Guids, DateTime and DateTimeOffset, string[] and StringValues.");
				}

				if (parameter.Source == FromBody)
				{
					if (_body >= 0) throw new InvalidOperationException("The handler of the route '" + pattern.RawText + "' has more than one parameter that is the body of the request.");
					_body = i;
				}
				_parameters[i] = parameter;
			}
		}

		private static bool IsText(Parameter parameter)
		{
			return SimpleValues.IsSimple(parameter.ValueType) || parameter.Type == typeof(string[]) || parameter.Type == typeof(Microsoft.Extensions.Primitives.StringValues);
		}

		private static bool InfersBody(string[]? methods)
		{
			if (methods == null) return false;
			for (int i = 0; i != methods.Length; ++i)
			{
				string method = methods[i];
				if (!HttpMethods.IsPost(method) && !HttpMethods.IsPut(method) && !HttpMethods.IsPatch(method)) return false;
			}
			return true;
		}

		internal static RequestDelegate Create(Delegate handler, RoutePattern pattern, string[]? methods, IServiceProvider services, List<Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>>> filters)
		{
			var routeHandler = new RouteHandler(handler, pattern, methods, services);
			if (filters.Count != 0)
			{
				routeHandler._filtered = Chain(filters, context => new ValueTask<object?>(routeHandler.CallAsync(((DefaultEndpointFilterInvocationContext)context).ArgumentArray)));
			}
			return routeHandler.InvokeAsync;
		}

		/// <summary>A handler of the context alone, with the filters of its endpoint around it.</summary>
		internal static RequestDelegate Create(RequestDelegate requestDelegate, List<Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>>> filters)
		{
			if (filters.Count == 0) return requestDelegate;

			EndpointFilterDelegate filtered = Chain(filters, async context =>
			{
				await requestDelegate(context.HttpContext).ConfigureAwait(false);
				return Microsoft.AspNetCore.Http.HttpResults.EmptyHttpResult.Instance;
			});
			return async httpContext =>
			{
				object? result = await filtered(new DefaultEndpointFilterInvocationContext(httpContext, new object?[] { httpContext })).ConfigureAwait(false);
				await WriteAsync(httpContext, result, typeof(object)).ConfigureAwait(false);
			};
		}

		/// <summary>The filters around what they are for: the first one is called first.</summary>
		private static EndpointFilterDelegate Chain(List<Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>>> filters, EndpointFilterDelegate last)
		{
			EndpointFilterDelegate next = last;
			for (int i = filters.Count - 1; i >= 0; --i)
			{
				Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> filter = filters[i];
				EndpointFilterDelegate inner = next;
				next = context => filter(context, inner);
			}
			return next;
		}

		/// <summary>Calls the handler and waits for what it returns; a handler that returns nothing gives the empty result.</summary>
		private async Task<object?> CallAsync(object?[] arguments)
		{
			object? result;
			try
			{
				result = _handler.DynamicInvoke(arguments);
			}
			catch (System.Reflection.TargetInvocationException error) when (error.InnerException != null)
			{
				throw error.InnerException;
			}

			if (_returnType == typeof(void)) return Microsoft.AspNetCore.Http.HttpResults.EmptyHttpResult.Instance;

			if (result is Task task)
			{
				await task.ConfigureAwait(false);
				return _returnType == typeof(Task) ? Microsoft.AspNetCore.Http.HttpResults.EmptyHttpResult.Instance : task.ResultAsObject;
			}
			if (result is ValueTask valueTask)
			{
				await valueTask.ConfigureAwait(false);
				return Microsoft.AspNetCore.Http.HttpResults.EmptyHttpResult.Instance;
			}
			if (result is IValueTaskObject valueTaskObject)
			{
				Task inner = valueTaskObject.AsTaskObject();
				await inner.ConfigureAwait(false);
				return inner.ResultAsObject;
			}
			return result;
		}

		private static Task WriteAsync(HttpContext context, object? result, Type returnType)
		{
			if (result is IResult writer) return writer.ExecuteAsync(context);

			if (result is string text)
			{
				if (context.Response.ContentType == null) context.Response.ContentType = "text/plain; charset=utf-8";
				return context.Response.WriteAsync(text);
			}

			if (result == null)
			{
				if (returnType == typeof(string)) return Task.CompletedTask;
				if (typeof(IResult).IsAssignableFrom(returnType)) throw new InvalidOperationException("The IResult returned by the Delegate must not be null.");
			}
			return HttpJson.WriteAsync(context, result, null);
		}

		/// <summary>The value of a parameter that is made of a text; false when the request has none or a wrong one.</summary>
		private static bool FromText(Parameter parameter, Microsoft.Extensions.Primitives.StringValues values, out object? value)
		{
			if (parameter.Type == typeof(Microsoft.Extensions.Primitives.StringValues))
			{
				value = values;
				return values.Count != 0 || parameter.Optional;
			}
			if (parameter.Type == typeof(string[]))
			{
				value = values.Count == 0 && parameter.Optional ? null : values.ToArray();
				return true;
			}

			string? text = values;
			if (text == null)
			{
				value = parameter.HasDefault ? parameter.Default : null;
				return parameter.Optional;
			}
			return SimpleValues.TryParse(parameter.ValueType, text, out value);
		}

		/// <summary>The body of the request as the parameter that is one. False when the request was answered instead: with 400 or 415.</summary>
		private async Task<bool> ReadBodyAsync(HttpContext context, object?[] arguments)
		{
			Parameter parameter = _parameters[_body];
			HttpRequest request = context.Request;

			bool hasBody = context is DefaultHttpContext known ? known.DefaultRequest.CanHaveBody : request.ContentLength.GetValueOrDefault() > 0;
			if (!hasBody)
			{
				if (parameter.Optional) return true;
				context.Response.StatusCode = 400;
				return false;
			}

			if (!request.HasJsonContentType())
			{
				context.Response.StatusCode = 415;
				return false;
			}

			object? value;
			try
			{
				byte[] body = await HttpJson.ReadBodyAsync(request, context.RequestAborted).ConfigureAwait(false);
				value = System.Text.Json.JsonSerializer.Deserialize(new ReadOnlySpan<byte>(body), HttpJson.Options(context).GetTypeInfo(parameter.Type));
			}
			catch (System.Text.Json.JsonException)
			{
				context.Response.StatusCode = 400;
				return false;
			}
			catch (System.IO.IOException)
			{
				context.Response.StatusCode = 400;
				return false;
			}

			if (value == null && !parameter.Optional)
			{
				context.Response.StatusCode = 400;
				return false;
			}
			arguments[_body] = value;
			return true;
		}

		private async Task InvokeAsync(HttpContext context)
		{
			var arguments = new object?[_parameters.Length];
			if (_body >= 0 && !await ReadBodyAsync(context, arguments).ConfigureAwait(false)) return;

			bool failed = false;
			for (int i = 0; i != _parameters.Length; ++i)
			{
				Parameter parameter = _parameters[i];
				object? value = null;
				switch (parameter.Source)
				{
					case FromContext: value = context; break;
					case FromRequest: value = context.Request; break;
					case FromResponse: value = context.Response; break;
					case FromUser: value = context.User; break;
					case FromCancellation: value = context.RequestAborted; break;
					case FromBody: continue;

					case FromRoute:
						object? routeValue;
						context.Request.RouteValues.TryGetValue(parameter.Name, out routeValue);
						if (!FromText(parameter, new Microsoft.Extensions.Primitives.StringValues(routeValue?.ToString()), out value)) failed = true;
						break;

					case FromQuery:
						if (!FromText(parameter, context.Request.Query[parameter.Name], out value)) failed = true;
						break;

					case FromHeader:
						if (!FromText(parameter, context.Request.Headers[parameter.Name], out value)) failed = true;
						break;

					case FromServices:
						value = context.RequestServices.GetService(parameter.Type);
						if (value == null && !parameter.Optional) throw new InvalidOperationException("No service for type '" + parameter.Type + "' has been registered.");
						break;
				}
				arguments[i] = value;
			}

			if (failed)
			{
				context.Response.StatusCode = 400;
				return;
			}

			object? result = _filtered != null
				? await _filtered(new DefaultEndpointFilterInvocationContext(context, arguments)).ConfigureAwait(false)
				: await CallAsync(arguments).ConfigureAwait(false);
			await WriteAsync(context, result, _returnType).ConfigureAwait(false);
		}
	}
}

namespace Microsoft.AspNetCore.Builder
{
	/// <summary>What an endpoint is made of when the application starts: the conventions of the endpoint and of its groups change it.</summary>
	public abstract class EndpointBuilder
	{
		public RequestDelegate? RequestDelegate { get; set; }
		public string? DisplayName { get; set; }
		public IList<object> Metadata { get; } = new List<object>();

		/// <summary>The services of the application.</summary>
		public IServiceProvider ApplicationServices { get; set; } = EmptyServices.Instance;

		/// <summary>The filters of the endpoint, the outermost first.</summary>
		internal readonly List<Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>>> Filters = new List<Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>>>();

		public abstract Endpoint Build();
	}

	public sealed class RouteEndpointBuilder : EndpointBuilder
	{
		public RouteEndpointBuilder(RequestDelegate? requestDelegate, RoutePattern routePattern, int order)
		{
			RequestDelegate = requestDelegate;
			RoutePattern = routePattern ?? throw new ArgumentNullException("routePattern");
			Order = order;
		}

		public RoutePattern RoutePattern { get; set; }
		public int Order { get; set; }

		public override Endpoint Build()
		{
			if (RequestDelegate == null) throw new InvalidOperationException("RequestDelegate must be specified to construct a RouteEndpoint.");
			return new RouteEndpoint(RequestDelegate, RoutePattern, Order, new EndpointMetadataCollection(Metadata), DisplayName);
		}
	}

	/// <summary>Something that changes endpoints when they are made: an endpoint that was mapped, or a group.</summary>
	public interface IEndpointConventionBuilder
	{
		/// <summary>Adds a change to the endpoint, or to the endpoints of the group.</summary>
		void Add(Action<EndpointBuilder> convention);

		/// <summary>Adds a change that is made after all others.</summary>
		void Finally(Action<EndpointBuilder> finallyConvention);
	}

	/// <summary>An endpoint that was mapped: more can be said about it.</summary>
	public sealed class RouteHandlerBuilder : IEndpointConventionBuilder
	{
		private readonly EndpointEntry _entry;

		internal RouteHandlerBuilder(EndpointEntry entry)
		{
			_entry = entry;
		}

		public void Add(Action<EndpointBuilder> convention)
		{
			if (convention == null) throw new ArgumentNullException("convention");
			_entry.Conventions.Add(convention);
		}

		public void Finally(Action<EndpointBuilder> finallyConvention)
		{
			if (finallyConvention == null) throw new ArgumentNullException("finallyConvention");
			_entry.FinallyConventions.Add(finallyConvention);
		}
	}

	public static class EndpointRouteBuilderExtensions
	{
		private static readonly string[] s_get = { "GET" };
		private static readonly string[] s_post = { "POST" };
		private static readonly string[] s_put = { "PUT" };
		private static readonly string[] s_delete = { "DELETE" };
		private static readonly string[] s_patch = { "PATCH" };

		private static IEndpointRegistrar Registrar(IEndpointRouteBuilder endpoints)
		{
			if (endpoints == null) throw new ArgumentNullException("endpoints");
			var registrar = endpoints as IEndpointRegistrar;
			if (registrar == null) throw new NotSupportedException("Endpoints are mapped with a WebApplication or a group of one.");
			return registrar;
		}

		private static string[] Methods(IEnumerable<string> httpMethods)
		{
			if (httpMethods == null) throw new ArgumentNullException("httpMethods");
			var methods = new List<string>();
			foreach (string method in httpMethods) methods.Add(method.ToUpperInvariant());
			return methods.ToArray();
		}

		private static RouteHandlerBuilder Add(IEndpointRouteBuilder endpoints, string pattern, string[]? methods, Delegate handler)
		{
			if (handler == null) throw new ArgumentNullException("handler");
			IEndpointRegistrar registrar = Registrar(endpoints);

			// a function of the context alone that was given as any function
			if (handler is RequestDelegate requestDelegate) return new RouteHandlerBuilder(registrar.Registry.Add(registrar.Group, pattern, methods, null, requestDelegate));
			return new RouteHandlerBuilder(registrar.Registry.Add(registrar.Group, pattern, methods, handler, null));
		}

		private static RouteHandlerBuilder Add(IEndpointRouteBuilder endpoints, string pattern, string[]? methods, RequestDelegate requestDelegate)
		{
			if (requestDelegate == null) throw new ArgumentNullException("requestDelegate");
			IEndpointRegistrar registrar = Registrar(endpoints);
			return new RouteHandlerBuilder(registrar.Registry.Add(registrar.Group, pattern, methods, null, requestDelegate));
		}

		// ---- handlers: any function, see RouteHandler ----

		public static RouteHandlerBuilder MapGet(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => Add(endpoints, pattern, s_get, handler);
		public static RouteHandlerBuilder MapPost(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => Add(endpoints, pattern, s_post, handler);
		public static RouteHandlerBuilder MapPut(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => Add(endpoints, pattern, s_put, handler);
		public static RouteHandlerBuilder MapDelete(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => Add(endpoints, pattern, s_delete, handler);
		public static RouteHandlerBuilder MapPatch(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => Add(endpoints, pattern, s_patch, handler);

		public static RouteHandlerBuilder MapMethods(this IEndpointRouteBuilder endpoints, string pattern, IEnumerable<string> httpMethods, Delegate handler)
			=> Add(endpoints, pattern, Methods(httpMethods), handler);

		/// <summary>An endpoint for all methods.</summary>
		public static RouteHandlerBuilder Map(this IEndpointRouteBuilder endpoints, string pattern, Delegate handler) => Add(endpoints, pattern, null, handler);

		// ---- handlers of the context alone ----

		public static IEndpointConventionBuilder MapGet(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate requestDelegate) => Add(endpoints, pattern, s_get, requestDelegate);
		public static IEndpointConventionBuilder MapPost(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate requestDelegate) => Add(endpoints, pattern, s_post, requestDelegate);
		public static IEndpointConventionBuilder MapPut(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate requestDelegate) => Add(endpoints, pattern, s_put, requestDelegate);
		public static IEndpointConventionBuilder MapDelete(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate requestDelegate) => Add(endpoints, pattern, s_delete, requestDelegate);
		public static IEndpointConventionBuilder MapPatch(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate requestDelegate) => Add(endpoints, pattern, s_patch, requestDelegate);

		public static IEndpointConventionBuilder MapMethods(this IEndpointRouteBuilder endpoints, string pattern, IEnumerable<string> httpMethods, RequestDelegate requestDelegate)
			=> Add(endpoints, pattern, Methods(httpMethods), requestDelegate);

		public static IEndpointConventionBuilder Map(this IEndpointRouteBuilder endpoints, string pattern, RequestDelegate requestDelegate) => Add(endpoints, pattern, null, requestDelegate);

		/// <summary>A group of routes below a prefix (see <see cref="RouteGroupBuilder"/>).</summary>
		public static RouteGroupBuilder MapGroup(this IEndpointRouteBuilder endpoints, string prefix)
		{
			if (prefix == null) throw new ArgumentNullException("prefix");
			IEndpointRegistrar registrar = Registrar(endpoints);

			// a prefix that cannot be read is told here
			RoutePattern.Parse(registrar.Group == null ? prefix : RoutePattern.Combine(registrar.Group.Prefix, prefix));
			return new RouteGroupBuilder(registrar, registrar.Group, prefix, endpoints.ServiceProvider);
		}
	}

	public static class RoutingEndpointConventionBuilderExtensions
	{
		/// <summary>Adds objects to what is known about the endpoints (their metadata).</summary>
		public static TBuilder WithMetadata<TBuilder>(this TBuilder builder, params object[] items) where TBuilder : IEndpointConventionBuilder
		{
			if (builder == null) throw new ArgumentNullException("builder");
			if (items == null) throw new ArgumentNullException("items");
			builder.Add(endpoint =>
			{
				for (int i = 0; i != items.Length; ++i) endpoint.Metadata.Add(items[i]);
			});
			return builder;
		}

		public static TBuilder WithName<TBuilder>(this TBuilder builder, string endpointName) where TBuilder : IEndpointConventionBuilder
			=> WithMetadata(builder, new EndpointNameMetadata(endpointName));

		public static TBuilder WithDisplayName<TBuilder>(this TBuilder builder, string displayName) where TBuilder : IEndpointConventionBuilder
		{
			if (builder == null) throw new ArgumentNullException("builder");
			builder.Add(endpoint => endpoint.DisplayName = displayName);
			return builder;
		}

		public static TBuilder WithTags<TBuilder>(this TBuilder builder, params string[] tags) where TBuilder : IEndpointConventionBuilder
			=> WithMetadata(builder, new TagsAttribute(tags));

		/// <summary>For the description of the application (OpenAPI), which IL2X does not make: nothing happens.</summary>
		public static TBuilder WithDescription<TBuilder>(this TBuilder builder, string description) where TBuilder : IEndpointConventionBuilder => builder;

		/// <summary>For the description of the application (OpenAPI), which IL2X does not make: nothing happens.</summary>
		public static TBuilder WithSummary<TBuilder>(this TBuilder builder, string summary) where TBuilder : IEndpointConventionBuilder => builder;

		/// <summary>For the description of the application (OpenAPI), which IL2X does not make: nothing happens.</summary>
		public static TBuilder ExcludeFromDescription<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder => builder;

		/// <summary>For the description of the application (OpenAPI), which IL2X does not make: nothing happens.</summary>
		public static RouteHandlerBuilder Produces(this RouteHandlerBuilder builder, int statusCode, Type? responseType = null, string? contentType = null) => builder;

		/// <summary>For the description of the application (OpenAPI), which IL2X does not make: nothing happens.</summary>
		public static RouteHandlerBuilder Produces<TResponse>(this RouteHandlerBuilder builder, int statusCode = 200, string? contentType = null) => builder;

		/// <summary>For the description of the application (OpenAPI), which IL2X does not make: nothing happens.</summary>
		public static RouteHandlerBuilder ProducesProblem(this RouteHandlerBuilder builder, int statusCode, string? contentType = null) => builder;
	}

	public static class EndpointFilterExtensions
	{
		/// <summary>Adds code around the handlers of the endpoints (see <see cref="IEndpointFilter"/>). The filter that was added first is called first.</summary>
		public static TBuilder AddEndpointFilter<TBuilder>(this TBuilder builder, Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> routeHandlerFilter)
			where TBuilder : IEndpointConventionBuilder
		{
			if (builder == null) throw new ArgumentNullException("builder");
			if (routeHandlerFilter == null) throw new ArgumentNullException("routeHandlerFilter");
			builder.Add(endpoint => endpoint.Filters.Add(routeHandlerFilter));
			return builder;
		}

		public static TBuilder AddEndpointFilter<TBuilder>(this TBuilder builder, IEndpointFilter filter) where TBuilder : IEndpointConventionBuilder
		{
			if (filter == null) throw new ArgumentNullException("filter");
			return AddEndpointFilter(builder, filter.InvokeAsync);
		}

		/// <summary>A filter that is made when the application starts, with the services of the application its constructor wants.</summary>
		public static TBuilder AddEndpointFilter<TBuilder, TFilterType>(this TBuilder builder)
			where TBuilder : IEndpointConventionBuilder
			where TFilterType : IEndpointFilter
		{
			if (builder == null) throw new ArgumentNullException("builder");
			builder.Add(endpoint =>
			{
				var filter = (IEndpointFilter)ServiceActivator.Create(typeof(TFilterType), ProviderResolver.Of(endpoint.ApplicationServices));
				endpoint.Filters.Add(filter.InvokeAsync);
			});
			return builder;
		}

		public static RouteHandlerBuilder AddEndpointFilter<TFilterType>(this RouteHandlerBuilder builder) where TFilterType : IEndpointFilter
			=> AddEndpointFilter<RouteHandlerBuilder, TFilterType>(builder);

		public static RouteGroupBuilder AddEndpointFilter<TFilterType>(this RouteGroupBuilder builder) where TFilterType : IEndpointFilter
			=> AddEndpointFilter<RouteGroupBuilder, TFilterType>(builder);
	}
}
