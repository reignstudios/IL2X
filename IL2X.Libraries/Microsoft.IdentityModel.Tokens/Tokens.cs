using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

// The parts of the Microsoft.IdentityModel libraries that security tokens are made and checked with, here
// for JSON Web Tokens with a signature (JWS).
//
// Deviations from the libraries of .NET, all of them documented where they are:
// - Signatures are HMAC SHA-256, SHA-384 and SHA-512 with a SymmetricSecurityKey (HS256, HS384, HS512). There
//   are no keys of RSA or elliptic curves, no X.509 certificates, no JSON Web Keys and no encrypted tokens
//   (JWE): the core library of IL2X has no public key cryptography.
// - This one assembly holds what .NET spreads over Microsoft.IdentityModel.Tokens,
//   Microsoft.IdentityModel.JsonWebTokens, System.IdentityModel.Tokens.Jwt, Microsoft.IdentityModel.Logging
//   and Microsoft.IdentityModel.Abstractions.
// - Nothing is logged, and the texts of exceptions name the values they are about (.NET hides them unless
//   IdentityModelEventSource.ShowPII is set).
// - No token replay cache, no actor tokens, no configuration managers (keys that are loaded from a server).

namespace Microsoft.IdentityModel.Tokens
{
	/// <summary>The names of the algorithms of signatures. Only the HMAC ones can be used (see the top of the file).</summary>
	public static class SecurityAlgorithms
	{
		public const string HmacSha256 = "HS256";
		public const string HmacSha384 = "HS384";
		public const string HmacSha512 = "HS512";
		public const string HmacSha256Signature = "http://www.w3.org/2001/04/xmldsig-more#hmac-sha256";
		public const string HmacSha384Signature = "http://www.w3.org/2001/04/xmldsig-more#hmac-sha384";
		public const string HmacSha512Signature = "http://www.w3.org/2001/04/xmldsig-more#hmac-sha512";
		public const string None = "none";

		public const string RsaSha256 = "RS256";
		public const string RsaSha384 = "RS384";
		public const string RsaSha512 = "RS512";
		public const string RsaSsaPssSha256 = "PS256";
		public const string RsaSsaPssSha384 = "PS384";
		public const string RsaSsaPssSha512 = "PS512";
		public const string EcdsaSha256 = "ES256";
		public const string EcdsaSha384 = "ES384";
		public const string EcdsaSha512 = "ES512";

		public const string Sha256 = "SHA256";
		public const string Sha384 = "SHA384";
		public const string Sha512 = "SHA512";
		public const string Sha256Digest = "http://www.w3.org/2001/04/xmlenc#sha256";
		public const string Sha384Digest = "http://www.w3.org/2001/04/xmldsig-more#sha384";
		public const string Sha512Digest = "http://www.w3.org/2001/04/xmlenc#sha512";
	}

	/// <summary>A key that signatures are made or checked with.</summary>
	public abstract class SecurityKey
	{
		/// <summary>The name of the key; tokens that are signed with it carry the name ("kid").</summary>
		public virtual string? KeyId { get; set; }

		/// <summary>The size in bits.</summary>
		public abstract int KeySize { get; }

		public override string ToString() => GetType().ToString() + ", KeyId: '" + KeyId + "', InternalId: ''.";
	}

	/// <summary>A key that both sides know: some bytes.</summary>
	public class SymmetricSecurityKey : SecurityKey
	{
		private readonly byte[] _key;

		public SymmetricSecurityKey(byte[] key)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (key.Length == 0) throw new ArgumentException("IDX10703: Cannot create a 'Microsoft.IdentityModel.Tokens.SymmetricSecurityKey', key length is zero.");
			_key = (byte[])key.Clone();
		}

		public override int KeySize => _key.Length * 8;

		public virtual byte[] Key => (byte[])_key.Clone();

		internal byte[] Bytes => _key;
	}

	/// <summary>A key and the algorithm to sign with.</summary>
	public class SigningCredentials
	{
		public SigningCredentials(SecurityKey key, string algorithm)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (string.IsNullOrEmpty(algorithm)) throw new ArgumentNullException("algorithm");
			Key = key;
			Algorithm = algorithm;
		}

		public SigningCredentials(SecurityKey key, string algorithm, string digest) : this(key, algorithm)
		{
			if (string.IsNullOrEmpty(digest)) throw new ArgumentNullException("digest");
			Digest = digest;
		}

		public SecurityKey Key { get; }
		public string Algorithm { get; }
		public string? Digest { get; }
		public string? Kid => Key.KeyId;
	}

	/// <summary>A token: a statement about someone by an issuer, for some time.</summary>
	public abstract class SecurityToken
	{
		public abstract string Id { get; }
		public abstract string Issuer { get; }
		public abstract SecurityKey? SecurityKey { get; }
		public abstract SecurityKey? SigningKey { get; set; }
		public abstract DateTime ValidFrom { get; }
		public abstract DateTime ValidTo { get; }
	}

	/// <summary>What a token is to be made of.</summary>
	public class SecurityTokenDescriptor
	{
		public string? Audience { get; set; }
		public string? Issuer { get; set; }
		public DateTime? Expires { get; set; }
		public DateTime? IssuedAt { get; set; }
		public DateTime? NotBefore { get; set; }

		/// <summary>The type the header names ("typ"); "JWT" when null.</summary>
		public string? TokenType { get; set; }

		/// <summary>Claims by their names; they win over the ones of <see cref="Subject"/> with the same name.</summary>
		public IDictionary<string, object>? Claims { get; set; }

		public ClaimsIdentity? Subject { get; set; }
		public SigningCredentials? SigningCredentials { get; set; }

		/// <summary>More values for the header.</summary>
		public IDictionary<string, object>? AdditionalHeaderClaims { get; set; }
	}

	public delegate bool LifetimeValidator(DateTime? notBefore, DateTime? expires, SecurityToken securityToken, TokenValidationParameters validationParameters);

	public delegate bool AudienceValidator(IEnumerable<string> audiences, SecurityToken securityToken, TokenValidationParameters validationParameters);

	public delegate string IssuerValidator(string issuer, SecurityToken securityToken, TokenValidationParameters validationParameters);

	public delegate IEnumerable<SecurityKey> IssuerSigningKeyResolver(string token, SecurityToken securityToken, string kid, TokenValidationParameters validationParameters);

	/// <summary>What a token has to fulfil to be accepted.</summary>
	public class TokenValidationParameters
	{
		public static readonly string DefaultAuthenticationType = "AuthenticationTypes.Federation";
		public static readonly TimeSpan DefaultClockSkew = TimeSpan.FromSeconds(300);
		public const int DefaultMaximumTokenSizeInBytes = 1024 * 250;

		private TimeSpan _clockSkew = DefaultClockSkew;
		private string _nameClaimType = ClaimsIdentity.DefaultNameClaimType;
		private string _roleClaimType = ClaimsIdentity.DefaultRoleClaimType;

		public TokenValidationParameters()
		{
		}

		protected TokenValidationParameters(TokenValidationParameters other)
		{
			if (other == null) throw new ArgumentNullException("other");

			AuthenticationType = other.AuthenticationType;
			AudienceValidator = other.AudienceValidator;
			_clockSkew = other._clockSkew;
			IgnoreTrailingSlashWhenValidatingAudience = other.IgnoreTrailingSlashWhenValidatingAudience;
			IssuerSigningKey = other.IssuerSigningKey;
			IssuerSigningKeyResolver = other.IssuerSigningKeyResolver;
			IssuerSigningKeys = other.IssuerSigningKeys;
			IssuerValidator = other.IssuerValidator;
			LifetimeValidator = other.LifetimeValidator;
			_nameClaimType = other._nameClaimType;
			_roleClaimType = other._roleClaimType;
			RequireAudience = other.RequireAudience;
			RequireExpirationTime = other.RequireExpirationTime;
			RequireSignedTokens = other.RequireSignedTokens;
			SaveSigninToken = other.SaveSigninToken;
			TryAllIssuerSigningKeys = other.TryAllIssuerSigningKeys;
			ValidAlgorithms = other.ValidAlgorithms;
			ValidateAudience = other.ValidateAudience;
			ValidateIssuer = other.ValidateIssuer;
			ValidateIssuerSigningKey = other.ValidateIssuerSigningKey;
			ValidateLifetime = other.ValidateLifetime;
			ValidAudience = other.ValidAudience;
			ValidAudiences = other.ValidAudiences;
			ValidIssuer = other.ValidIssuer;
			ValidIssuers = other.ValidIssuers;
			ValidTypes = other.ValidTypes;
		}

		public virtual TokenValidationParameters Clone() => new TokenValidationParameters(this);

		/// <summary>How the identity of an accepted token says it was authenticated; "AuthenticationTypes.Federation" when null.</summary>
		public string? AuthenticationType { get; set; }

		/// <summary>How far the clocks of the issuer and of this machine may be apart; five minutes unless set.</summary>
		public TimeSpan ClockSkew
		{
			get => _clockSkew;
			set
			{
				if (value < TimeSpan.Zero) throw new ArgumentOutOfRangeException("value", "IDX10100: ClockSkew must be greater than TimeSpan.Zero. value: '" + value + "'");
				_clockSkew = value;
			}
		}

		public bool IgnoreTrailingSlashWhenValidatingAudience { get; set; } = true;

		public SecurityKey? IssuerSigningKey { get; set; }
		public IEnumerable<SecurityKey>? IssuerSigningKeys { get; set; }

		/// <summary>Picks the keys a signature is checked with, in place of the two properties above.</summary>
		public IssuerSigningKeyResolver? IssuerSigningKeyResolver { get; set; }

		/// <summary>Checks the times of a token in place of the built-in check.</summary>
		public LifetimeValidator? LifetimeValidator { get; set; }

		public AudienceValidator? AudienceValidator { get; set; }
		public IssuerValidator? IssuerValidator { get; set; }

		/// <summary>The type of the claims that are the name of the identity.</summary>
		public string NameClaimType
		{
			get => _nameClaimType;
			set
			{
				if (string.IsNullOrWhiteSpace(value)) throw new ArgumentOutOfRangeException("value", "IDX10102: NameClaimType cannot be null or whitespace.");
				_nameClaimType = value;
			}
		}

		/// <summary>The type of the claims that are roles.</summary>
		public string RoleClaimType
		{
			get => _roleClaimType;
			set
			{
				if (string.IsNullOrWhiteSpace(value)) throw new ArgumentOutOfRangeException("value", "IDX10103: RoleClaimType cannot be null or whitespace.");
				_roleClaimType = value;
			}
		}

		public bool RequireAudience { get; set; } = true;
		public bool RequireExpirationTime { get; set; } = true;
		public bool RequireSignedTokens { get; set; } = true;

		/// <summary>Stored only: nothing reads it.</summary>
		public bool SaveSigninToken { get; set; }

		public bool TryAllIssuerSigningKeys { get; set; } = true;

		/// <summary>The algorithms a signature may have; every supported one when null.</summary>
		public IEnumerable<string>? ValidAlgorithms { get; set; }

		public bool ValidateAudience { get; set; } = true;
		public bool ValidateIssuer { get; set; } = true;

		/// <summary>Stored only: a symmetric key has nothing that could be checked (certificates have).</summary>
		public bool ValidateIssuerSigningKey { get; set; }

		public bool ValidateLifetime { get; set; } = true;

		public string? ValidAudience { get; set; }
		public IEnumerable<string>? ValidAudiences { get; set; }
		public string? ValidIssuer { get; set; }
		public IEnumerable<string>? ValidIssuers { get; set; }

		/// <summary>The types a token may name in its header ("typ"); every type when null.</summary>
		public IEnumerable<string>? ValidTypes { get; set; }
	}

	/// <summary>What became of a token that was checked.</summary>
	public class TokenValidationResult
	{
		private IDictionary<string, object>? _claims;
		private ClaimsIdentity? _identity;

		public TokenValidationResult()
		{
		}

		public bool IsValid { get; set; }

		/// <summary>Why the token was refused.</summary>
		public Exception? Exception { get; set; }

		public SecurityToken? SecurityToken { get; set; }
		public string? Issuer { get; set; }
		public string? TokenType { get; set; }

		/// <summary>Who the token is about.</summary>
		public ClaimsIdentity ClaimsIdentity
		{
			get => _identity ??= new ClaimsIdentity();
			set => _identity = value ?? throw new ArgumentNullException("value");
		}

		/// <summary>The claims of the identity by their types; a type with more than one claim has a list.</summary>
		public IDictionary<string, object> Claims
		{
			get
			{
				if (_claims == null)
				{
					_claims = new Dictionary<string, object>();
					if (_identity != null) TokenHelpers.AddClaims(_claims, _identity.Claims, null);
				}
				return _claims;
			}
		}
	}

	// ---- the exceptions of tokens that are refused ----

	public class SecurityTokenException : Exception
	{
		public SecurityTokenException() : base("SecurityToken exception occurred.")
		{
		}

		public SecurityTokenException(string? message) : base(message)
		{
		}

		public SecurityTokenException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	public class SecurityTokenArgumentException : ArgumentException
	{
		public SecurityTokenArgumentException()
		{
		}

		public SecurityTokenArgumentException(string? message) : base(message)
		{
		}

		public SecurityTokenArgumentException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	/// <summary>The text is no token.</summary>
	public class SecurityTokenMalformedException : SecurityTokenArgumentException
	{
		public SecurityTokenMalformedException()
		{
		}

		public SecurityTokenMalformedException(string? message) : base(message)
		{
		}

		public SecurityTokenMalformedException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	public class SecurityTokenValidationException : SecurityTokenException
	{
		public SecurityTokenValidationException()
		{
		}

		public SecurityTokenValidationException(string? message) : base(message)
		{
		}

		public SecurityTokenValidationException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	public class SecurityTokenInvalidSignatureException : SecurityTokenValidationException
	{
		public SecurityTokenInvalidSignatureException()
		{
		}

		public SecurityTokenInvalidSignatureException(string? message) : base(message)
		{
		}

		public SecurityTokenInvalidSignatureException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	/// <summary>None of the keys makes the signature of the token.</summary>
	public class SecurityTokenSignatureKeyNotFoundException : SecurityTokenInvalidSignatureException
	{
		public SecurityTokenSignatureKeyNotFoundException()
		{
		}

		public SecurityTokenSignatureKeyNotFoundException(string? message) : base(message)
		{
		}

		public SecurityTokenSignatureKeyNotFoundException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}

	public class SecurityTokenInvalidAlgorithmException : SecurityTokenValidationException
	{
		public SecurityTokenInvalidAlgorithmException()
		{
		}

		public SecurityTokenInvalidAlgorithmException(string? message) : base(message)
		{
		}

		public string? InvalidAlgorithm { get; set; }
	}

	public class SecurityTokenInvalidLifetimeException : SecurityTokenValidationException
	{
		public SecurityTokenInvalidLifetimeException()
		{
		}

		public SecurityTokenInvalidLifetimeException(string? message) : base(message)
		{
		}

		public DateTime? NotBefore { get; set; }
		public DateTime? Expires { get; set; }
	}

	public class SecurityTokenExpiredException : SecurityTokenValidationException
	{
		public SecurityTokenExpiredException()
		{
		}

		public SecurityTokenExpiredException(string? message) : base(message)
		{
		}

		public DateTime Expires { get; set; }
	}

	public class SecurityTokenNotYetValidException : SecurityTokenValidationException
	{
		public SecurityTokenNotYetValidException()
		{
		}

		public SecurityTokenNotYetValidException(string? message) : base(message)
		{
		}

		public DateTime NotBefore { get; set; }
	}

	public class SecurityTokenNoExpirationException : SecurityTokenValidationException
	{
		public SecurityTokenNoExpirationException()
		{
		}

		public SecurityTokenNoExpirationException(string? message) : base(message)
		{
		}
	}

	public class SecurityTokenInvalidAudienceException : SecurityTokenValidationException
	{
		public SecurityTokenInvalidAudienceException()
		{
		}

		public SecurityTokenInvalidAudienceException(string? message) : base(message)
		{
		}

		/// <summary>Like the handlers of .NET do for JSON Web Tokens, the handlers leave this null.</summary>
		public string? InvalidAudience { get; set; }
	}

	public class SecurityTokenInvalidIssuerException : SecurityTokenValidationException
	{
		public SecurityTokenInvalidIssuerException()
		{
		}

		public SecurityTokenInvalidIssuerException(string? message) : base(message)
		{
		}

		public string? InvalidIssuer { get; set; }
	}

	public class SecurityTokenInvalidTypeException : SecurityTokenValidationException
	{
		public SecurityTokenInvalidTypeException()
		{
		}

		public SecurityTokenInvalidTypeException(string? message) : base(message)
		{
		}

		public string? InvalidType { get; set; }
	}

	/// <summary>Times as tokens carry them: seconds since 1970 (UTC).</summary>
	public static class EpochTime
	{
		public static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

		/// <summary>The seconds from 1970 to a time; 0 for a time before.</summary>
		public static long GetIntDate(DateTime datetime)
		{
			DateTime utc = datetime.Kind == DateTimeKind.Local ? datetime.ToUniversalTime() : datetime;
			if (utc.Ticks <= UnixEpoch.Ticks) return 0;
			return (utc.Ticks - UnixEpoch.Ticks) / TimeSpan.TicksPerSecond;
		}

		public static DateTime DateTime(long secondsSinceUnixEpoch)
		{
			if (secondsSinceUnixEpoch <= 0) return UnixEpoch;

			long maximum = (System.DateTime.MaxValue.Ticks - UnixEpoch.Ticks) / TimeSpan.TicksPerSecond;
			if (secondsSinceUnixEpoch > maximum) return new DateTime(System.DateTime.MaxValue.Ticks, DateTimeKind.Utc);
			return new DateTime(UnixEpoch.Ticks + secondsSinceUnixEpoch * TimeSpan.TicksPerSecond, DateTimeKind.Utc);
		}
	}

	/// <summary>Base64 with the characters that can be part of a URL and without padding, as tokens use it.</summary>
	public static class Base64UrlEncoder
	{
		public static string Encode(string arg)
		{
			if (arg == null) throw new ArgumentNullException("arg");
			return Encode(Encoding.UTF8.GetBytes(arg));
		}

		public static string Encode(byte[] inArray)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			return System.Buffers.Text.Base64Url.EncodeToString(inArray);
		}

		public static string Encode(byte[] inArray, int offset, int length)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			return System.Buffers.Text.Base64Url.EncodeToString(new ReadOnlySpan<byte>(inArray, offset, length));
		}

		/// <summary>The bytes of Base64 text. Like .NET this also takes the characters and the padding of plain Base64.</summary>
		public static byte[] DecodeBytes(string str)
		{
			if (str == null) throw new ArgumentNullException("str");

			string text = str.Replace('+', '-').Replace('/', '_').TrimEnd('=');
			try
			{
				return System.Buffers.Text.Base64Url.DecodeFromChars(text.AsSpan());
			}
			catch (FormatException)
			{
				throw new FormatException("IDX10400: Unable to decode: '" + str + "' as Base64url encoded string.");
			}
		}

		public static string Decode(string arg) => Encoding.UTF8.GetString(DecodeBytes(arg));
	}

	/// <summary>Reads, makes and checks tokens of one format.</summary>
	public abstract class TokenHandler
	{
		public static readonly int DefaultTokenLifetimeInMinutes = 60;

		private int _maximumTokenSizeInBytes = TokenValidationParameters.DefaultMaximumTokenSizeInBytes;
		private int _tokenLifetimeInMinutes = DefaultTokenLifetimeInMinutes;

		/// <summary>Tokens that are longer are refused.</summary>
		public virtual int MaximumTokenSizeInBytes
		{
			get => _maximumTokenSizeInBytes;
			set
			{
				if (value < 1) throw new ArgumentOutOfRangeException("value", "IDX10101: MaximumTokenSizeInBytes must be greater than zero. value: '" + value + "'");
				_maximumTokenSizeInBytes = value;
			}
		}

		/// <summary>Whether a token that is made without times gets them: valid from now, for <see cref="TokenLifetimeInMinutes"/>.</summary>
		public bool SetDefaultTimesOnTokenCreation { get; set; } = true;

		public int TokenLifetimeInMinutes
		{
			get => _tokenLifetimeInMinutes;
			set
			{
				if (value < 1) throw new ArgumentOutOfRangeException("value", "IDX10104: TokenLifetimeInMinutes must be greater than zero. value: '" + value + "'");
				_tokenLifetimeInMinutes = value;
			}
		}

		public virtual Task<TokenValidationResult> ValidateTokenAsync(string token, TokenValidationParameters validationParameters) => throw new NotImplementedException();

		public virtual Task<TokenValidationResult> ValidateTokenAsync(SecurityToken token, TokenValidationParameters validationParameters) => throw new NotImplementedException();

		public virtual SecurityToken ReadToken(string token) => throw new NotImplementedException();
	}

	/// <summary>A handler of the older kind, which gives out principals (System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler).</summary>
	public abstract class SecurityTokenHandler : TokenHandler
	{
		public virtual bool CanValidateToken => false;
		public virtual bool CanWriteToken => false;
		public abstract Type TokenType { get; }

		public virtual bool CanReadToken(string tokenString) => false;

		public virtual SecurityToken CreateToken(SecurityTokenDescriptor tokenDescriptor) => throw new NotImplementedException();

		public virtual string WriteToken(SecurityToken token) => throw new NotImplementedException();

		public virtual ClaimsPrincipal ValidateToken(string securityToken, TokenValidationParameters validationParameters, out SecurityToken validatedToken) => throw new NotImplementedException();
	}
}
