using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

// Who sends a request (authentication) and what that sender may do (authorization).
//
// Deviations from ASP.NET Core:
// - The one way to find out who sends a request is a JSON Web Token in the Authorization header
//   (AddJwtBearer), with a signature of HMAC SHA-256, 384 or 512 (see Microsoft.IdentityModel.Tokens). The
//   keys are the ones of the TokenValidationParameters: nothing is downloaded (no Authority, no OpenID
//   Connect metadata). There are no cookies, no schemes of the program, no sign-in and sign-out.
// - The options of a scheme are set up when the scheme is first used; they are not IOptions services.
// - Policies are the ones of AuthorizationOptions (there is no IAuthorizationPolicyProvider of the program).
//   Requirements of the program are checked by the IAuthorizationHandler services of the application.

namespace Microsoft.AspNetCore.Authentication
{
	/// <summary>What goes along with an authentication.</summary>
	public class AuthenticationProperties
	{
		public IDictionary<string, string?> Items { get; } = new Dictionary<string, string?>(StringComparer.Ordinal);
		public string? RedirectUri { get; set; }
	}

	/// <summary>Who a request is from, and which scheme found that out.</summary>
	public class AuthenticationTicket
	{
		public AuthenticationTicket(ClaimsPrincipal principal, string authenticationScheme) : this(principal, null, authenticationScheme)
		{
		}

		public AuthenticationTicket(ClaimsPrincipal principal, AuthenticationProperties? properties, string authenticationScheme)
		{
			Principal = principal ?? throw new ArgumentNullException("principal");
			AuthenticationScheme = authenticationScheme;
			Properties = properties ?? new AuthenticationProperties();
		}

		public string AuthenticationScheme { get; }
		public ClaimsPrincipal Principal { get; }
		public AuthenticationProperties Properties { get; }
	}

	/// <summary>What a scheme found out about a request: who sent it, that it cannot tell, or why what the request shows is not accepted.</summary>
	public class AuthenticateResult
	{
		private static readonly AuthenticateResult s_none = new AuthenticateResult { None = true };

		protected AuthenticateResult()
		{
		}

		public bool Succeeded => Ticket != null;
		public AuthenticationTicket? Ticket { get; protected set; }
		public ClaimsPrincipal? Principal => Ticket?.Principal;
		public AuthenticationProperties? Properties { get; protected set; }
		public Exception? Failure { get; protected set; }

		/// <summary>The request shows nothing this scheme knows.</summary>
		public bool None { get; protected set; }

		public static AuthenticateResult Success(AuthenticationTicket ticket)
		{
			if (ticket == null) throw new ArgumentNullException("ticket");
			return new AuthenticateResult { Ticket = ticket, Properties = ticket.Properties };
		}

		public static AuthenticateResult NoResult() => s_none;
		public static AuthenticateResult Fail(Exception failure) => new AuthenticateResult { Failure = failure };
		public static AuthenticateResult Fail(string failureMessage) => new AuthenticateResult { Failure = new AuthenticationFailureException(failureMessage) };
	}

	public class AuthenticationFailureException : Exception
	{
		public AuthenticationFailureException(string? message) : base(message)
		{
		}

		public AuthenticationFailureException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	public class AuthenticationOptions
	{
		/// <summary>The scheme that is used when nothing names one.</summary>
		public string? DefaultScheme { get; set; }

		public string? DefaultAuthenticateScheme { get; set; }
		public string? DefaultChallengeScheme { get; set; }
		public string? DefaultForbidScheme { get; set; }
	}

	/// <summary>Adds schemes to the authentication of an application (AddJwtBearer).</summary>
	public class AuthenticationBuilder
	{
		public AuthenticationBuilder(IServiceCollection services)
		{
			Services = services ?? throw new ArgumentNullException("services");
		}

		public virtual IServiceCollection Services { get; }
	}

	/// <summary>A way to find out who sends a request.</summary>
	internal abstract class SchemeHandler
	{
		internal string Name = string.Empty;

		protected abstract Task<AuthenticateResult> AuthenticateAsync(HttpContext context);
		internal abstract Task ChallengeAsync(HttpContext context, AuthenticationProperties? properties);
		internal abstract Task ForbidAsync(HttpContext context, AuthenticationProperties? properties);

		/// <summary>What the scheme finds out about a request: found out once for each request.</summary>
		internal async Task<AuthenticateResult> AuthenticateOnceAsync(HttpContext context)
		{
			if (context.Items.TryGetValue(this, out object? known) && known is AuthenticateResult result) return result;

			try
			{
				result = await AuthenticateAsync(context).ConfigureAwait(false) ?? AuthenticateResult.NoResult();
			}
			catch (Exception error)
			{
				result = AuthenticateResult.Fail(error);
			}
			context.Items[this] = result;
			return result;
		}
	}

	/// <summary>The schemes of an application: one object in its services.</summary>
	internal sealed class AuthenticationSchemes
	{
		private readonly List<SchemeHandler> _handlers = new List<SchemeHandler>();
		private readonly List<Action<AuthenticationOptions>> _configure = new List<Action<AuthenticationOptions>>();
		private AuthenticationOptions? _options;

		internal static AuthenticationSchemes Of(IServiceCollection services)
		{
			if (services == null) throw new ArgumentNullException("services");
			for (int i = 0; i != services.Count; ++i)
			{
				if (services[i].ImplementationInstance is AuthenticationSchemes found) return found;
			}

			var schemes = new AuthenticationSchemes();
			services.Add(new ServiceDescriptor(typeof(AuthenticationSchemes), schemes));
			return schemes;
		}

		internal static AuthenticationSchemes Of(HttpContext context)
		{
			var schemes = context.RequestServices.GetService(typeof(AuthenticationSchemes)) as AuthenticationSchemes;
			if (schemes == null)
			{
				throw new InvalidOperationException("Unable to find the required services. Please add all the required services by calling 'IServiceCollection.AddAuthentication' in the application startup code.");
			}
			return schemes;
		}

		internal void Configure(Action<AuthenticationOptions> configure)
		{
			lock (_handlers)
			{
				_configure.Add(configure);
				_options = null;
			}
		}

		internal void Add(SchemeHandler handler)
		{
			lock (_handlers)
			{
				for (int i = 0; i != _handlers.Count; ++i)
				{
					if (_handlers[i].Name == handler.Name) throw new InvalidOperationException("Scheme already exists: " + handler.Name);
				}
				_handlers.Add(handler);
			}
		}

		internal AuthenticationOptions Options
		{
			get
			{
				lock (_handlers)
				{
					if (_options == null)
					{
						var options = new AuthenticationOptions();
						for (int i = 0; i != _configure.Count; ++i) _configure[i](options);
						_options = options;
					}
					return _options;
				}
			}
		}

		/// <summary>The scheme of a name; without a name the one the options say, or the only one there is. Null when there is none to take.</summary>
		private SchemeHandler? Find(ref string? name, string? specific)
		{
			AuthenticationOptions options = Options;
			lock (_handlers)
			{
				if (name == null) name = specific ?? options.DefaultScheme;
				if (name == null) return _handlers.Count == 1 ? _handlers[0] : null;

				for (int i = 0; i != _handlers.Count; ++i)
				{
					if (_handlers[i].Name == name) return _handlers[i];
				}
			}
			return null;
		}

		internal SchemeHandler Handler(string? name, string? specific, string what)
		{
			SchemeHandler? handler = Find(ref name, specific);
			if (handler != null) return handler;

			if (name == null)
			{
				throw new InvalidOperationException("No authenticationScheme was specified, and there was no Default" + what + "Scheme found. "
					+ "The default schemes can be set using either AddAuthentication(string defaultScheme) or AddAuthentication(Action<AuthenticationOptions> configureOptions).");
			}
			throw new InvalidOperationException("No authentication handler is registered for the scheme '" + name + "'. Did you forget to call AddAuthentication().AddJwtBearer(\"" + name + "\", ...)?");
		}

		/// <summary>The scheme that looks at every request (UseAuthentication); null when the application names none and has more than one.</summary>
		internal SchemeHandler? DefaultAuthenticate()
		{
			string? name = null;
			return Find(ref name, Options.DefaultAuthenticateScheme);
		}
	}

	public static class AuthenticationHttpContextExtensions
	{
		/// <summary>Who sends the request, as the default scheme of the application sees it.</summary>
		public static Task<AuthenticateResult> AuthenticateAsync(this HttpContext context) => AuthenticateAsync(context, null);

		public static Task<AuthenticateResult> AuthenticateAsync(this HttpContext context, string? scheme)
		{
			if (context == null) throw new ArgumentNullException("context");
			AuthenticationSchemes schemes = AuthenticationSchemes.Of(context);
			return schemes.Handler(scheme, schemes.Options.DefaultAuthenticateScheme, "Authenticate").AuthenticateOnceAsync(context);
		}

		/// <summary>Answers a request whose sender is not known: status 401, and how to tell who one is.</summary>
		public static Task ChallengeAsync(this HttpContext context) => ChallengeAsync(context, null, null);

		public static Task ChallengeAsync(this HttpContext context, string? scheme) => ChallengeAsync(context, scheme, null);
		public static Task ChallengeAsync(this HttpContext context, AuthenticationProperties? properties) => ChallengeAsync(context, null, properties);

		public static Task ChallengeAsync(this HttpContext context, string? scheme, AuthenticationProperties? properties)
		{
			if (context == null) throw new ArgumentNullException("context");
			AuthenticationSchemes schemes = AuthenticationSchemes.Of(context);
			return schemes.Handler(scheme, schemes.Options.DefaultChallengeScheme, "Challenge").ChallengeAsync(context, properties);
		}

		/// <summary>Answers a request whose sender may not do what it asks for: status 403.</summary>
		public static Task ForbidAsync(this HttpContext context) => ForbidAsync(context, null, null);

		public static Task ForbidAsync(this HttpContext context, string? scheme) => ForbidAsync(context, scheme, null);
		public static Task ForbidAsync(this HttpContext context, AuthenticationProperties? properties) => ForbidAsync(context, null, properties);

		public static Task ForbidAsync(this HttpContext context, string? scheme, AuthenticationProperties? properties)
		{
			if (context == null) throw new ArgumentNullException("context");
			AuthenticationSchemes schemes = AuthenticationSchemes.Of(context);
			return schemes.Handler(scheme, schemes.Options.DefaultForbidScheme ?? schemes.Options.DefaultChallengeScheme, "Forbid").ForbidAsync(context, properties);
		}
	}
}

namespace Microsoft.AspNetCore.Authentication.JwtBearer
{
	public static class JwtBearerDefaults
	{
		/// <summary>The name of the scheme of JSON Web Tokens in the Authorization header: "Bearer".</summary>
		public const string AuthenticationScheme = "Bearer";
	}

	/// <summary>What the functions of <see cref="JwtBearerEvents"/> are given.</summary>
	public abstract class JwtBearerEventContext
	{
		protected JwtBearerEventContext(HttpContext context, JwtBearerOptions options)
		{
			HttpContext = context;
			Options = options;
		}

		public HttpContext HttpContext { get; }
		public JwtBearerOptions Options { get; }
		public HttpRequest Request => HttpContext.Request;
		public HttpResponse Response => HttpContext.Response;

		/// <summary>Who the request is from.</summary>
		public ClaimsPrincipal? Principal { get; set; }

		/// <summary>Set by the function to say what the authentication is, in place of what the scheme would find out.</summary>
		public AuthenticateResult? Result { get; private set; }

		/// <summary>The request is from <see cref="Principal"/>.</summary>
		public void Success()
		{
			if (Principal == null) throw new InvalidOperationException("The Principal has to be set before Success is called.");
			Result = AuthenticateResult.Success(new AuthenticationTicket(Principal, JwtBearerDefaults.AuthenticationScheme));
		}

		public void NoResult() => Result = AuthenticateResult.NoResult();
		public void Fail(Exception failure) => Result = AuthenticateResult.Fail(failure);
		public void Fail(string failureMessage) => Result = AuthenticateResult.Fail(failureMessage);
	}

	public class MessageReceivedContext : JwtBearerEventContext
	{
		public MessageReceivedContext(HttpContext context, JwtBearerOptions options) : base(context, options)
		{
		}

		/// <summary>The token of the request, when the function takes it from another place than the Authorization header.</summary>
		public string? Token { get; set; }
	}

	public class TokenValidatedContext : JwtBearerEventContext
	{
		public TokenValidatedContext(HttpContext context, JwtBearerOptions options) : base(context, options)
		{
		}

		public SecurityToken SecurityToken { get; set; } = null!;
	}

	public class AuthenticationFailedContext : JwtBearerEventContext
	{
		public AuthenticationFailedContext(HttpContext context, JwtBearerOptions options) : base(context, options)
		{
		}

		public Exception Exception { get; set; } = null!;
	}

	public class JwtBearerChallengeContext : JwtBearerEventContext
	{
		public JwtBearerChallengeContext(HttpContext context, JwtBearerOptions options) : base(context, options)
		{
		}

		/// <summary>Why the token of the request was not accepted; null for a request without one.</summary>
		public Exception? AuthenticateFailure { get; set; }

		public string? Error { get; set; }
		public string? ErrorDescription { get; set; }
		public string? ErrorUri { get; set; }

		/// <summary>Whether the function has written the response: the scheme writes nothing then.</summary>
		public bool Handled { get; private set; }

		public void HandleResponse() => Handled = true;
	}

	public class ForbiddenContext : JwtBearerEventContext
	{
		public ForbiddenContext(HttpContext context, JwtBearerOptions options) : base(context, options)
		{
		}
	}

	/// <summary>Functions of the program that are called while a token is looked at.</summary>
	public class JwtBearerEvents
	{
		public Func<MessageReceivedContext, Task> OnMessageReceived { get; set; } = context => Task.CompletedTask;
		public Func<TokenValidatedContext, Task> OnTokenValidated { get; set; } = context => Task.CompletedTask;
		public Func<AuthenticationFailedContext, Task> OnAuthenticationFailed { get; set; } = context => Task.CompletedTask;
		public Func<JwtBearerChallengeContext, Task> OnChallenge { get; set; } = context => Task.CompletedTask;
		public Func<ForbiddenContext, Task> OnForbidden { get; set; } = context => Task.CompletedTask;

		public virtual Task MessageReceived(MessageReceivedContext context) => OnMessageReceived(context);
		public virtual Task TokenValidated(TokenValidatedContext context) => OnTokenValidated(context);
		public virtual Task AuthenticationFailed(AuthenticationFailedContext context) => OnAuthenticationFailed(context);
		public virtual Task Challenge(JwtBearerChallengeContext context) => OnChallenge(context);
		public virtual Task Forbidden(ForbiddenContext context) => OnForbidden(context);
	}

	public class JwtBearerOptions
	{
		private readonly JsonWebTokenHandler _handler = new JsonWebTokenHandler { MapInboundClaims = System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler.DefaultMapInboundClaims };
		private bool _mapInboundClaims = System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler.DefaultMapInboundClaims;

		public JwtBearerOptions()
		{
			TokenHandlers = new List<TokenHandler> { _handler };
		}

		/// <summary>What a token has to be to be accepted: its keys, issuer, audience and times.</summary>
		public TokenValidationParameters TokenValidationParameters { get; set; } = new TokenValidationParameters();

		/// <summary>The audience tokens have to be for, when the parameters name none.</summary>
		public string? Audience { get; set; }

		/// <summary>Deviation from ASP.NET Core: not used; the keys of an authority are not downloaded.</summary>
		public string? Authority { get; set; }

		/// <summary>Deviation from ASP.NET Core: not used (see <see cref="Authority"/>).</summary>
		public bool RequireHttpsMetadata { get; set; } = true;

		/// <summary>The start of the WWW-Authenticate header of the answer to a request without an accepted token.</summary>
		public string Challenge { get; set; } = JwtBearerDefaults.AuthenticationScheme;

		/// <summary>Whether that answer says why a token was not accepted.</summary>
		public bool IncludeErrorDetails { get; set; } = true;

		/// <summary>Whether the token is kept with the authentication (in its properties, as ".Token.access_token").</summary>
		public bool SaveToken { get; set; } = true;

		public JwtBearerEvents Events { get; set; } = new JwtBearerEvents();

		/// <summary>What checks the tokens: a JsonWebTokenHandler.</summary>
		public IList<TokenHandler> TokenHandlers { get; }

		/// <summary>Whether the short names of the claims of a token become the claim types of .NET ("sub" is ClaimTypes.NameIdentifier, "role" is ClaimTypes.Role, ...).</summary>
		public bool MapInboundClaims
		{
			get => _mapInboundClaims;
			set
			{
				_mapInboundClaims = value;
				_handler.MapInboundClaims = value;
			}
		}
	}

	internal sealed class JwtBearerHandler : SchemeHandler
	{
		private readonly Action<JwtBearerOptions>? _configure;
		private JwtBearerOptions? _options;

		internal JwtBearerHandler(string name, Action<JwtBearerOptions>? configure)
		{
			Name = name;
			_configure = configure;
		}

		private JwtBearerOptions Options
		{
			get
			{
				lock (this)
				{
					if (_options == null)
					{
						var options = new JwtBearerOptions();
						if (_configure != null) _configure(options);
						if (string.IsNullOrEmpty(options.TokenValidationParameters.ValidAudience) && !string.IsNullOrEmpty(options.Audience))
						{
							options.TokenValidationParameters.ValidAudience = options.Audience;
						}
						_options = options;
					}
					return _options;
				}
			}
		}

		protected override async Task<AuthenticateResult> AuthenticateAsync(HttpContext context)
		{
			JwtBearerOptions options = Options;

			var received = new MessageReceivedContext(context, options);
			await options.Events.MessageReceived(received).ConfigureAwait(false);
			if (received.Result != null) return received.Result;

			string? token = received.Token;
			if (string.IsNullOrEmpty(token))
			{
				string? authorization = context.Request.Headers["Authorization"];
				if (string.IsNullOrEmpty(authorization)) return AuthenticateResult.NoResult();

				if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) token = authorization.Substring(7).Trim();
				if (string.IsNullOrEmpty(token)) return AuthenticateResult.NoResult();
			}

			TokenValidationParameters parameters = options.TokenValidationParameters.Clone();
			List<Exception>? failures = null;
			for (int i = 0; i != options.TokenHandlers.Count; ++i)
			{
				TokenValidationResult result = await options.TokenHandlers[i].ValidateTokenAsync(token, parameters).ConfigureAwait(false);
				if (!result.IsValid)
				{
					if (failures == null) failures = new List<Exception>();
					if (result.Exception != null) failures.Add(result.Exception);
					continue;
				}

				var validated = new TokenValidatedContext(context, options);
				validated.Principal = new ClaimsPrincipal(result.ClaimsIdentity);
				validated.SecurityToken = result.SecurityToken;
				await options.Events.TokenValidated(validated).ConfigureAwait(false);
				if (validated.Result != null) return validated.Result;

				var properties = new AuthenticationProperties();
				if (options.SaveToken) properties.Items[".Token.access_token"] = token;
				return AuthenticateResult.Success(new AuthenticationTicket(validated.Principal!, properties, Name));
			}

			if (failures != null && failures.Count != 0)
			{
				var failed = new AuthenticationFailedContext(context, options);
				failed.Exception = failures.Count == 1 ? failures[0] : new AggregateException(failures.ToArray());
				await options.Events.AuthenticationFailed(failed).ConfigureAwait(false);
				if (failed.Result != null) return failed.Result;
				return AuthenticateResult.Fail(failed.Exception);
			}
			return AuthenticateResult.Fail("No SecurityTokenValidator available for token.");
		}

		private static string Time(DateTime time) => time.ToString("MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

		/// <summary>Why a token was not accepted, in the words of ASP.NET Core.</summary>
		private static string Describe(Exception failure)
		{
			var text = new StringBuilder();
			IList<Exception> failures = failure is AggregateException aggregate ? aggregate.InnerExceptions : new Exception[] { failure };
			for (int i = 0; i != failures.Count; ++i)
			{
				Exception error = failures[i];
				string? message = null;
				if (error is SecurityTokenInvalidAudienceException audience) message = "The audience '" + (audience.InvalidAudience ?? "(null)") + "' is invalid";
				else if (error is SecurityTokenInvalidIssuerException issuer) message = "The issuer '" + (issuer.InvalidIssuer ?? "(null)") + "' is invalid";
				else if (error is SecurityTokenNoExpirationException) message = "The token has no expiration";
				else if (error is SecurityTokenNotYetValidException early) message = "The token is not valid before '" + Time(early.NotBefore) + "'";
				else if (error is SecurityTokenExpiredException late) message = "The token expired at '" + Time(late.Expires) + "'";
				else if (error is SecurityTokenInvalidLifetimeException) message = "The token lifetime is invalid";
				else if (error is SecurityTokenSignatureKeyNotFoundException) message = "The signature key was not found";
				else if (error is SecurityTokenInvalidSignatureException) message = "The signature is invalid";

				if (message == null) continue;
				if (text.Length != 0) text.Append("; ");
				text.Append(message);
			}
			return text.ToString();
		}

		internal override async Task ChallengeAsync(HttpContext context, AuthenticationProperties? properties)
		{
			JwtBearerOptions options = Options;
			AuthenticateResult result = await AuthenticateOnceAsync(context).ConfigureAwait(false);

			var challenge = new JwtBearerChallengeContext(context, options);
			challenge.AuthenticateFailure = result.Failure;
			if (options.IncludeErrorDetails && challenge.AuthenticateFailure != null)
			{
				challenge.Error = "invalid_token";
				challenge.ErrorDescription = Describe(challenge.AuthenticateFailure);
			}

			await options.Events.Challenge(challenge).ConfigureAwait(false);
			if (challenge.Handled) return;

			context.Response.StatusCode = 401;
			if (string.IsNullOrEmpty(challenge.Error) && string.IsNullOrEmpty(challenge.ErrorDescription) && string.IsNullOrEmpty(challenge.ErrorUri))
			{
				context.Response.Headers.Append("WWW-Authenticate", options.Challenge);
				return;
			}

			var header = new StringBuilder(options.Challenge);
			if (options.Challenge.IndexOf(' ') > 0) header.Append(',');
			if (!string.IsNullOrEmpty(challenge.Error)) header.Append(" error=\"").Append(challenge.Error).Append('"');
			if (!string.IsNullOrEmpty(challenge.ErrorDescription))
			{
				if (!string.IsNullOrEmpty(challenge.Error)) header.Append(',');
				header.Append(" error_description=\"").Append(challenge.ErrorDescription).Append('"');
			}
			if (!string.IsNullOrEmpty(challenge.ErrorUri))
			{
				if (!string.IsNullOrEmpty(challenge.Error) || !string.IsNullOrEmpty(challenge.ErrorDescription)) header.Append(',');
				header.Append(" error_uri=\"").Append(challenge.ErrorUri).Append('"');
			}
			context.Response.Headers.Append("WWW-Authenticate", header.ToString());
		}

		internal override Task ForbidAsync(HttpContext context, AuthenticationProperties? properties)
		{
			context.Response.StatusCode = 403;
			return Options.Events.Forbidden(new ForbiddenContext(context, Options));
		}
	}
}

namespace Microsoft.AspNetCore.Authorization
{
	/// <summary>What has to be true about the sender of a request.</summary>
	public interface IAuthorizeData
	{
		/// <summary>The name of the policy that says it.</summary>
		string? Policy { get; set; }

		/// <summary>The roles the sender has to have one of, with commas between them.</summary>
		string? Roles { get; set; }

		/// <summary>The schemes that find out who the sender is, with commas between them.</summary>
		string? AuthenticationSchemes { get; set; }
	}

	/// <summary>The handler answers requests whoever sends them, whatever else asks for a known sender.</summary>
	public interface IAllowAnonymous
	{
	}

	/// <summary>The sender of the requests of a handler has to be known, and to be what a policy or the roles say.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
	public class AuthorizeAttribute : Attribute, IAuthorizeData
	{
		public AuthorizeAttribute()
		{
		}

		public AuthorizeAttribute(string policy)
		{
			Policy = policy;
		}

		public string? Policy { get; set; }
		public string? Roles { get; set; }
		public string? AuthenticationSchemes { get; set; }
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
	public class AllowAnonymousAttribute : Attribute, IAllowAnonymous
	{
	}

	/// <summary>Something that has to be true about the sender of a request.</summary>
	public interface IAuthorizationRequirement
	{
	}

	/// <summary>Checks requirements: says which ones the sender of a request meets.</summary>
	public interface IAuthorizationHandler
	{
		Task HandleAsync(AuthorizationHandlerContext context);
	}

	/// <summary>Checks the requirements of one type. Add it to the services of the application as an IAuthorizationHandler.</summary>
	public abstract class AuthorizationHandler<TRequirement> : IAuthorizationHandler where TRequirement : IAuthorizationRequirement
	{
		public virtual async Task HandleAsync(AuthorizationHandlerContext context)
		{
			if (context == null) throw new ArgumentNullException("context");
			foreach (IAuthorizationRequirement requirement in context.Requirements)
			{
				if (requirement is TRequirement known) await HandleRequirementAsync(context, known).ConfigureAwait(false);
			}
		}

		/// <summary>Calls context.Succeed(requirement) when the user of the context meets the requirement.</summary>
		protected abstract Task HandleRequirementAsync(AuthorizationHandlerContext context, TRequirement requirement);
	}

	/// <summary>A check of the requirements of a policy for a user.</summary>
	public class AuthorizationHandlerContext
	{
		private readonly List<IAuthorizationRequirement> _pending;
		private bool _failed;
		private bool _succeeded;

		public AuthorizationHandlerContext(IEnumerable<IAuthorizationRequirement> requirements, ClaimsPrincipal user, object? resource)
		{
			if (requirements == null) throw new ArgumentNullException("requirements");
			Requirements = new List<IAuthorizationRequirement>(requirements);
			User = user;
			Resource = resource;
			_pending = new List<IAuthorizationRequirement>(Requirements);
		}

		public virtual IEnumerable<IAuthorizationRequirement> Requirements { get; }
		public virtual ClaimsPrincipal User { get; }

		/// <summary>What the request is for: the HttpContext.</summary>
		public virtual object? Resource { get; }

		public virtual IEnumerable<IAuthorizationRequirement> PendingRequirements => _pending;
		public virtual bool HasFailed => _failed;
		public virtual bool HasSucceeded => !_failed && _succeeded && _pending.Count == 0;

		/// <summary>The user may not, whatever requirements are met.</summary>
		public virtual void Fail() => _failed = true;

		public virtual void Succeed(IAuthorizationRequirement requirement)
		{
			_succeeded = true;
			_pending.Remove(requirement);
		}
	}

	/// <summary>Requirements, and the schemes that find out who the sender of a request is.</summary>
	public class AuthorizationPolicy
	{
		public AuthorizationPolicy(IEnumerable<IAuthorizationRequirement> requirements, IEnumerable<string> authenticationSchemes)
		{
			if (requirements == null) throw new ArgumentNullException("requirements");
			if (authenticationSchemes == null) throw new ArgumentNullException("authenticationSchemes");

			var all = new List<IAuthorizationRequirement>(requirements);
			if (all.Count == 0) throw new InvalidOperationException("AuthorizationPolicy must have at least one requirement.");
			Requirements = all;
			AuthenticationSchemes = new List<string>(authenticationSchemes);
		}

		public IReadOnlyList<IAuthorizationRequirement> Requirements { get; }
		public IReadOnlyList<string> AuthenticationSchemes { get; }

		public static AuthorizationPolicy Combine(params AuthorizationPolicy[] policies) => Combine((IEnumerable<AuthorizationPolicy>)policies);

		public static AuthorizationPolicy Combine(IEnumerable<AuthorizationPolicy> policies)
		{
			if (policies == null) throw new ArgumentNullException("policies");
			var builder = new AuthorizationPolicyBuilder();
			foreach (AuthorizationPolicy policy in policies) builder.Combine(policy);
			return builder.Build();
		}
	}

	public class AuthorizationPolicyBuilder
	{
		public AuthorizationPolicyBuilder(params string[] authenticationSchemes)
		{
			AddAuthenticationSchemes(authenticationSchemes);
		}

		public AuthorizationPolicyBuilder(AuthorizationPolicy policy)
		{
			Combine(policy);
		}

		public IList<IAuthorizationRequirement> Requirements { get; set; } = new List<IAuthorizationRequirement>();
		public IList<string> AuthenticationSchemes { get; set; } = new List<string>();

		public AuthorizationPolicyBuilder AddAuthenticationSchemes(params string[] schemes)
		{
			if (schemes == null) return this;
			for (int i = 0; i != schemes.Length; ++i)
			{
				if (!AuthenticationSchemes.Contains(schemes[i])) AuthenticationSchemes.Add(schemes[i]);
			}
			return this;
		}

		public AuthorizationPolicyBuilder AddRequirements(params IAuthorizationRequirement[] requirements)
		{
			if (requirements == null) throw new ArgumentNullException("requirements");
			for (int i = 0; i != requirements.Length; ++i) Requirements.Add(requirements[i]);
			return this;
		}

		public AuthorizationPolicyBuilder Combine(AuthorizationPolicy policy)
		{
			if (policy == null) throw new ArgumentNullException("policy");
			for (int i = 0; i != policy.AuthenticationSchemes.Count; ++i)
			{
				if (!AuthenticationSchemes.Contains(policy.AuthenticationSchemes[i])) AuthenticationSchemes.Add(policy.AuthenticationSchemes[i]);
			}
			for (int i = 0; i != policy.Requirements.Count; ++i) Requirements.Add(policy.Requirements[i]);
			return this;
		}

		/// <summary>The sender of the request has to be known.</summary>
		public AuthorizationPolicyBuilder RequireAuthenticatedUser()
		{
			Requirements.Add(new DenyAnonymousAuthorizationRequirement());
			return this;
		}

		/// <summary>The user has to have one of these roles.</summary>
		public AuthorizationPolicyBuilder RequireRole(params string[] roles) => RequireRole((IEnumerable<string>)roles);

		public AuthorizationPolicyBuilder RequireRole(IEnumerable<string> roles)
		{
			if (roles == null) throw new ArgumentNullException("roles");
			Requirements.Add(new RolesAuthorizationRequirement(roles));
			return this;
		}

		/// <summary>The user has to have a claim of this type.</summary>
		public AuthorizationPolicyBuilder RequireClaim(string claimType)
		{
			if (claimType == null) throw new ArgumentNullException("claimType");
			Requirements.Add(new ClaimsAuthorizationRequirement(claimType, null));
			return this;
		}

		/// <summary>The user has to have a claim of this type with one of these values.</summary>
		public AuthorizationPolicyBuilder RequireClaim(string claimType, params string[] allowedValues) => RequireClaim(claimType, (IEnumerable<string>)allowedValues);

		public AuthorizationPolicyBuilder RequireClaim(string claimType, IEnumerable<string> allowedValues)
		{
			if (claimType == null) throw new ArgumentNullException("claimType");
			Requirements.Add(new ClaimsAuthorizationRequirement(claimType, allowedValues));
			return this;
		}

		/// <summary>The user has to have this name.</summary>
		public AuthorizationPolicyBuilder RequireUserName(string userName)
		{
			if (userName == null) throw new ArgumentNullException("userName");
			Requirements.Add(new NameAuthorizationRequirement(userName));
			return this;
		}

		/// <summary>A function of the program has to say yes.</summary>
		public AuthorizationPolicyBuilder RequireAssertion(Func<AuthorizationHandlerContext, bool> handler)
		{
			if (handler == null) throw new ArgumentNullException("handler");
			Requirements.Add(new AssertionRequirement(handler));
			return this;
		}

		public AuthorizationPolicyBuilder RequireAssertion(Func<AuthorizationHandlerContext, Task<bool>> handler)
		{
			if (handler == null) throw new ArgumentNullException("handler");
			Requirements.Add(new AssertionRequirement(handler));
			return this;
		}

		public AuthorizationPolicy Build() => new AuthorizationPolicy(Requirements, AuthenticationSchemes);
	}

	public class AuthorizationOptions
	{
		private readonly Dictionary<string, AuthorizationPolicy> _policies = new Dictionary<string, AuthorizationPolicy>(StringComparer.OrdinalIgnoreCase);

		/// <summary>What endpoints ask for that say nothing more than that they need a known sender: a known sender.</summary>
		public AuthorizationPolicy DefaultPolicy { get; set; } = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

		/// <summary>What endpoints ask for that say nothing about their senders: nothing, unless set.</summary>
		public AuthorizationPolicy? FallbackPolicy { get; set; }

		public bool InvokeHandlersAfterFailure { get; set; } = true;

		public void AddPolicy(string name, AuthorizationPolicy policy)
		{
			if (name == null) throw new ArgumentNullException("name");
			_policies[name] = policy ?? throw new ArgumentNullException("policy");
		}

		public void AddPolicy(string name, Action<AuthorizationPolicyBuilder> configurePolicy)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (configurePolicy == null) throw new ArgumentNullException("configurePolicy");

			var builder = new AuthorizationPolicyBuilder();
			configurePolicy(builder);
			_policies[name] = builder.Build();
		}

		public AuthorizationPolicy? GetPolicy(string name)
		{
			if (name == null) throw new ArgumentNullException("name");
			return _policies.TryGetValue(name, out AuthorizationPolicy? policy) ? policy : null;
		}
	}

	/// <summary>Sets the authorization of an application up (AddAuthorizationBuilder).</summary>
	public class AuthorizationBuilder
	{
		public AuthorizationBuilder(IServiceCollection services)
		{
			Services = services ?? throw new ArgumentNullException("services");
		}

		public virtual IServiceCollection Services { get; }

		public virtual AuthorizationBuilder AddPolicy(string name, AuthorizationPolicy policy)
		{
			Services.Configure<AuthorizationOptions>(options => options.AddPolicy(name, policy));
			return this;
		}

		public virtual AuthorizationBuilder AddPolicy(string name, Action<AuthorizationPolicyBuilder> configurePolicy)
		{
			Services.Configure<AuthorizationOptions>(options => options.AddPolicy(name, configurePolicy));
			return this;
		}

		public virtual AuthorizationBuilder SetDefaultPolicy(AuthorizationPolicy policy)
		{
			Services.Configure<AuthorizationOptions>(options => options.DefaultPolicy = policy);
			return this;
		}

		public virtual AuthorizationBuilder SetFallbackPolicy(AuthorizationPolicy? policy)
		{
			Services.Configure<AuthorizationOptions>(options => options.FallbackPolicy = policy);
			return this;
		}

		public virtual AuthorizationBuilder AddDefaultPolicy(string name, Action<AuthorizationPolicyBuilder> configurePolicy)
		{
			if (configurePolicy == null) throw new ArgumentNullException("configurePolicy");
			var builder = new AuthorizationPolicyBuilder();
			configurePolicy(builder);
			AuthorizationPolicy policy = builder.Build();
			return AddPolicy(name, policy).SetDefaultPolicy(policy);
		}

		public virtual AuthorizationBuilder AddFallbackPolicy(string name, Action<AuthorizationPolicyBuilder> configurePolicy)
		{
			if (configurePolicy == null) throw new ArgumentNullException("configurePolicy");
			var builder = new AuthorizationPolicyBuilder();
			configurePolicy(builder);
			AuthorizationPolicy policy = builder.Build();
			return AddPolicy(name, policy).SetFallbackPolicy(policy);
		}
	}

	/// <summary>Finds out whether the sender of a request may do what the request is for.</summary>
	internal static class Authorizer
	{
		private static readonly AuthorizationOptions s_default = new AuthorizationOptions();

		internal static AuthorizationOptions Options(IServiceProvider services)
		{
			var options = services.GetService(typeof(Microsoft.Extensions.Options.IOptions<AuthorizationOptions>)) as Microsoft.Extensions.Options.IOptions<AuthorizationOptions>;
			return options != null ? options.Value : s_default;
		}

		private static void AddTexts(string list, IList<string> target)
		{
			string[] texts = list.Split(',');
			for (int i = 0; i != texts.Length; ++i)
			{
				string text = texts[i].Trim();
				if (text.Length != 0 && !target.Contains(text)) target.Add(text);
			}
		}

		/// <summary>What an endpoint asks of the senders of its requests, all in one policy; null for nothing.</summary>
		internal static AuthorizationPolicy? PolicyOf(Endpoint? endpoint, AuthorizationOptions options)
		{
			IReadOnlyList<IAuthorizeData>? data = endpoint?.Metadata.GetOrderedMetadata<IAuthorizeData>();
			IReadOnlyList<AuthorizationPolicy>? policies = endpoint?.Metadata.GetOrderedMetadata<AuthorizationPolicy>();
			if ((data == null || data.Count == 0) && (policies == null || policies.Count == 0)) return options.FallbackPolicy;

			var builder = new AuthorizationPolicyBuilder();
			if (policies != null)
			{
				for (int i = 0; i != policies.Count; ++i) builder.Combine(policies[i]);
			}

			if (data != null)
			{
				for (int i = 0; i != data.Count; ++i)
				{
					IAuthorizeData item = data[i];
					bool useDefault = true;

					if (!string.IsNullOrWhiteSpace(item.Policy))
					{
						AuthorizationPolicy? named = options.GetPolicy(item.Policy!);
						if (named == null) throw new InvalidOperationException("The AuthorizationPolicy named: '" + item.Policy + "' was not found.");
						builder.Combine(named);
						useDefault = false;
					}

					if (!string.IsNullOrWhiteSpace(item.Roles))
					{
						var roles = new List<string>();
						AddTexts(item.Roles!, roles);
						if (roles.Count != 0)
						{
							builder.RequireRole(roles);
							useDefault = false;
						}
					}

					if (!string.IsNullOrWhiteSpace(item.AuthenticationSchemes)) AddTexts(item.AuthenticationSchemes!, builder.AuthenticationSchemes);
					if (useDefault) builder.Combine(options.DefaultPolicy);
				}
			}
			return builder.Requirements.Count == 0 ? null : builder.Build();
		}

		internal static async Task<bool> AuthorizeAsync(HttpContext context, ClaimsPrincipal user, AuthorizationPolicy policy, AuthorizationOptions options)
		{
			var check = new AuthorizationHandlerContext(policy.Requirements, user, context);

			// the requirements of this library check themselves
			for (int i = 0; i != policy.Requirements.Count; ++i)
			{
				if (policy.Requirements[i] is IAuthorizationHandler self) await self.HandleAsync(check).ConfigureAwait(false);
				if (check.HasFailed && !options.InvokeHandlersAfterFailure) return false;
			}

			foreach (IAuthorizationHandler handler in context.RequestServices.GetServices<IAuthorizationHandler>())
			{
				await handler.HandleAsync(check).ConfigureAwait(false);
				if (check.HasFailed && !options.InvokeHandlersAfterFailure) return false;
			}
			return check.HasSucceeded;
		}

		/// <summary>
		/// What UseAuthorization does with a request: lets it pass, or answers it with status 401 (the sender
		/// is not known) or 403 (the sender may not).
		/// </summary>
		internal static async Task InvokeAsync(HttpContext context, RequestDelegate next)
		{
			Endpoint? endpoint = context.GetEndpoint();
			AuthorizationOptions options = Options(context.RequestServices);
			AuthorizationPolicy? policy = PolicyOf(endpoint, options);
			if (policy == null)
			{
				await next(context).ConfigureAwait(false);
				return;
			}

			// who sends the request: as the schemes of the policy see it, else as the application has found out already
			bool authenticated;
			if (policy.AuthenticationSchemes.Count != 0)
			{
				ClaimsPrincipal? merged = null;
				for (int i = 0; i != policy.AuthenticationSchemes.Count; ++i)
				{
					AuthenticateResult result = await context.AuthenticateAsync(policy.AuthenticationSchemes[i]).ConfigureAwait(false);
					if (!result.Succeeded) continue;

					if (merged == null) merged = new ClaimsPrincipal();
					merged.AddIdentities(result.Principal!.Identities);
				}
				authenticated = merged != null;
				context.User = merged ?? new ClaimsPrincipal(new ClaimsIdentity());
			}
			else
			{
				var known = (context as DefaultHttpContext)?.Authentication as AuthenticateResult;
				authenticated = known != null ? known.Succeeded : context.User.Identity != null && context.User.Identity.IsAuthenticated;
			}

			if (endpoint != null && endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null)
			{
				await next(context).ConfigureAwait(false);
				return;
			}

			if (await AuthorizeAsync(context, context.User, policy, options).ConfigureAwait(false))
			{
				await next(context).ConfigureAwait(false);
				return;
			}

			if (policy.AuthenticationSchemes.Count == 0)
			{
				if (authenticated) await context.ForbidAsync().ConfigureAwait(false);
				else await context.ChallengeAsync().ConfigureAwait(false);
				return;
			}
			for (int i = 0; i != policy.AuthenticationSchemes.Count; ++i)
			{
				if (authenticated) await context.ForbidAsync(policy.AuthenticationSchemes[i]).ConfigureAwait(false);
				else await context.ChallengeAsync(policy.AuthenticationSchemes[i]).ConfigureAwait(false);
			}
		}
	}
}

namespace Microsoft.AspNetCore.Authorization.Infrastructure
{
	/// <summary>The sender of the request has to be known.</summary>
	public class DenyAnonymousAuthorizationRequirement : IAuthorizationRequirement, IAuthorizationHandler
	{
		public Task HandleAsync(AuthorizationHandlerContext context)
		{
			ClaimsPrincipal user = context.User;
			bool anonymous = true;
			if (user != null)
			{
				foreach (ClaimsIdentity identity in user.Identities)
				{
					if (identity.IsAuthenticated) anonymous = false;
				}
			}
			if (!anonymous) context.Succeed(this);
			return Task.CompletedTask;
		}

		public override string ToString() => "DenyAnonymousAuthorizationRequirement: Requires an authenticated user.";
	}

	/// <summary>The user has to have one of some roles.</summary>
	public class RolesAuthorizationRequirement : IAuthorizationRequirement, IAuthorizationHandler
	{
		public RolesAuthorizationRequirement(IEnumerable<string> allowedRoles)
		{
			if (allowedRoles == null) throw new ArgumentNullException("allowedRoles");
			var roles = new List<string>(allowedRoles);
			if (roles.Count == 0) throw new InvalidOperationException("At least one role must be specified.");
			AllowedRoles = roles;
		}

		public IEnumerable<string> AllowedRoles { get; }

		public Task HandleAsync(AuthorizationHandlerContext context)
		{
			if (context.User != null)
			{
				foreach (string role in AllowedRoles)
				{
					if (!context.User.IsInRole(role)) continue;
					context.Succeed(this);
					break;
				}
			}
			return Task.CompletedTask;
		}

		public override string ToString() => "RolesAuthorizationRequirement:User.IsInRole must be true for one of the following roles: (" + string.Join("|", AllowedRoles) + ")";
	}

	/// <summary>The user has to have a claim of a type, with one of some values when there are any.</summary>
	public class ClaimsAuthorizationRequirement : IAuthorizationRequirement, IAuthorizationHandler
	{
		public ClaimsAuthorizationRequirement(string claimType, IEnumerable<string>? allowedValues)
		{
			ClaimType = claimType ?? throw new ArgumentNullException("claimType");
			if (allowedValues != null)
			{
				var values = new List<string>(allowedValues);
				if (values.Count != 0) AllowedValues = values;
			}
		}

		public string ClaimType { get; }
		public IEnumerable<string>? AllowedValues { get; }

		public Task HandleAsync(AuthorizationHandlerContext context)
		{
			if (context.User != null)
			{
				bool found = false;
				foreach (Claim claim in context.User.Claims)
				{
					if (!string.Equals(claim.Type, ClaimType, StringComparison.OrdinalIgnoreCase)) continue;
					if (AllowedValues == null)
					{
						found = true;
						break;
					}
					foreach (string value in AllowedValues)
					{
						if (string.Equals(claim.Value, value, StringComparison.Ordinal)) found = true;
					}
					if (found) break;
				}
				if (found) context.Succeed(this);
			}
			return Task.CompletedTask;
		}

		public override string ToString()
		{
			return "ClaimsAuthorizationRequirement:Claim.Type=" + ClaimType + (AllowedValues == null ? string.Empty : " and Claim.Value is one of the following values: (" + string.Join("|", AllowedValues) + ")");
		}
	}

	/// <summary>The user has to have a name.</summary>
	public class NameAuthorizationRequirement : IAuthorizationRequirement, IAuthorizationHandler
	{
		public NameAuthorizationRequirement(string requiredName)
		{
			RequiredName = requiredName ?? throw new ArgumentNullException("requiredName");
		}

		public string RequiredName { get; }

		public Task HandleAsync(AuthorizationHandlerContext context)
		{
			if (context.User != null)
			{
				foreach (ClaimsIdentity identity in context.User.Identities)
				{
					if (!string.Equals(identity.Name, RequiredName, StringComparison.Ordinal)) continue;
					context.Succeed(this);
					break;
				}
			}
			return Task.CompletedTask;
		}

		public override string ToString() => "NameAuthorizationRequirement:Requires a user identity with Name equal to " + RequiredName;
	}

	/// <summary>A function of the program has to say yes.</summary>
	public class AssertionRequirement : IAuthorizationRequirement, IAuthorizationHandler
	{
		public AssertionRequirement(Func<AuthorizationHandlerContext, bool> handler)
		{
			if (handler == null) throw new ArgumentNullException("handler");
			Handler = context => Task.FromResult(handler(context));
		}

		public AssertionRequirement(Func<AuthorizationHandlerContext, Task<bool>> handler)
		{
			Handler = handler ?? throw new ArgumentNullException("handler");
		}

		public Func<AuthorizationHandlerContext, Task<bool>> Handler { get; }

		public async Task HandleAsync(AuthorizationHandlerContext context)
		{
			if (await Handler(context).ConfigureAwait(false)) context.Succeed(this);
		}

		public override string ToString() => "Handler assertion should evaluate to true.";
	}
}

namespace Microsoft.Extensions.DependencyInjection
{
	public static class AuthenticationServiceCollectionExtensions
	{
		/// <summary>Makes authentication a part of the application. Schemes are added to what is returned.</summary>
		public static AuthenticationBuilder AddAuthentication(this IServiceCollection services)
		{
			AuthenticationSchemes.Of(services);
			return new AuthenticationBuilder(services);
		}

		/// <summary>Authentication with the scheme that is used when nothing names one.</summary>
		public static AuthenticationBuilder AddAuthentication(this IServiceCollection services, string defaultScheme)
		{
			return AddAuthentication(services, options => options.DefaultScheme = defaultScheme);
		}

		public static AuthenticationBuilder AddAuthentication(this IServiceCollection services, Action<AuthenticationOptions> configureOptions)
		{
			if (configureOptions == null) throw new ArgumentNullException("configureOptions");
			AuthenticationSchemes.Of(services).Configure(configureOptions);
			return new AuthenticationBuilder(services);
		}
	}

	public static class JwtBearerExtensions
	{
		/// <summary>Adds the scheme "Bearer": requests show who they are from with a JSON Web Token in their Authorization header.</summary>
		public static AuthenticationBuilder AddJwtBearer(this AuthenticationBuilder builder) => AddJwtBearer(builder, JwtBearerDefaults.AuthenticationScheme, null);

		public static AuthenticationBuilder AddJwtBearer(this AuthenticationBuilder builder, Action<JwtBearerOptions>? configureOptions)
			=> AddJwtBearer(builder, JwtBearerDefaults.AuthenticationScheme, configureOptions);

		public static AuthenticationBuilder AddJwtBearer(this AuthenticationBuilder builder, string authenticationScheme, Action<JwtBearerOptions>? configureOptions)
		{
			if (builder == null) throw new ArgumentNullException("builder");
			if (authenticationScheme == null) throw new ArgumentNullException("authenticationScheme");
			AuthenticationSchemes.Of(builder.Services).Add(new JwtBearerHandler(authenticationScheme, configureOptions));
			return builder;
		}
	}

	public static class PolicyServiceCollectionExtensions
	{
		/// <summary>Makes authorization a part of the application.</summary>
		public static IServiceCollection AddAuthorization(this IServiceCollection services)
		{
			OptionsServiceCollectionExtensions.OptionsOf<AuthorizationOptions>(services);
			return services;
		}

		public static IServiceCollection AddAuthorization(this IServiceCollection services, Action<AuthorizationOptions> configure)
		{
			if (configure == null) throw new ArgumentNullException("configure");
			return services.Configure(configure);
		}

		/// <summary>Authorization, set up with what is returned.</summary>
		public static AuthorizationBuilder AddAuthorizationBuilder(this IServiceCollection services)
		{
			return new AuthorizationBuilder(AddAuthorization(services));
		}
	}
}

namespace Microsoft.AspNetCore.Builder
{
	public static class AuthorizationEndpointConventionBuilderExtensions
	{
		/// <summary>The sender of the requests of the endpoints has to be known.</summary>
		public static TBuilder RequireAuthorization<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder
		{
			return builder.WithMetadata(new AuthorizeAttribute());
		}

		/// <summary>The sender of the requests of the endpoints has to be what these policies say.</summary>
		public static TBuilder RequireAuthorization<TBuilder>(this TBuilder builder, params string[] policyNames) where TBuilder : IEndpointConventionBuilder
		{
			if (policyNames == null) throw new ArgumentNullException("policyNames");
			if (policyNames.Length == 0) return builder.WithMetadata(new AuthorizeAttribute());

			var data = new object[policyNames.Length];
			for (int i = 0; i != data.Length; ++i) data[i] = new AuthorizeAttribute(policyNames[i]);
			return builder.WithMetadata(data);
		}

		public static TBuilder RequireAuthorization<TBuilder>(this TBuilder builder, params IAuthorizeData[] authorizeData) where TBuilder : IEndpointConventionBuilder
		{
			if (authorizeData == null) throw new ArgumentNullException("authorizeData");
			if (authorizeData.Length == 0) return builder.WithMetadata(new AuthorizeAttribute());

			var data = new object[authorizeData.Length];
			for (int i = 0; i != data.Length; ++i) data[i] = authorizeData[i];
			return builder.WithMetadata(data);
		}

		/// <summary>The sender of the requests of the endpoints has to be what a policy says.</summary>
		public static TBuilder RequireAuthorization<TBuilder>(this TBuilder builder, AuthorizationPolicy policy) where TBuilder : IEndpointConventionBuilder
		{
			if (builder == null) throw new ArgumentNullException("builder");
			if (policy == null) throw new ArgumentNullException("policy");

			builder.Add(endpoint =>
			{
				// like ASP.NET Core: a sender that is not known is asked who it is, also when the policy does not say so
				bool known = false;
				for (int i = 0; i != endpoint.Metadata.Count && !known; ++i) known = endpoint.Metadata[i] is IAuthorizeData;
				if (!known) endpoint.Metadata.Add(new AuthorizeAttribute());
				endpoint.Metadata.Add(policy);
			});
			return builder;
		}

		public static TBuilder RequireAuthorization<TBuilder>(this TBuilder builder, Action<AuthorizationPolicyBuilder> configurePolicy) where TBuilder : IEndpointConventionBuilder
		{
			if (configurePolicy == null) throw new ArgumentNullException("configurePolicy");
			var policyBuilder = new AuthorizationPolicyBuilder();
			configurePolicy(policyBuilder);
			return RequireAuthorization(builder, policyBuilder.Build());
		}

		/// <summary>The endpoints answer requests whoever sends them.</summary>
		public static TBuilder AllowAnonymous<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder
		{
			return builder.WithMetadata(new AllowAnonymousAttribute());
		}
	}
}
