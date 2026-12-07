using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using JwtRegisteredClaimNames = System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames;

// An ASP.NET Core Minimal API server with JWT bearer security (JWS, HMAC SHA-256) and the client that talks to
// it, in one program: the server listens on a port of the loopback address that the system picks, the client
// logs in, gets a token and calls the endpoints with and without it.
//
// It covers the builder (services with constructor injection, JSON options, authentication, authorization
// policies), middleware, route patterns with constraints, groups, binding of handler parameters (route, query,
// header, body, services, the user, the context), the results, endpoint filters, and the token handlers.
//
// Nothing that differs from run to run is printed: no port numbers, no times, no tokens made at run time.

public record LoginRequest(string User, string Password);
public record LoginResponse(string Token, string TokenType, int ExpiresIn);
public record Todo(int Id, string Title, bool Done, string Owner);
public record NewTodo(string Title, bool Done = false);
public record Profile(string Name, string Id, string[] Roles, bool IsAdmin, string AuthenticationType);
public record Summary(int Total, int Done, List<string> Titles);
public record Health(string Status, int Checks);
public record ErrorMessage(string Error);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(LoginResponse))]
[JsonSerializable(typeof(Todo))]
[JsonSerializable(typeof(List<Todo>))]
[JsonSerializable(typeof(NewTodo))]
[JsonSerializable(typeof(Profile))]
[JsonSerializable(typeof(Summary))]
[JsonSerializable(typeof(Health))]
[JsonSerializable(typeof(ErrorMessage))]
internal partial class ApiJsonContext : JsonSerializerContext
{
}

/// <summary>What tokens are made with and checked against.</summary>
public sealed class JwtSettings
{
	public string Issuer = "https://il2x.example";
	public string Audience = "minimal-api";
	public byte[] Key = Encoding.UTF8.GetBytes("IL2X minimal API signing key: 0123456789 abcdefghij");
	public int Minutes = 30;

	public SymmetricSecurityKey SecurityKey => new SymmetricSecurityKey(Key);
}

/// <summary>Makes the tokens of the users that log in. Gets its settings from the services.</summary>
public sealed class TokenService
{
	private readonly JwtSettings _settings;

	public TokenService(JwtSettings settings)
	{
		_settings = settings;
	}

	public int Lifetime => _settings.Minutes * 60;

	public string Create(string user, string[] roles)
	{
		var claims = new List<Claim>
		{
			new Claim(JwtRegisteredClaimNames.Sub, "id-" + user),
			new Claim(JwtRegisteredClaimNames.UniqueName, user)
		};
		foreach (string role in roles) claims.Add(new Claim("role", role));

		DateTime now = DateTime.UtcNow;
		var credentials = new SigningCredentials(_settings.SecurityKey, SecurityAlgorithms.HmacSha256);
		var token = new JwtSecurityToken(_settings.Issuer, _settings.Audience, claims, now, now.AddMinutes(_settings.Minutes), credentials);
		return new JwtSecurityTokenHandler().WriteToken(token);
	}
}

/// <summary>The data of the server: one object for all requests.</summary>
public sealed class TodoStore
{
	private readonly object _lock = new object();
	private readonly List<Todo> _todos = new List<Todo>();
	private int _nextId = 1;

	public TodoStore()
	{
		Add("Buy milk", true, "system");
		Add("Write the compiler", false, "system");
		Add("Milk the compiler", false, "system");
	}

	public Todo Add(string title, bool done, string owner)
	{
		lock (_lock)
		{
			var todo = new Todo(_nextId++, title, done, owner);
			_todos.Add(todo);
			return todo;
		}
	}

	public List<Todo> List(bool? done)
	{
		lock (_lock)
		{
			var result = new List<Todo>();
			foreach (Todo todo in _todos)
			{
				if (done == null || todo.Done == done.Value) result.Add(todo);
			}
			return result;
		}
	}

	public Todo? Find(int id)
	{
		lock (_lock)
		{
			foreach (Todo todo in _todos)
			{
				if (todo.Id == id) return todo;
			}
			return null;
		}
	}

	public Todo? Replace(int id, string title, bool done)
	{
		lock (_lock)
		{
			for (int i = 0; i != _todos.Count; ++i)
			{
				if (_todos[i].Id != id) continue;
				_todos[i] = _todos[i] with { Title = title, Done = done };
				return _todos[i];
			}
			return null;
		}
	}

	public bool Remove(int id)
	{
		lock (_lock)
		{
			for (int i = 0; i != _todos.Count; ++i)
			{
				if (_todos[i].Id != id) continue;
				_todos.RemoveAt(i);
				return true;
			}
			return false;
		}
	}
}

internal static class Program
{
	private static readonly JwtSettings s_settings = new JwtSettings();
	private static string s_base = "";

	private static int Main()
	{
		try
		{
			RunAsync().GetAwaiter().GetResult();
			Tokens().GetAwaiter().GetResult();
		}
		catch (Exception e)
		{
			Console.WriteLine("FAILED: " + e);
			return 1;
		}
		return 0;
	}

	private static int FreePort()
	{
		var probe = new TcpListener(IPAddress.Loopback, 0);
		probe.Start();
		int port = ((IPEndPoint)probe.LocalEndpoint).Port;
		probe.Stop();
		return port;
	}

	// ---- the server ----

	private static WebApplication CreateServer()
	{
		var builder = WebApplication.CreateSlimBuilder();
		builder.Logging.ClearProviders();

		builder.Services.AddSingleton(s_settings);
		builder.Services.AddSingleton<TodoStore>();
		builder.Services.AddSingleton<TokenService>();
		builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default));

		builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
		{
			options.TokenValidationParameters = ValidationParameters();
		});
		builder.Services.AddAuthorizationBuilder().AddPolicy("admin", policy => policy.RequireRole("admin"));

		var app = builder.Build();
		app.Urls.Add(s_base);

		// middleware: runs around every request
		app.Use(async (context, next) =>
		{
			context.Response.Headers["X-Served-By"] = "minimal-api";
			await next(context);
		});
		app.UseAuthentication();
		app.UseAuthorization();

		app.MapGet("/", () => "Hello from a Minimal API!");
		app.MapGet("/health", () => Results.Ok(new Health("ok", 3)));

		app.MapPost("/login", (LoginRequest request, TokenService tokens) =>
		{
			string[]? roles = null;
			if (request.User == "alice" && request.Password == "wonderland") roles = new[] { "user" };
			if (request.User == "bob" && request.Password == "builder") roles = new[] { "user", "admin" };
			if (roles == null) return Results.Unauthorized();
			return Results.Ok(new LoginResponse(tokens.Create(request.User, roles), "Bearer", tokens.Lifetime));
		});

		app.MapGet("/me", (ClaimsPrincipal user) =>
		{
			var roles = new List<string>();
			foreach (Claim claim in user.FindAll(ClaimTypes.Role)) roles.Add(claim.Value);
			return new Profile(user.Identity!.Name!, user.FindFirst(ClaimTypes.NameIdentifier)!.Value, roles.ToArray(), user.IsInRole("admin"), user.Identity.AuthenticationType!);
		}).RequireAuthorization();

		// a group: a prefix and a requirement for all of its endpoints
		var todos = app.MapGroup("/todos").RequireAuthorization();
		todos.MapGet("/", (TodoStore store, bool? done) => store.List(done));
		todos.MapGet("/{id:int}", (int id, TodoStore store) => store.Find(id) is { } todo ? Results.Ok(todo) : Results.NotFound(new ErrorMessage("no todo " + id)));
		todos.MapPost("/", (NewTodo body, TodoStore store, ClaimsPrincipal user) =>
		{
			Todo todo = store.Add(body.Title, body.Done, user.Identity!.Name!);
			return Results.Created("/todos/" + todo.Id, todo);
		}).AddEndpointFilter(async (context, next) =>
		{
			var body = context.GetArgument<NewTodo>(0);
			if (string.IsNullOrWhiteSpace(body.Title)) return Results.BadRequest(new ErrorMessage("a title is required"));
			return await next(context);
		});
		todos.MapPut("/{id:int}", (int id, NewTodo body, TodoStore store) => store.Replace(id, body.Title, body.Done) is { } todo ? Results.Ok(todo) : Results.NotFound());
		todos.MapDelete("/{id:int}", (int id, TodoStore store) => store.Remove(id) ? Results.NoContent() : Results.NotFound()).RequireAuthorization("admin");

		// query values, one with a default
		app.MapGet("/search", (string q, TodoStore store, int limit = 10) =>
		{
			var titles = new List<string>();
			int done = 0;
			foreach (Todo todo in store.List(null))
			{
				if (!todo.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || titles.Count == limit) continue;
				titles.Add(todo.Title);
				if (todo.Done) ++done;
			}
			return new Summary(titles.Count, done, titles);
		});

		// the context, the rest of the path and a header
		app.MapGet("/echo/{*rest}", (HttpContext context, string rest, [FromHeader(Name = "X-Agent")] string? agent) =>
			context.Request.Method + " " + context.Request.Path + " rest=" + rest + " q=" + context.Request.Query["q"] + " agent=" + (agent ?? "none")
				+ " query=" + context.Request.QueryString);

		// results with their types, an optional part and a constraint
		app.MapGet("/typed/{id:int:min(1)}/{kind?}", Results<Ok<Todo>, NotFound, BadRequest<ErrorMessage>> (int id, string? kind, TodoStore store) =>
		{
			if (kind != null && kind != "full") return TypedResults.BadRequest(new ErrorMessage("unknown kind " + kind));
			return store.Find(id) is { } todo ? TypedResults.Ok(todo) : TypedResults.NotFound();
		});

		// handlers that are asynchronous
		app.MapGet("/slow", async (TodoStore store) =>
		{
			await Task.Delay(20);
			List<Todo> all = store.List(null);
			return new Summary(all.Count, store.List(true).Count, new List<string>());
		});
		app.MapGet("/number/{value:long}", async (long value) =>
		{
			await Task.Yield();
			return value * 2;
		});

		// a handler of the context alone
		app.MapGet("/raw", async context =>
		{
			context.Response.StatusCode = StatusCodes.Status202Accepted;
			context.Response.ContentType = "text/plain";
			await context.Response.WriteAsync("raw ");
			await context.Response.WriteAsync(context.Request.Headers.ContainsKey("X-Agent") ? "with agent" : "without agent");
		});
		app.MapGet("/json", async context =>
		{
			await context.Response.WriteAsJsonAsync(new Health("written", 1), ApiJsonContext.Default.Health);
		});
		app.MapPost("/upper", async (HttpRequest request) =>
		{
			NewTodo? body = await request.ReadFromJsonAsync(ApiJsonContext.Default.NewTodo);
			return Results.Text(body!.Title.ToUpperInvariant(), "text/plain", Encoding.UTF8, 201);
		});

		app.MapGet("/boom", string () => throw new InvalidOperationException("the handler failed"));
		app.MapGet("/redirect", () => Results.Redirect("/health"));
		app.MapGet("/problem", () => Results.Problem("It did not work.", statusCode: 409, title: "Conflict of interests"));
		app.MapGet("/admin", () => "for admins").RequireAuthorization(policy => policy.RequireClaim("role", "admin").RequireUserName("bob"));
		return app;
	}

	private static TokenValidationParameters ValidationParameters()
	{
		return new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidIssuer = s_settings.Issuer,
			ValidateAudience = true,
			ValidAudience = s_settings.Audience,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = s_settings.SecurityKey,
			ValidateLifetime = true,
			ClockSkew = TimeSpan.FromSeconds(30)
		};
	}

	// ---- the client ----

	private static async Task Show(string what, HttpResponseMessage response)
	{
		var line = new StringBuilder();
		line.Append(what).Append(" -> ").Append((int)response.StatusCode).Append(' ').Append(response.StatusCode);
		if (response.Content.Headers.ContentType is { } type) line.Append(" [").Append(type).Append(']');
		foreach (string name in new[] { "WWW-Authenticate", "Location" })
		{
			if (response.Headers.TryGetValues(name, out IEnumerable<string>? values)) line.Append(" {").Append(name).Append(": ").Append(string.Join(", ", values)).Append('}');
		}
		if (response.Content.Headers.TryGetValues("Allow", out IEnumerable<string>? allowed)) line.Append(" {Allow: ").Append(string.Join(", ", allowed)).Append('}');
		if (!response.Headers.Contains("X-Served-By")) line.Append(" {no X-Served-By}");

		string body = await response.Content.ReadAsStringAsync();
		if (body.Length != 0) line.Append(" | ").Append(body);
		Console.WriteLine(line.ToString());
		response.Dispose();
	}

	private static HttpRequestMessage Request(HttpMethod method, string path, string? token, HttpContent? content = null)
	{
		var request = new HttpRequestMessage(method, s_base + path);
		if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		request.Content = content;
		return request;
	}

	private static async Task Call(HttpClient client, string method, string path, string? token = null, HttpContent? content = null, string? label = null)
	{
		using HttpRequestMessage request = Request(new HttpMethod(method), path, token, content);
		await Show(method + " " + (label ?? path), await client.SendAsync(request));
	}

	private static StringContent Json(string text) => new StringContent(text, Encoding.UTF8, "application/json");

	private static async Task<string> Login(HttpClient client, string user, string password)
	{
		using HttpResponseMessage response = await client.PostAsJsonAsync(s_base + "/login", new LoginRequest(user, password), ApiJsonContext.Default.LoginRequest);
		response.EnsureSuccessStatusCode();
		LoginResponse? login = await response.Content.ReadFromJsonAsync(ApiJsonContext.Default.LoginResponse);
		Console.WriteLine("login " + user + " -> " + (int)response.StatusCode + " " + login!.TokenType + " " + login.ExpiresIn + " [" + response.Content.Headers.ContentType + "]");
		return login.Token;
	}

	/// <summary>The parts of a token the server made: everything but the times.</summary>
	private static void Inspect(string token)
	{
		string[] parts = token.Split('.');
		Console.WriteLine("parts: " + parts.Length + ", header: " + Encoding.UTF8.GetString(Base64Url.DecodeFromChars(parts[0])));

		using JsonDocument payload = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
		JsonElement root = payload.RootElement;
		var names = new List<string>();
		foreach (JsonProperty property in root.EnumerateObject()) names.Add(property.Name);
		Console.WriteLine("claims: " + string.Join(",", names));
		Console.WriteLine("sub=" + root.GetProperty("sub").GetString() + " unique_name=" + root.GetProperty("unique_name").GetString() + " role=" + root.GetProperty("role").GetRawText()
			+ " iss=" + root.GetProperty("iss").GetString() + " aud=" + root.GetProperty("aud").GetString()
			+ " lifetime=" + (root.GetProperty("exp").GetInt64() - root.GetProperty("nbf").GetInt64()));

		// the signature is the HMAC of the first two parts
		byte[] expected = HMACSHA256.HashData(s_settings.Key, Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]));
		Console.WriteLine("signature: " + CryptographicOperations.FixedTimeEquals(expected, Base64Url.DecodeFromChars(parts[2])));
	}

	private static string FixedToken(string user, DateTime notBefore, DateTime expires, string? audience = null, byte[]? key = null, string algorithm = SecurityAlgorithms.HmacSha256)
	{
		var claims = new[] { new Claim("sub", "id-" + user), new Claim("unique_name", user), new Claim("role", "user") };
		var credentials = new SigningCredentials(new SymmetricSecurityKey(key ?? s_settings.Key), algorithm);
		return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(s_settings.Issuer, audience ?? s_settings.Audience, claims, notBefore, expires, credentials));
	}

	private static async Task RunAsync()
	{
		s_base = "http://127.0.0.1:" + FreePort();
		WebApplication app = CreateServer();
		await app.StartAsync();
		Console.WriteLine("started, urls: " + app.Urls.Count + ", environment: " + app.Environment.EnvironmentName);

		using var client = new HttpClient();

		Console.WriteLine("-- anonymous");
		await Call(client, "GET", "/");
		await Call(client, "GET", "/health");
		await Call(client, "GET", "/nothing");
		await Call(client, "GET", "/todos");
		await Call(client, "GET", "/me");
		await Call(client, "POST", "/login", null, Json("{\"user\":\"alice\",\"password\":\"wrong\"}"));
		await Call(client, "POST", "/login", null, Json("{\"user\":"), "/login (broken JSON)");
		await Call(client, "POST", "/login", null, new StringContent("user=alice", Encoding.UTF8, "text/plain"), "/login (text)");
		await Call(client, "POST", "/login", null, null, "/login (no body)");
		await Call(client, "GET", "/login");

		Console.WriteLine("-- tokens");
		string alice = await Login(client, "alice", "wonderland");
		Inspect(alice);
		string bob = await Login(client, "bob", "builder");
		Inspect(bob);

		Console.WriteLine("-- alice");
		await Call(client, "GET", "/me", alice);
		await Call(client, "GET", "/todos", alice);
		await Call(client, "GET", "/todos/?done=true", alice);
		await Call(client, "GET", "/todos?done=maybe", alice);
		await Call(client, "GET", "/todos/2", alice);
		await Call(client, "GET", "/todos/99", alice);
		await Call(client, "GET", "/todos/two", alice);
		await Call(client, "POST", "/todos", alice, Json("{\"title\":\"Test the server\"}"));
		await Call(client, "POST", "/todos", alice, Json("{\"title\":\"  \",\"done\":true}"));
		await Call(client, "POST", "/todos", alice, Json("{\"done\":true}"));
		await Call(client, "PUT", "/todos/4", alice, Json("{\"title\":\"Test the server twice\",\"done\":true}"));
		await Call(client, "PUT", "/todos/40", alice, Json("{\"title\":\"x\"}"));
		await Call(client, "PATCH", "/todos/4", alice, Json("{}"));
		await Call(client, "DELETE", "/todos/1", alice);
		await Call(client, "GET", "/admin", alice);

		Console.WriteLine("-- bob");
		await Call(client, "GET", "/me", bob);
		await Call(client, "DELETE", "/todos/1", bob);
		await Call(client, "DELETE", "/todos/1", bob);
		await Call(client, "GET", "/todos", bob);
		await Call(client, "GET", "/admin", bob);

		Console.WriteLine("-- tokens that are refused");
		var future = new DateTime(2100, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		var past = new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
		await Call(client, "GET", "/me", FixedToken("carol", past, future), null, "/me (fixed token)");
		await Call(client, "GET", "/me", alice.Substring(0, alice.Length - 4) + "AAAA", null, "/me (other signature)");
		string[] parts = alice.Split('.');
		string forged = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(Base64Url.DecodeFromChars(parts[1])).Replace("alice", "admin")));
		await Call(client, "GET", "/me", parts[0] + "." + forged + "." + parts[2], null, "/me (forged payload)");
		await Call(client, "GET", "/me", "not-a-token", null, "/me (no token)");
		await Call(client, "GET", "/me", FixedToken("carol", past, past.AddHours(1)), null, "/me (expired)");
		await Call(client, "GET", "/me", FixedToken("carol", future, future.AddHours(1)), null, "/me (not yet valid)");
		await Call(client, "GET", "/me", FixedToken("carol", past, future, "another-api"), null, "/me (other audience)");
		await Call(client, "GET", "/me", FixedToken("carol", past, future, null, Encoding.UTF8.GetBytes("another key, as long as the one of the server is")), null, "/me (other key)");
		await Call(client, "GET", "/me", FixedToken("carol", past, future, null, null, SecurityAlgorithms.HmacSha384), null, "/me (HS384)");
		using (HttpRequestMessage basic = Request(HttpMethod.Get, "/me", null))
		{
			basic.Headers.Authorization = new AuthenticationHeaderValue("Basic", "YWxpY2U6d29uZGVybGFuZA==");
			await Show("GET /me (basic)", await client.SendAsync(basic));
		}

		Console.WriteLine("-- binding and results");
		await Call(client, "GET", "/search?q=milk");
		await Call(client, "GET", "/search?q=MILK&limit=1");
		await Call(client, "GET", "/search?limit=1");
		await Call(client, "GET", "/search?q=milk&limit=many");
		using (HttpRequestMessage echo = Request(HttpMethod.Get, "/echo/a/b%20c/d?q=1&q=2&r=x%26y", null))
		{
			echo.Headers.Add("X-Agent", "il2x-test");
			await Show("GET /echo", await client.SendAsync(echo));
		}
		await Call(client, "GET", "/echo/");
		await Call(client, "GET", "/typed/2");
		await Call(client, "GET", "/typed/2/full");
		await Call(client, "GET", "/typed/2/short");
		await Call(client, "GET", "/typed/77");
		await Call(client, "GET", "/typed/0");
		await Call(client, "GET", "/slow");
		await Call(client, "GET", "/number/21000000000");
		await Call(client, "GET", "/raw");
		await Call(client, "GET", "/json");
		await Call(client, "POST", "/upper", null, Json("{\"title\":\"shout\"}"));
		await Call(client, "GET", "/boom");
		await Call(client, "GET", "/problem");
		await Call(client, "HEAD", "/health");

		using (var handler = new HttpClientHandler { AllowAutoRedirect = false })
		using (var direct = new HttpClient(handler))
		{
			await Call(direct, "GET", "/redirect");
		}

		List<Todo>? list = await client.GetFromJsonAsync(s_base + "/todos-of-nobody", ApiJsonContext.Default.ListTodo).ContinueWith(task => task.IsFaulted ? null : task.Result);
		Console.WriteLine("GetFromJsonAsync of a missing page: " + (list == null ? "failed" : "ok"));
		using (var request = Request(HttpMethod.Get, "/todos", bob))
		using (HttpResponseMessage response = await client.SendAsync(request))
		{
			list = await response.Content.ReadFromJsonAsync(ApiJsonContext.Default.ListTodo);
			Console.WriteLine("todos read as objects: " + list!.Count + ", last: " + list[list.Count - 1]);
		}

		await app.StopAsync();
		Console.WriteLine("stopped");
		try
		{
			await client.GetAsync(s_base + "/");
			Console.WriteLine("still answering");
		}
		catch (HttpRequestException)
		{
			Console.WriteLine("no longer answering");
		}
		await app.DisposeAsync();
	}

	// ---- the token handlers on their own ----

	private static void Refused(string what, JwtSecurityTokenHandler handler, string token, TokenValidationParameters parameters)
	{
		try
		{
			handler.ValidateToken(token, parameters, out _);
			Console.WriteLine(what + ": accepted");
		}
		catch (Exception e)
		{
			Console.WriteLine(what + ": " + e.GetType().Name);
		}
	}

	private static async Task Tokens()
	{
		Console.WriteLine("-- token handlers");
		var notBefore = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		var expires = new DateTime(2100, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		var credentials = new SigningCredentials(s_settings.SecurityKey, SecurityAlgorithms.HmacSha256);

		// a token with fixed times is the same text every time
		var claims = new[]
		{
			new Claim("sub", "id-dave"), new Claim("unique_name", "dave"), new Claim("role", "user"), new Claim("role", "admin"),
			new Claim("level", "7", ClaimValueTypes.Integer32), new Claim("active", "true", ClaimValueTypes.Boolean), new Claim("note", "quote \" and <tag> caf\u00E9")
		};
		var handler = new JwtSecurityTokenHandler();
		var token = new JwtSecurityToken(s_settings.Issuer, s_settings.Audience, claims, notBefore, expires, credentials);
		string text = handler.WriteToken(token);
		Console.WriteLine(text);
		Console.WriteLine(token.Header.Alg + " " + token.Header.Typ + " " + token.Issuer + " " + string.Join("+", token.Audiences) + " " + token.Subject
			+ " " + token.ValidFrom.Ticks + " " + token.ValidTo.Ticks + " " + token.SignatureAlgorithm);

		JwtSecurityToken read = handler.ReadJwtToken(text);
		var shown = new List<string>();
		foreach (Claim claim in read.Claims) shown.Add(claim.Type + "=" + claim.Value + (claim.ValueType == ClaimValueTypes.String ? "" : "(" + claim.ValueType.Substring(claim.ValueType.LastIndexOf('#') + 1) + ")"));
		Console.WriteLine(string.Join(" ", shown));
		Console.WriteLine(read.Payload.Expiration + " " + read.Payload.NotBefore + " " + read.RawSignature.Length + " " + (read.RawData == text) + " " + handler.CanReadToken(text) + " " + handler.CanReadToken("a.b"));

		TokenValidationParameters parameters = ValidationParameters();
		ClaimsPrincipal principal = handler.ValidateToken(text, parameters, out SecurityToken validated);
		Console.WriteLine(principal.Identity!.Name + " " + principal.Identity.IsAuthenticated + " " + principal.Identity.AuthenticationType + " " + principal.IsInRole("admin") + " " + principal.IsInRole("root")
			+ " " + principal.FindFirst(ClaimTypes.NameIdentifier)!.Value + " " + principal.HasClaim("level", "7") + " " + (validated is JwtSecurityToken) + " " + validated.Issuer + " " + validated.ValidTo.Year);

		Refused("valid", handler, text, parameters);
		Refused("changed", handler, text.Replace(".eyJ", ".eyK"), parameters);
		Refused("two parts", handler, text.Substring(0, text.LastIndexOf('.')), parameters);
		Refused("expired", handler, FixedToken("erin", notBefore, notBefore.AddDays(1)), parameters);
		Refused("not yet valid", handler, FixedToken("erin", expires, expires.AddDays(1)), parameters);
		Refused("audience", handler, FixedToken("erin", notBefore, expires, "nobody"), parameters);
		parameters.ValidIssuer = "https://elsewhere.example";
		Refused("issuer", handler, text, parameters);
		parameters.ValidateIssuer = false;
		parameters.ValidAudiences = new[] { "one", s_settings.Audience };
		parameters.ValidAudience = null;
		Refused("no issuer check, more audiences", handler, text, parameters);
		parameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a key the token was not signed with, 0123456789"));
		Refused("other key", handler, text, parameters);

		try
		{
			handler.WriteToken(new JwtSecurityToken("i", "a", claims, notBefore, expires, new SigningCredentials(new SymmetricSecurityKey(new byte[16]), SecurityAlgorithms.HmacSha256)));
			Console.WriteLine("short key: accepted");
		}
		catch (Exception e)
		{
			Console.WriteLine("short key: " + e.GetType().Name);
		}

		// the other handler makes tokens of descriptions; HMAC SHA-512 takes a key of 64 bytes
		var longKey = new SymmetricSecurityKey(SHA512.HashData(s_settings.Key));
		var descriptor = new SecurityTokenDescriptor
		{
			Issuer = s_settings.Issuer,
			Audience = s_settings.Audience,
			Subject = new ClaimsIdentity(new[] { new Claim("sub", "id-frank"), new Claim(ClaimTypes.Name, "frank") }),
			Claims = new Dictionary<string, object> { ["role"] = "user", ["level"] = 3 },
			NotBefore = notBefore,
			IssuedAt = notBefore,
			Expires = expires,
			SigningCredentials = new SigningCredentials(longKey, SecurityAlgorithms.HmacSha512)
		};
		var webHandler = new JsonWebTokenHandler();
		string webText = webHandler.CreateToken(descriptor);
		Console.WriteLine(webText);

		JsonWebToken webToken = webHandler.ReadJsonWebToken(webText);
		Console.WriteLine(webToken.Alg + " " + webToken.Typ + " " + webToken.Issuer + " " + string.Join("+", webToken.Audiences) + " " + webToken.Subject + " " + webToken.ValidTo.Year
			+ " " + webToken.GetClaim("role").Value + " " + webToken.TryGetClaim("nothing", out _) + " " + webToken.GetPayloadValue<int>("level"));

		parameters = ValidationParameters();
		parameters.IssuerSigningKeys = new[] { longKey };
		TokenValidationResult result = await webHandler.ValidateTokenAsync(webText, parameters);
		Console.WriteLine(result.IsValid + " " + result.ClaimsIdentity.IsAuthenticated + " " + result.Claims["sub"] + " " + result.Claims["level"] + " " + (result.SecurityToken is JsonWebToken));
		result = await webHandler.ValidateTokenAsync(webText + "x", parameters);
		Console.WriteLine(result.IsValid + " " + result.Exception.GetType().Name);
		result = await webHandler.ValidateTokenAsync("garbage", parameters);
		Console.WriteLine(result.IsValid + " " + result.Exception.GetType().Name);

		// a token of the first handler read by the second and the other way around
		result = await webHandler.ValidateTokenAsync(text, parameters);
		Console.WriteLine(result.IsValid + " " + result.Claims["unique_name"]);
		principal = handler.ValidateToken(webText, parameters, out _);
		Console.WriteLine(principal.FindFirst(ClaimTypes.NameIdentifier)!.Value + " " + principal.IsInRole("user"));
	}
}
