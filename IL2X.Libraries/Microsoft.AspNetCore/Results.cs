using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

// What handlers return: objects that write a response.
//
// Deviations from ASP.NET Core:
// - Values are written as JSON with the metadata the JSON options of the application have for what the value
//   is (its type when the program runs); there is no reflection.
// - Not there: results that need the address of a named route (CreatedAtRoute, AcceptedAtRoute,
//   RedirectToRoute), files of the disk and streams, sign-in and sign-out, server-sent events.
// - ProblemDetails are written by this library, with the names of RFC 9457 as they are.

namespace Microsoft.AspNetCore.Http
{
	/// <summary>Writes a response.</summary>
	public interface IResult
	{
		Task ExecuteAsync(HttpContext httpContext);
	}

	/// <summary>A result that says which status it sets.</summary>
	public interface IStatusCodeHttpResult
	{
		int? StatusCode { get; }
	}

	/// <summary>A result that has a value.</summary>
	public interface IValueHttpResult
	{
		object? Value { get; }
	}

	internal static class ResultWriter
	{
		/// <summary>Sets the status and writes a value as JSON; nothing is written for no value.</summary>
		internal static Task WriteAsync(HttpContext httpContext, int statusCode, object? value)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			httpContext.Response.StatusCode = statusCode;
			return value == null ? Task.CompletedTask : HttpJson.WriteAsync(httpContext, value, null);
		}

		internal static Task StatusAsync(HttpContext httpContext, int statusCode)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			httpContext.Response.StatusCode = statusCode;
			return Task.CompletedTask;
		}

		/// <summary>The usual text of a status, for problems that have no title.</summary>
		internal static string? ReasonPhrase(int statusCode)
		{
			switch (statusCode)
			{
				case 400: return "Bad Request";
				case 401: return "Unauthorized";
				case 402: return "Payment Required";
				case 403: return "Forbidden";
				case 404: return "Not Found";
				case 405: return "Method Not Allowed";
				case 406: return "Not Acceptable";
				case 408: return "Request Timeout";
				case 409: return "Conflict";
				case 410: return "Gone";
				case 411: return "Length Required";
				case 412: return "Precondition Failed";
				case 413: return "Payload Too Large";
				case 414: return "URI Too Long";
				case 415: return "Unsupported Media Type";
				case 416: return "Range Not Satisfiable";
				case 418: return "I'm a teapot";
				case 422: return "Unprocessable Entity";
				case 426: return "Upgrade Required";
				case 428: return "Precondition Required";
				case 429: return "Too Many Requests";
				case 431: return "Request Header Fields Too Large";
				case 451: return "Unavailable For Legal Reasons";
				case 500: return "Internal Server Error";
				case 501: return "Not Implemented";
				case 502: return "Bad Gateway";
				case 503: return "Service Unavailable";
				case 504: return "Gateway Timeout";
				case 505: return "HTTP Version Not Supported";
			}
			return null;
		}

		/// <summary>The section of RFC 9110 that describes a status, and the title problems of that status get.</summary>
		private static bool Defaults(int statusCode, out string section, out string title)
		{
			section = string.Empty;
			title = string.Empty;
			switch (statusCode)
			{
				case 400: section = "15.5.1"; title = "Bad Request"; return true;
				case 401: section = "15.5.2"; title = "Unauthorized"; return true;
				case 403: section = "15.5.4"; title = "Forbidden"; return true;
				case 404: section = "15.5.5"; title = "Not Found"; return true;
				case 405: section = "15.5.6"; title = "Method Not Allowed"; return true;
				case 406: section = "15.5.7"; title = "Not Acceptable"; return true;
				case 408: section = "15.5.9"; title = "Request Timeout"; return true;
				case 409: section = "15.5.10"; title = "Conflict"; return true;
				case 412: section = "15.5.13"; title = "Precondition Failed"; return true;
				case 415: section = "15.5.16"; title = "Unsupported Media Type"; return true;
				case 422: section = "15.5.21"; title = "Unprocessable Entity"; return true;
				case 426: section = "15.5.22"; title = "Upgrade Required"; return true;
				case 500: section = "15.6.1"; title = "An error occurred while processing your request."; return true;
				case 502: section = "15.6.3"; title = "Bad Gateway"; return true;
				case 503: section = "15.6.4"; title = "Service Unavailable"; return true;
				case 504: section = "15.6.5"; title = "Gateway Timeout"; return true;
			}
			return false;
		}

		/// <summary>Like ASP.NET Core: a problem without a status is one of the server, and gets the type and the title of its status.</summary>
		internal static void ApplyDefaults(ProblemDetails problem, int? statusCode)
		{
			if (problem.Status == null) problem.Status = statusCode ?? (problem is HttpValidationProblemDetails ? 400 : 500);

			if (Defaults(problem.Status.Value, out string section, out string title))
			{
				if (problem.Title == null) problem.Title = title;
				if (problem.Type == null) problem.Type = "https://tools.ietf.org/html/rfc9110#section-" + section;
			}
			else if (problem.Title == null)
			{
				problem.Title = ReasonPhrase(problem.Status.Value);
			}
		}

		private static void WriteExtension(Utf8JsonWriter writer, string name, object? value, JsonSerializerOptions options)
		{
			writer.WritePropertyName(name);
			if (value == null) writer.WriteNullValue();
			else if (value is string text) writer.WriteStringValue(text);
			else if (value is bool flag) writer.WriteBooleanValue(flag);
			else if (value is int number) writer.WriteNumberValue(number);
			else if (value is long big) writer.WriteNumberValue(big);
			else if (value is double real) writer.WriteNumberValue(real);
			else JsonSerializer.Serialize(writer, value, options.GetTypeInfo(value.GetType()));
		}

		internal static byte[] ProblemJson(ProblemDetails problem, JsonSerializerOptions options)
		{
			var buffer = new ArrayBufferWriter<byte>();
			using (var writer = new Utf8JsonWriter(buffer))
			{
				writer.WriteStartObject();
				if (problem.Type != null) writer.WriteString("type", problem.Type);
				if (problem.Title != null) writer.WriteString("title", problem.Title);
				if (problem.Status != null) writer.WriteNumber("status", problem.Status.Value);
				if (problem.Detail != null) writer.WriteString("detail", problem.Detail);
				if (problem.Instance != null) writer.WriteString("instance", problem.Instance);

				if (problem is HttpValidationProblemDetails validation)
				{
					writer.WriteStartObject("errors");
					foreach (KeyValuePair<string, string[]> error in validation.Errors)
					{
						writer.WriteStartArray(error.Key);
						for (int i = 0; i != error.Value.Length; ++i) writer.WriteStringValue(error.Value[i]);
						writer.WriteEndArray();
					}
					writer.WriteEndObject();
				}

				foreach (KeyValuePair<string, object?> extension in problem.Extensions) WriteExtension(writer, extension.Key, extension.Value, options);
				writer.WriteEndObject();
			}
			return buffer.WrittenSpan.ToArray();
		}

		internal static Task WriteProblemAsync(HttpContext httpContext, ProblemDetails problem)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");

			byte[] json = ProblemJson(problem, HttpJson.Options(httpContext));
			if (problem.Status != null) httpContext.Response.StatusCode = problem.Status.Value;
			httpContext.Response.ContentType = "application/problem+json";
			return httpContext.Response.Body.WriteAsync(json, 0, json.Length);
		}
	}

	/// <summary>The results of handlers, as IResult.</summary>
	public static class Results
	{
		/// <summary>A result that does nothing.</summary>
		public static IResult Empty => EmptyHttpResult.Instance;

		public static IResult Ok(object? value = null) => value == null ? TypedResults.Ok() : new Ok<object>(value);
		public static IResult Ok<TValue>(TValue? value) => value == null ? TypedResults.Ok() : new Ok<TValue>(value);

		public static IResult Created() => new Created((string?)null);
		public static IResult Created(string? uri, object? value) => value == null ? new Created(uri) : new Created<object>(uri, value);
		public static IResult Created(Uri? uri, object? value) => Created(uri?.ToString(), value);
		public static IResult Created<TValue>(string? uri, TValue? value) => value == null ? new Created(uri) : new Created<TValue>(uri, value);
		public static IResult Created<TValue>(Uri? uri, TValue? value) => Created(uri?.ToString(), value);

		public static IResult Accepted(string? uri = null, object? value = null) => value == null ? new Accepted(uri) : new Accepted<object>(uri, value);
		public static IResult Accepted<TValue>(string? uri = null, TValue? value = default) => value == null ? new Accepted(uri) : new Accepted<TValue>(uri, value);

		public static IResult NoContent() => TypedResults.NoContent();

		public static IResult NotFound(object? value = null) => value == null ? TypedResults.NotFound() : new NotFound<object>(value);
		public static IResult NotFound<TValue>(TValue? value) => value == null ? TypedResults.NotFound() : new NotFound<TValue>(value);

		public static IResult BadRequest(object? error = null) => error == null ? TypedResults.BadRequest() : new BadRequest<object>(error);
		public static IResult BadRequest<TValue>(TValue? error) => error == null ? TypedResults.BadRequest() : new BadRequest<TValue>(error);

		public static IResult Conflict(object? error = null) => error == null ? TypedResults.Conflict() : new Conflict<object>(error);
		public static IResult Conflict<TValue>(TValue? error) => error == null ? TypedResults.Conflict() : new Conflict<TValue>(error);

		public static IResult UnprocessableEntity(object? error = null) => error == null ? TypedResults.UnprocessableEntity() : new UnprocessableEntity<object>(error);
		public static IResult UnprocessableEntity<TValue>(TValue? error) => error == null ? TypedResults.UnprocessableEntity() : new UnprocessableEntity<TValue>(error);

		/// <summary>Status 401, without asking the client to log in (see <see cref="Challenge"/>).</summary>
		public static IResult Unauthorized() => TypedResults.Unauthorized();

		/// <summary>The answer of the authentication of the application to a request it does not know the sender of.</summary>
		public static IResult Challenge(AuthenticationProperties? properties = null, IList<string>? authenticationSchemes = null) => TypedResults.Challenge(properties, authenticationSchemes);

		/// <summary>The answer of the authentication of the application to a request whose sender may not do what it asks for.</summary>
		public static IResult Forbid(AuthenticationProperties? properties = null, IList<string>? authenticationSchemes = null) => TypedResults.Forbid(properties, authenticationSchemes);

		public static IResult StatusCode(int statusCode) => TypedResults.StatusCode(statusCode);

		public static IResult Text(string? content, string? contentType = null, Encoding? contentEncoding = null) => TypedResults.Text(content, contentType, contentEncoding, null);
		public static IResult Text(string? content, string? contentType, Encoding? contentEncoding, int? statusCode) => TypedResults.Text(content, contentType, contentEncoding, statusCode);
		public static IResult Content(string? content, string? contentType = null, Encoding? contentEncoding = null) => TypedResults.Text(content, contentType, contentEncoding, null);
		public static IResult Content(string? content, string? contentType, Encoding? contentEncoding, int? statusCode) => TypedResults.Text(content, contentType, contentEncoding, statusCode);

		public static IResult Json(object? data, JsonSerializerOptions? options = null, string? contentType = null, int? statusCode = null)
			=> new JsonHttpResult<object>(data, options, null, statusCode, contentType);

		public static IResult Json<TValue>(TValue? data, JsonSerializerOptions? options = null, string? contentType = null, int? statusCode = null)
			=> new JsonHttpResult<TValue>(data, options, null, statusCode, contentType);

		public static IResult Json<TValue>(TValue? data, JsonTypeInfo<TValue> jsonTypeInfo, string? contentType = null, int? statusCode = null)
			=> TypedResults.Json(data, jsonTypeInfo, contentType, statusCode);

		public static IResult Bytes(byte[] contents, string? contentType = null, string? fileDownloadName = null) => TypedResults.Bytes(contents, contentType, fileDownloadName);
		public static IResult File(byte[] fileContents, string? contentType = null, string? fileDownloadName = null) => TypedResults.Bytes(fileContents, contentType, fileDownloadName);

		public static IResult Redirect(string url, bool permanent = false, bool preserveMethod = false) => TypedResults.Redirect(url, permanent, preserveMethod);
		public static IResult LocalRedirect(string localUrl, bool permanent = false, bool preserveMethod = false) => TypedResults.LocalRedirect(localUrl, permanent, preserveMethod);

		public static IResult Problem(string? detail = null, string? instance = null, int? statusCode = null, string? title = null, string? type = null, IDictionary<string, object?>? extensions = null)
			=> TypedResults.Problem(detail, instance, statusCode, title, type, extensions);

		public static IResult Problem(ProblemDetails problemDetails) => TypedResults.Problem(problemDetails);

		public static IResult ValidationProblem(IDictionary<string, string[]> errors, string? detail = null, string? instance = null, int? statusCode = null, string? title = null, string? type = null,
			IDictionary<string, object?>? extensions = null)
		{
			if (errors == null) throw new ArgumentNullException("errors");

			var problem = new HttpValidationProblemDetails(errors)
			{
				Detail = detail,
				Instance = instance,
				Type = type,
				Status = statusCode ?? 400,
				Title = title ?? "One or more validation errors occurred."
			};
			TypedResults.AddExtensions(problem, extensions);
			return new ProblemHttpResult(problem);
		}
	}

	/// <summary>The results of handlers, as what they are: for handlers that say which results they return.</summary>
	public static class TypedResults
	{
		public static EmptyHttpResult Empty => EmptyHttpResult.Instance;

		public static Ok Ok() => HttpResults.Ok.Instance;
		public static Ok<TValue> Ok<TValue>(TValue? value) => new Ok<TValue>(value);

		public static Created Created() => new Created((string?)null);
		public static Created Created(string? uri) => new Created(uri);
		public static Created Created(Uri? uri) => new Created(uri?.ToString());
		public static Created<TValue> Created<TValue>(string? uri, TValue? value) => new Created<TValue>(uri, value);
		public static Created<TValue> Created<TValue>(Uri? uri, TValue? value) => new Created<TValue>(uri?.ToString(), value);

		public static Accepted Accepted(string? uri) => new Accepted(uri);
		public static Accepted<TValue> Accepted<TValue>(string? uri, TValue? value) => new Accepted<TValue>(uri, value);

		public static NoContent NoContent() => HttpResults.NoContent.Instance;

		public static NotFound NotFound() => HttpResults.NotFound.Instance;
		public static NotFound<TValue> NotFound<TValue>(TValue? value) => new NotFound<TValue>(value);

		public static BadRequest BadRequest() => HttpResults.BadRequest.Instance;
		public static BadRequest<TValue> BadRequest<TValue>(TValue? error) => new BadRequest<TValue>(error);

		public static Conflict Conflict() => HttpResults.Conflict.Instance;
		public static Conflict<TValue> Conflict<TValue>(TValue? error) => new Conflict<TValue>(error);

		public static UnprocessableEntity UnprocessableEntity() => HttpResults.UnprocessableEntity.Instance;
		public static UnprocessableEntity<TValue> UnprocessableEntity<TValue>(TValue? error) => new UnprocessableEntity<TValue>(error);

		public static UnauthorizedHttpResult Unauthorized() => UnauthorizedHttpResult.Instance;

		public static ChallengeHttpResult Challenge(AuthenticationProperties? properties = null, IList<string>? authenticationSchemes = null) => new ChallengeHttpResult(properties, authenticationSchemes);
		public static ForbidHttpResult Forbid(AuthenticationProperties? properties = null, IList<string>? authenticationSchemes = null) => new ForbidHttpResult(properties, authenticationSchemes);

		public static StatusCodeHttpResult StatusCode(int statusCode) => new StatusCodeHttpResult(statusCode);

		/// <summary>
		/// A text. Like ASP.NET Core: a content type is sent as it is given (with the encoding added when one
		/// is given too); without one the text is "text/plain; charset=utf-8".
		/// </summary>
		public static ContentHttpResult Text(string? content, string? contentType = null, Encoding? contentEncoding = null, int? statusCode = null)
		{
			if (contentType != null && contentEncoding != null)
			{
				contentType = HttpJson.MediaType(contentType) + "; charset=" + contentEncoding.WebName;
			}
			return new ContentHttpResult(content, contentType, statusCode);
		}

		public static ContentHttpResult Content(string? content, string? contentType = null, Encoding? contentEncoding = null, int? statusCode = null)
			=> Text(content, contentType, contentEncoding, statusCode);

		public static JsonHttpResult<TValue> Json<TValue>(TValue? data, JsonSerializerOptions? options = null, string? contentType = null, int? statusCode = null)
			=> new JsonHttpResult<TValue>(data, options, null, statusCode, contentType);

		public static JsonHttpResult<TValue> Json<TValue>(TValue? data, JsonTypeInfo<TValue> jsonTypeInfo, string? contentType = null, int? statusCode = null)
		{
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			return new JsonHttpResult<TValue>(data, null, jsonTypeInfo, statusCode, contentType);
		}

		public static FileContentHttpResult Bytes(byte[] contents, string? contentType = null, string? fileDownloadName = null)
		{
			if (contents == null) throw new ArgumentNullException("contents");
			return new FileContentHttpResult(contents, contentType, fileDownloadName);
		}

		public static RedirectHttpResult Redirect(string url, bool permanent = false, bool preserveMethod = false)
		{
			if (string.IsNullOrEmpty(url)) throw new ArgumentException("The value cannot be null or empty.", "url");
			return new RedirectHttpResult(url, false, permanent, preserveMethod);
		}

		public static RedirectHttpResult LocalRedirect(string localUrl, bool permanent = false, bool preserveMethod = false)
		{
			if (string.IsNullOrEmpty(localUrl)) throw new ArgumentException("The value cannot be null or empty.", "localUrl");
			return new RedirectHttpResult(localUrl, true, permanent, preserveMethod);
		}

		internal static void AddExtensions(ProblemDetails problem, IDictionary<string, object?>? extensions)
		{
			if (extensions == null) return;
			foreach (KeyValuePair<string, object?> extension in extensions) problem.Extensions[extension.Key] = extension.Value;
		}

		public static ProblemHttpResult Problem(string? detail = null, string? instance = null, int? statusCode = null, string? title = null, string? type = null, IDictionary<string, object?>? extensions = null)
		{
			var problem = new ProblemDetails
			{
				Detail = detail,
				Instance = instance,
				Status = statusCode,
				Title = title,
				Type = type
			};
			AddExtensions(problem, extensions);
			return new ProblemHttpResult(problem);
		}

		public static ProblemHttpResult Problem(ProblemDetails problemDetails)
		{
			if (problemDetails == null) throw new ArgumentNullException("problemDetails");
			return new ProblemHttpResult(problemDetails);
		}
	}

	/// <summary>The errors of what a request sent, by the name of what is wrong.</summary>
	public class HttpValidationProblemDetails : ProblemDetails
	{
		public HttpValidationProblemDetails() : this(new Dictionary<string, string[]>(StringComparer.Ordinal))
		{
		}

		public HttpValidationProblemDetails(IDictionary<string, string[]> errors)
		{
			if (errors == null) throw new ArgumentNullException("errors");
			Errors = new Dictionary<string, string[]>(errors, StringComparer.Ordinal);
			Title = "One or more validation errors occurred.";
		}

		public IDictionary<string, string[]> Errors { get; }
	}

	/// <summary>The parameter is an object whose properties are the parameters. Deviation from ASP.NET Core: not supported (no reflection); handlers with it are refused when they are mapped.</summary>
	[AttributeUsage(AttributeTargets.Parameter)]
	public sealed class AsParametersAttribute : Attribute
	{
	}
}

namespace Microsoft.AspNetCore.Http.HttpResults
{
	public sealed class EmptyHttpResult : IResult
	{
		public static EmptyHttpResult Instance { get; } = new EmptyHttpResult();

		private EmptyHttpResult()
		{
		}

		public Task ExecuteAsync(HttpContext httpContext) => Task.CompletedTask;
	}

	public sealed class Ok : IResult, IStatusCodeHttpResult
	{
		internal static readonly Ok Instance = new Ok();

		internal Ok()
		{
		}

		public int StatusCode => 200;
		int? IStatusCodeHttpResult.StatusCode => 200;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 200);
	}

	public sealed class Ok<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal Ok(TValue? value)
		{
			Value = value;
		}

		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 200;
		int? IStatusCodeHttpResult.StatusCode => 200;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.WriteAsync(httpContext, 200, Value);
	}

	public sealed class Created : IResult, IStatusCodeHttpResult
	{
		internal Created(string? location)
		{
			Location = location;
		}

		public string? Location { get; }
		public int StatusCode => 201;
		int? IStatusCodeHttpResult.StatusCode => 201;

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (!string.IsNullOrEmpty(Location)) httpContext.Response.Headers["Location"] = Location;
			return ResultWriter.StatusAsync(httpContext, 201);
		}
	}

	public sealed class Created<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal Created(string? location, TValue? value)
		{
			Location = location;
			Value = value;
		}

		public string? Location { get; }
		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 201;
		int? IStatusCodeHttpResult.StatusCode => 201;

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (!string.IsNullOrEmpty(Location)) httpContext.Response.Headers["Location"] = Location;
			return ResultWriter.WriteAsync(httpContext, 201, Value);
		}
	}

	public sealed class Accepted : IResult, IStatusCodeHttpResult
	{
		internal Accepted(string? location)
		{
			Location = location;
		}

		public string? Location { get; }
		public int StatusCode => 202;
		int? IStatusCodeHttpResult.StatusCode => 202;

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (!string.IsNullOrEmpty(Location)) httpContext.Response.Headers["Location"] = Location;
			return ResultWriter.StatusAsync(httpContext, 202);
		}
	}

	public sealed class Accepted<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal Accepted(string? location, TValue? value)
		{
			Location = location;
			Value = value;
		}

		public string? Location { get; }
		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 202;
		int? IStatusCodeHttpResult.StatusCode => 202;

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (!string.IsNullOrEmpty(Location)) httpContext.Response.Headers["Location"] = Location;
			return ResultWriter.WriteAsync(httpContext, 202, Value);
		}
	}

	public sealed class NoContent : IResult, IStatusCodeHttpResult
	{
		internal static readonly NoContent Instance = new NoContent();

		internal NoContent()
		{
		}

		public int StatusCode => 204;
		int? IStatusCodeHttpResult.StatusCode => 204;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 204);
	}

	public sealed class NotFound : IResult, IStatusCodeHttpResult
	{
		internal static readonly NotFound Instance = new NotFound();

		internal NotFound()
		{
		}

		public int StatusCode => 404;
		int? IStatusCodeHttpResult.StatusCode => 404;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 404);
	}

	public sealed class NotFound<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal NotFound(TValue? value)
		{
			Value = value;
		}

		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 404;
		int? IStatusCodeHttpResult.StatusCode => 404;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.WriteAsync(httpContext, 404, Value);
	}

	public sealed class BadRequest : IResult, IStatusCodeHttpResult
	{
		internal static readonly BadRequest Instance = new BadRequest();

		internal BadRequest()
		{
		}

		public int StatusCode => 400;
		int? IStatusCodeHttpResult.StatusCode => 400;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 400);
	}

	public sealed class BadRequest<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal BadRequest(TValue? error)
		{
			Value = error;
		}

		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 400;
		int? IStatusCodeHttpResult.StatusCode => 400;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.WriteAsync(httpContext, 400, Value);
	}

	public sealed class Conflict : IResult, IStatusCodeHttpResult
	{
		internal static readonly Conflict Instance = new Conflict();

		internal Conflict()
		{
		}

		public int StatusCode => 409;
		int? IStatusCodeHttpResult.StatusCode => 409;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 409);
	}

	public sealed class Conflict<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal Conflict(TValue? error)
		{
			Value = error;
		}

		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 409;
		int? IStatusCodeHttpResult.StatusCode => 409;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.WriteAsync(httpContext, 409, Value);
	}

	public sealed class UnprocessableEntity : IResult, IStatusCodeHttpResult
	{
		internal static readonly UnprocessableEntity Instance = new UnprocessableEntity();

		internal UnprocessableEntity()
		{
		}

		public int StatusCode => 422;
		int? IStatusCodeHttpResult.StatusCode => 422;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 422);
	}

	public sealed class UnprocessableEntity<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal UnprocessableEntity(TValue? error)
		{
			Value = error;
		}

		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public int StatusCode => 422;
		int? IStatusCodeHttpResult.StatusCode => 422;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.WriteAsync(httpContext, 422, Value);
	}

	public sealed class UnauthorizedHttpResult : IResult, IStatusCodeHttpResult
	{
		internal static readonly UnauthorizedHttpResult Instance = new UnauthorizedHttpResult();

		internal UnauthorizedHttpResult()
		{
		}

		public int StatusCode => 401;
		int? IStatusCodeHttpResult.StatusCode => 401;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, 401);
	}

	public sealed class StatusCodeHttpResult : IResult, IStatusCodeHttpResult
	{
		internal StatusCodeHttpResult(int statusCode)
		{
			StatusCode = statusCode;
		}

		public int StatusCode { get; }
		int? IStatusCodeHttpResult.StatusCode => StatusCode;
		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.StatusAsync(httpContext, StatusCode);
	}

	public sealed class ChallengeHttpResult : IResult
	{
		internal ChallengeHttpResult(AuthenticationProperties? properties, IList<string>? authenticationSchemes)
		{
			Properties = properties;
			AuthenticationSchemes = authenticationSchemes == null ? new List<string>() : new List<string>(authenticationSchemes);
		}

		public IReadOnlyList<string> AuthenticationSchemes { get; }
		public AuthenticationProperties? Properties { get; }

		public async Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (AuthenticationSchemes.Count == 0)
			{
				await httpContext.ChallengeAsync(Properties).ConfigureAwait(false);
				return;
			}
			for (int i = 0; i != AuthenticationSchemes.Count; ++i) await httpContext.ChallengeAsync(AuthenticationSchemes[i], Properties).ConfigureAwait(false);
		}
	}

	public sealed class ForbidHttpResult : IResult
	{
		internal ForbidHttpResult(AuthenticationProperties? properties, IList<string>? authenticationSchemes)
		{
			Properties = properties;
			AuthenticationSchemes = authenticationSchemes == null ? new List<string>() : new List<string>(authenticationSchemes);
		}

		public IReadOnlyList<string> AuthenticationSchemes { get; }
		public AuthenticationProperties? Properties { get; }

		public async Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (AuthenticationSchemes.Count == 0)
			{
				await httpContext.ForbidAsync(Properties).ConfigureAwait(false);
				return;
			}
			for (int i = 0; i != AuthenticationSchemes.Count; ++i) await httpContext.ForbidAsync(AuthenticationSchemes[i], Properties).ConfigureAwait(false);
		}
	}

	public sealed class ContentHttpResult : IResult, IStatusCodeHttpResult
	{
		internal ContentHttpResult(string? content, string? contentType, int? statusCode)
		{
			ResponseContent = content;
			ContentType = contentType;
			StatusCode = statusCode;
		}

		public string? ResponseContent { get; }
		public string? ContentType { get; }
		public int? StatusCode { get; }

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");

			HttpResponse response = httpContext.Response;
			if (StatusCode != null) response.StatusCode = StatusCode.Value;

			// like ASP.NET Core: the type of the result, else the one the response has, else plain text
			string contentType = ContentType ?? response.ContentType ?? "text/plain; charset=utf-8";
			Encoding encoding = HttpJson.Charset(contentType) ?? Encoding.UTF8;
			response.ContentType = contentType;

			if (ResponseContent == null) return Task.CompletedTask;
			byte[] bytes = encoding.GetBytes(ResponseContent);
			return response.Body.WriteAsync(bytes, 0, bytes.Length);
		}
	}

	public sealed class JsonHttpResult<TValue> : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		private readonly JsonTypeInfo<TValue>? _typeInfo;

		internal JsonHttpResult(TValue? value, JsonSerializerOptions? options, JsonTypeInfo<TValue>? typeInfo, int? statusCode, string? contentType)
		{
			Value = value;
			JsonSerializerOptions = options;
			_typeInfo = typeInfo;
			StatusCode = statusCode;
			ContentType = contentType;
		}

		public TValue? Value { get; }
		object? IValueHttpResult.Value => Value;
		public JsonSerializerOptions? JsonSerializerOptions { get; }
		public string? ContentType { get; }
		public int? StatusCode { get; }

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");

			HttpResponse response = httpContext.Response;
			if (StatusCode != null) response.StatusCode = StatusCode.Value;

			byte[] json;
			if (_typeInfo != null)
			{
				json = JsonSerializer.SerializeToUtf8Bytes(Value!, _typeInfo);
			}
			else
			{
				JsonSerializerOptions options = JsonSerializerOptions ?? HttpJson.Options(httpContext);
				object? value = Value;
				json = value == null ? Encoding.UTF8.GetBytes("null") : JsonSerializer.SerializeToUtf8Bytes(value, options.GetTypeInfo(value.GetType()));
			}

			response.ContentType = ContentType ?? HttpJson.ContentType;
			return response.Body.WriteAsync(json, 0, json.Length);
		}
	}

	public sealed class FileContentHttpResult : IResult
	{
		internal FileContentHttpResult(byte[] contents, string? contentType, string? fileDownloadName)
		{
			FileContents = contents;
			ContentType = contentType ?? "application/octet-stream";
			FileDownloadName = fileDownloadName;
		}

		public ReadOnlyMemory<byte> FileContents { get; }
		public string ContentType { get; }
		public string? FileDownloadName { get; }

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");

			HttpResponse response = httpContext.Response;
			response.ContentType = ContentType;
			if (!string.IsNullOrEmpty(FileDownloadName))
			{
				response.Headers["Content-Disposition"] = "attachment; filename=\"" + FileDownloadName.Replace("\"", "") + "\"; filename*=UTF-8''" + Uri.EscapeDataString(FileDownloadName);
			}

			byte[] bytes = FileContents.ToArray();
			return response.Body.WriteAsync(bytes, 0, bytes.Length);
		}
	}

	public sealed class RedirectHttpResult : IResult
	{
		internal RedirectHttpResult(string url, bool acceptLocalUrlOnly, bool permanent, bool preserveMethod)
		{
			Url = url;
			AcceptLocalUrlOnly = acceptLocalUrlOnly;
			Permanent = permanent;
			PreserveMethod = preserveMethod;
		}

		public string Url { get; }
		public bool Permanent { get; }
		public bool PreserveMethod { get; }
		public bool AcceptLocalUrlOnly { get; }

		/// <summary>Whether an address is one of this application: "/path" (not "//host") or "~/path".</summary>
		private static bool IsLocal(string url)
		{
			if (url[0] == '/') return url.Length == 1 || (url[1] != '/' && url[1] != '\\');
			return url.Length > 1 && url[0] == '~' && url[1] == '/' && (url.Length == 2 || (url[2] != '/' && url[2] != '\\'));
		}

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (httpContext == null) throw new ArgumentNullException("httpContext");
			if (AcceptLocalUrlOnly && !IsLocal(Url)) throw new InvalidOperationException("The supplied URL is not local. A URL with an absolute path is considered local if it does not have a host/authority part.");

			HttpResponse response = httpContext.Response;
			string url = Url.Length > 1 && Url[0] == '~' && Url[1] == '/' ? Url.Substring(1) : Url;
			if (PreserveMethod) response.StatusCode = Permanent ? 308 : 307;
			else response.StatusCode = Permanent ? 301 : 302;
			response.Headers["Location"] = url;
			return Task.CompletedTask;
		}
	}

	public sealed class ProblemHttpResult : IResult, IStatusCodeHttpResult, IValueHttpResult
	{
		internal ProblemHttpResult(ProblemDetails problemDetails)
		{
			ProblemDetails = problemDetails;
			ResultWriter.ApplyDefaults(problemDetails, null);
		}

		public ProblemDetails ProblemDetails { get; }
		object? IValueHttpResult.Value => ProblemDetails;
		public string ContentType => "application/problem+json";
		public int StatusCode => ProblemDetails.Status ?? 500;
		int? IStatusCodeHttpResult.StatusCode => StatusCode;

		public Task ExecuteAsync(HttpContext httpContext) => ResultWriter.WriteProblemAsync(httpContext, ProblemDetails);
	}

	/// <summary>One of two results: what a handler returns that says which results it has.</summary>
	public sealed class Results<TResult1, TResult2> : IResult
		where TResult1 : IResult
		where TResult2 : IResult
	{
		private Results(IResult activeResult)
		{
			Result = activeResult;
		}

		public IResult Result { get; }

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (Result == null) throw new InvalidOperationException("The IResult assigned to the Results<> type must not be null.");
			return Result.ExecuteAsync(httpContext);
		}

		public static implicit operator Results<TResult1, TResult2>(TResult1 result) => new Results<TResult1, TResult2>(result);
		public static implicit operator Results<TResult1, TResult2>(TResult2 result) => new Results<TResult1, TResult2>(result);
	}

	/// <summary>One of three results.</summary>
	public sealed class Results<TResult1, TResult2, TResult3> : IResult
		where TResult1 : IResult
		where TResult2 : IResult
		where TResult3 : IResult
	{
		private Results(IResult activeResult)
		{
			Result = activeResult;
		}

		public IResult Result { get; }

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (Result == null) throw new InvalidOperationException("The IResult assigned to the Results<> type must not be null.");
			return Result.ExecuteAsync(httpContext);
		}

		public static implicit operator Results<TResult1, TResult2, TResult3>(TResult1 result) => new Results<TResult1, TResult2, TResult3>(result);
		public static implicit operator Results<TResult1, TResult2, TResult3>(TResult2 result) => new Results<TResult1, TResult2, TResult3>(result);
		public static implicit operator Results<TResult1, TResult2, TResult3>(TResult3 result) => new Results<TResult1, TResult2, TResult3>(result);
	}

	/// <summary>One of four results.</summary>
	public sealed class Results<TResult1, TResult2, TResult3, TResult4> : IResult
		where TResult1 : IResult
		where TResult2 : IResult
		where TResult3 : IResult
		where TResult4 : IResult
	{
		private Results(IResult activeResult)
		{
			Result = activeResult;
		}

		public IResult Result { get; }

		public Task ExecuteAsync(HttpContext httpContext)
		{
			if (Result == null) throw new InvalidOperationException("The IResult assigned to the Results<> type must not be null.");
			return Result.ExecuteAsync(httpContext);
		}

		public static implicit operator Results<TResult1, TResult2, TResult3, TResult4>(TResult1 result) => new Results<TResult1, TResult2, TResult3, TResult4>(result);
		public static implicit operator Results<TResult1, TResult2, TResult3, TResult4>(TResult2 result) => new Results<TResult1, TResult2, TResult3, TResult4>(result);
		public static implicit operator Results<TResult1, TResult2, TResult3, TResult4>(TResult3 result) => new Results<TResult1, TResult2, TResult3, TResult4>(result);
		public static implicit operator Results<TResult1, TResult2, TResult3, TResult4>(TResult4 result) => new Results<TResult1, TResult2, TResult3, TResult4>(result);
	}
}

namespace Microsoft.AspNetCore.Mvc
{
	/// <summary>What went wrong, the way RFC 9457 says to tell it: as JSON of the type "application/problem+json".</summary>
	public class ProblemDetails
	{
		public string? Type { get; set; }
		public string? Title { get; set; }
		public int? Status { get; set; }
		public string? Detail { get; set; }
		public string? Instance { get; set; }

		/// <summary>More to tell: written after the other values, with these names.</summary>
		public IDictionary<string, object?> Extensions { get; set; } = new Dictionary<string, object?>(StringComparer.Ordinal);
	}

	/// <summary>The parameter of a handler is a part of the route.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
	public class FromRouteAttribute : Attribute
	{
		/// <summary>The name of the part; the name of the parameter when not set.</summary>
		public string? Name { get; set; }
	}

	/// <summary>The parameter of a handler is a value of the query.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
	public class FromQueryAttribute : Attribute
	{
		public string? Name { get; set; }
	}

	/// <summary>The parameter of a handler is a header of the request.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
	public class FromHeaderAttribute : Attribute
	{
		public string? Name { get; set; }
	}

	/// <summary>The parameter of a handler is the JSON of the body of the request.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
	public class FromBodyAttribute : Attribute
	{
		/// <summary>Whether a request without a body is fine (the parameter is null then); by default it is when the parameter can be null.</summary>
		public ModelBinding.EmptyBodyBehavior EmptyBodyBehavior { get; set; }
	}

	/// <summary>The parameter of a handler is a service.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
	public class FromServicesAttribute : Attribute
	{
	}

	/// <summary>The parameter of a handler is a value of a form. Deviation from ASP.NET Core: not supported; handlers with it are refused when they are mapped.</summary>
	[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
	public class FromFormAttribute : Attribute
	{
		public string? Name { get; set; }
	}
}

namespace Microsoft.AspNetCore.Mvc.ModelBinding
{
	/// <summary>What a request without a body is for a parameter that is the body.</summary>
	public enum EmptyBodyBehavior
	{
		/// <summary>Fine when the parameter can be null.</summary>
		Default,

		/// <summary>Fine: the parameter is null.</summary>
		Allow,

		/// <summary>An error: the request is answered with status 400.</summary>
		Disallow
	}
}
