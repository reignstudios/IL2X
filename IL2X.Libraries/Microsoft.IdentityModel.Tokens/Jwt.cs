using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.IdentityModel.Tokens;

// JSON Web Tokens: the token classes and handlers of System.IdentityModel.Tokens.Jwt (JwtSecurityToken,
// JwtSecurityTokenHandler) and of Microsoft.IdentityModel.JsonWebTokens (JsonWebToken, JsonWebTokenHandler).
// See Tokens.cs for what is not supported (anything but HMAC signatures).

namespace System.IdentityModel.Tokens.Jwt
{
	/// <summary>The names of the claims every JSON Web Token knows.</summary>
	public struct JwtRegisteredClaimNames
	{
		public const string Actort = "actort";
		public const string Acr = "acr";
		public const string Amr = "amr";
		public const string Aud = "aud";
		public const string AuthTime = "auth_time";
		public const string Azp = "azp";
		public const string Birthdate = "birthdate";
		public const string CHash = "c_hash";
		public const string AtHash = "at_hash";
		public const string Email = "email";
		public const string Exp = "exp";
		public const string Gender = "gender";
		public const string FamilyName = "family_name";
		public const string GivenName = "given_name";
		public const string Iat = "iat";
		public const string Iss = "iss";
		public const string Jti = "jti";
		public const string Name = "name";
		public const string NameId = "nameid";
		public const string Nonce = "nonce";
		public const string Nbf = "nbf";
		public const string PhoneNumber = "phone_number";
		public const string PhoneNumberVerified = "phone_number_verified";
		public const string Prn = "prn";
		public const string Sid = "sid";
		public const string Sub = "sub";
		public const string Typ = "typ";
		public const string UniqueName = "unique_name";
		public const string Website = "website";
	}

	/// <summary>The first part of a token: how it is signed. The values keep the order they were added in.</summary>
	public class JwtHeader : Dictionary<string, object>
	{
		/// <summary>The header of a token without a signature.</summary>
		public JwtHeader() : this(null)
		{
		}

		public JwtHeader(SigningCredentials? signingCredentials) : this(signingCredentials, null)
		{
		}

		public JwtHeader(SigningCredentials? signingCredentials, IDictionary<string, string>? outboundAlgorithmMap) : this(signingCredentials, outboundAlgorithmMap, null)
		{
		}

		public JwtHeader(SigningCredentials? signingCredentials, IDictionary<string, string>? outboundAlgorithmMap, string? tokenType)
		{
			if (signingCredentials == null)
			{
				this["alg"] = SecurityAlgorithms.None;
			}
			else
			{
				string algorithm = signingCredentials.Algorithm;
				if (outboundAlgorithmMap != null && outboundAlgorithmMap.TryGetValue(algorithm, out string? mapped)) algorithm = mapped;
				this["alg"] = TokenHelpers.AlgorithmName(algorithm);
				if (!string.IsNullOrEmpty(signingCredentials.Key.KeyId)) this["kid"] = signingCredentials.Key.KeyId!;
			}
			this["typ"] = string.IsNullOrEmpty(tokenType) ? "JWT" : tokenType!;
			SigningCredentials = signingCredentials;
		}

		internal JwtHeader(bool empty)
		{
		}

		public string? Alg => TokenHelpers.String(this, "alg");
		public string? Cty => TokenHelpers.String(this, "cty");
		public string? Kid => TokenHelpers.String(this, "kid");
		public string? Typ => TokenHelpers.String(this, "typ");
		public string? X5t => TokenHelpers.String(this, "x5t");

		public SigningCredentials? SigningCredentials { get; }

		public virtual string SerializeToJson() => Encoding.UTF8.GetString(TokenHelpers.WriteObject(this));

		public virtual string Base64UrlEncode() => Base64UrlEncoder.Encode(TokenHelpers.WriteObject(this));

		public static JwtHeader Base64UrlDeserialize(string base64UrlEncodedJsonString)
		{
			var header = new JwtHeader(true);
			TokenHelpers.Decode(base64UrlEncodedJsonString, "header", header);
			return header;
		}
	}

	/// <summary>The second part of a token: what it says. The values keep the order they were added in.</summary>
	public class JwtPayload : Dictionary<string, object>
	{
		public JwtPayload()
		{
		}

		public JwtPayload(IEnumerable<Claim>? claims) : this(null, null, claims, null, null)
		{
		}

		public JwtPayload(string? issuer, string? audience, IEnumerable<Claim>? claims, DateTime? notBefore, DateTime? expires) : this(issuer, audience, claims, notBefore, expires, null)
		{
		}

		public JwtPayload(string? issuer, string? audience, IEnumerable<Claim>? claims, DateTime? notBefore, DateTime? expires, DateTime? issuedAt)
			: this(issuer, audience, claims, null, notBefore, expires, issuedAt)
		{
		}

		/// <summary>Like .NET: the claims come first, then the times (nbf, exp, iat), the issuer and the audience.</summary>
		public JwtPayload(string? issuer, string? audience, IEnumerable<Claim>? claims, IDictionary<string, object>? claimsCollection, DateTime? notBefore, DateTime? expires, DateTime? issuedAt)
		{
			if (claims != null) AddClaims(claims);
			if (claimsCollection != null)
			{
				foreach (KeyValuePair<string, object> pair in claimsCollection) this[pair.Key] = pair.Value;
			}

			if (expires.HasValue)
			{
				if (notBefore.HasValue)
				{
					if (notBefore.Value >= expires.Value) throw new ArgumentException("IDX12401: Expires: '" + expires.Value + "' must be after NotBefore: '" + notBefore.Value + "'.");
					this["nbf"] = EpochTime.GetIntDate(notBefore.Value.ToUniversalTime());
				}
				this["exp"] = EpochTime.GetIntDate(expires.Value.ToUniversalTime());
			}
			if (issuedAt.HasValue) this["iat"] = EpochTime.GetIntDate(issuedAt.Value.ToUniversalTime());
			if (!string.IsNullOrEmpty(issuer)) this["iss"] = issuer!;
			if (!string.IsNullOrEmpty(audience)) AddClaim(new Claim("aud", audience!, ClaimValueTypes.String));
		}

		public string? Acr => TokenHelpers.String(this, "acr");
		public string? Actort => TokenHelpers.String(this, "actort");
		public IList<string> Amr => TokenHelpers.Strings(this, "amr");
		public IList<string> Aud => TokenHelpers.Strings(this, "aud");
		public string? Azp => TokenHelpers.String(this, "azp");
		public string? Iss => TokenHelpers.String(this, "iss");
		public string? Jti => TokenHelpers.String(this, "jti");
		public string? Nonce => TokenHelpers.String(this, "nonce");
		public string? Sub => TokenHelpers.String(this, "sub");

		/// <summary>The time the token ends at, in seconds since 1970 ("exp").</summary>
		public long? Expiration => Seconds("exp");

		/// <summary>The time the token starts at, in seconds since 1970 ("nbf").</summary>
		public long? NotBefore => Seconds("nbf");

		public DateTime IssuedAt => TokenHelpers.Time(this, "iat") ?? DateTime.MinValue;
		public DateTime ValidFrom => TokenHelpers.Time(this, "nbf") ?? DateTime.MinValue;
		public DateTime ValidTo => TokenHelpers.Time(this, "exp") ?? DateTime.MinValue;

		private long? Seconds(string name)
		{
			if (!TryGetValue(name, out object? value) || value == null) return null;
			if (value is long big) return big;
			if (value is int number) return number;
			return TokenHelpers.TryConvert(value, out long converted) ? converted : (long?)null;
		}

		/// <summary>What the payload says as claims: a list is a claim for each of its values. Their issuer is the one of the token.</summary>
		public virtual IEnumerable<Claim> Claims
		{
			get
			{
				var claims = new List<Claim>();
				string issuer = Iss ?? ClaimsIdentity.DefaultIssuer;
				foreach (KeyValuePair<string, object> pair in this) TokenHelpers.AddClaimsOf(claims, pair.Key, pair.Value, issuer);
				return claims;
			}
		}

		public void AddClaim(Claim claim)
		{
			if (claim == null) throw new ArgumentNullException("claim");
			TokenHelpers.AddClaims(this, new[] { claim }, null);
		}

		/// <summary>Adds claims: a type that is there already gets a list of its values.</summary>
		public void AddClaims(IEnumerable<Claim> claims)
		{
			if (claims == null) throw new ArgumentNullException("claims");
			TokenHelpers.AddClaims(this, claims, null);
		}

		public virtual string SerializeToJson() => Encoding.UTF8.GetString(TokenHelpers.WriteObject(this));

		public virtual string Base64UrlEncode() => Base64UrlEncoder.Encode(TokenHelpers.WriteObject(this));

		public static JwtPayload Base64UrlDeserialize(string base64UrlEncodedJsonString)
		{
			var payload = new JwtPayload();
			TokenHelpers.Decode(base64UrlEncodedJsonString, "payload", payload);
			return payload;
		}
	}

	/// <summary>A JSON Web Token: a header, a payload and the signature over both.</summary>
	public class JwtSecurityToken : SecurityToken
	{
		/// <summary>Reads a token: 'header.payload.signature'. Nothing is checked.</summary>
		public JwtSecurityToken(string jwtEncodedString)
		{
			if (string.IsNullOrWhiteSpace(jwtEncodedString)) throw new ArgumentNullException("jwtEncodedString");

			string[] parts = jwtEncodedString.Split('.');
			if (parts.Length != 3)
			{
				throw new SecurityTokenMalformedException("IDX12741: JWT must have three segments (JWS) or five segments (JWE); encrypted tokens (JWE) are not supported.");
			}

			Header = JwtHeader.Base64UrlDeserialize(parts[0]);
			Payload = JwtPayload.Base64UrlDeserialize(parts[1]);
			RawData = jwtEncodedString;
			RawHeader = parts[0];
			RawPayload = parts[1];
			RawSignature = parts[2];
		}

		public JwtSecurityToken(JwtHeader header, JwtPayload payload) : this(header, payload, null, null, null)
		{
		}

		public JwtSecurityToken(JwtHeader header, JwtPayload payload, string? rawHeader, string? rawPayload, string? rawSignature)
		{
			Header = header ?? throw new ArgumentNullException("header");
			Payload = payload ?? throw new ArgumentNullException("payload");
			RawHeader = rawHeader ?? string.Empty;
			RawPayload = rawPayload ?? string.Empty;
			RawSignature = rawSignature ?? string.Empty;
			RawData = rawHeader != null && rawPayload != null ? rawHeader + "." + rawPayload + "." + RawSignature : string.Empty;
		}

		public JwtSecurityToken(string? issuer = null, string? audience = null, IEnumerable<Claim>? claims = null, DateTime? notBefore = null, DateTime? expires = null, SigningCredentials? signingCredentials = null)
		{
			if (expires.HasValue && notBefore.HasValue && notBefore.Value >= expires.Value)
			{
				throw new ArgumentException("IDX12401: Expires: '" + expires.Value + "' must be after NotBefore: '" + notBefore.Value + "'.");
			}

			Payload = new JwtPayload(issuer, audience, claims, notBefore, expires);
			Header = new JwtHeader(signingCredentials);
			RawData = string.Empty;
			RawHeader = string.Empty;
			RawPayload = string.Empty;
			RawSignature = string.Empty;
		}

		public JwtHeader Header { get; }
		public JwtPayload Payload { get; }

		/// <summary>The text the token was read from; empty for one that was made here.</summary>
		public string RawData { get; }
		public string RawHeader { get; }
		public string RawPayload { get; }
		public string RawSignature { get; }

		public virtual string EncodedHeader => RawHeader.Length != 0 ? RawHeader : Header.Base64UrlEncode();
		public virtual string EncodedPayload => RawPayload.Length != 0 ? RawPayload : Payload.Base64UrlEncode();

		public override string Id => Payload.Jti ?? string.Empty;
		public override string Issuer => Payload.Iss ?? string.Empty;
		public IEnumerable<string> Audiences => Payload.Aud;
		public string? Subject => Payload.Sub;
		public string? Actor => Payload.Actort;
		public IEnumerable<Claim> Claims => Payload.Claims;

		public string? SignatureAlgorithm => Header.Alg;
		public SigningCredentials? SigningCredentials => Header.SigningCredentials;

		public override SecurityKey? SecurityKey => null;

		/// <summary>The key that made the signature, once a handler has checked it.</summary>
		public override SecurityKey? SigningKey { get; set; }

		public override DateTime ValidFrom => Payload.ValidFrom;
		public override DateTime ValidTo => Payload.ValidTo;
		public DateTime IssuedAt => Payload.IssuedAt;

		public override string ToString() => Header.SerializeToJson() + "." + Payload.SerializeToJson();
	}

	/// <summary>
	/// Makes, reads and checks JSON Web Tokens, the way programs have done it for long. Checked tokens become a
	/// ClaimsPrincipal; the short names of claims are replaced by the claim types of .NET
	/// (<see cref="MapInboundClaims"/>: "sub" is ClaimTypes.NameIdentifier, "role" is ClaimTypes.Role, ...).
	/// </summary>
	public class JwtSecurityTokenHandler : SecurityTokenHandler
	{
		public const string ShortClaimTypeProperty = TokenHelpers.ShortClaimTypeProperty;

		/// <summary>The claim types for the short names of tokens that new handlers start with (see TokenHelpers for what the table has).</summary>
		public static IDictionary<string, string> DefaultInboundClaimTypeMap = TokenHelpers.CreateInboundClaimTypeMap();

		/// <summary>The short names for claim types that new handlers start with, used when a token is made of a description.</summary>
		public static IDictionary<string, string> DefaultOutboundClaimTypeMap = TokenHelpers.CreateOutboundClaimTypeMap();

		public static bool DefaultMapInboundClaims = true;

		private IDictionary<string, string> _inboundClaimTypeMap;
		private IDictionary<string, string> _outboundClaimTypeMap;
		private bool _mapInboundClaims = DefaultMapInboundClaims;

		public JwtSecurityTokenHandler()
		{
			_inboundClaimTypeMap = new Dictionary<string, string>(DefaultInboundClaimTypeMap);
			_outboundClaimTypeMap = new Dictionary<string, string>(DefaultOutboundClaimTypeMap);
		}

		public bool MapInboundClaims
		{
			get => _mapInboundClaims;
			set => _mapInboundClaims = value;
		}

		public IDictionary<string, string> InboundClaimTypeMap
		{
			get => _inboundClaimTypeMap;
			set => _inboundClaimTypeMap = value ?? throw new ArgumentNullException("value");
		}

		public IDictionary<string, string> OutboundClaimTypeMap
		{
			get => _outboundClaimTypeMap;
			set => _outboundClaimTypeMap = value ?? throw new ArgumentNullException("value");
		}

		public override bool CanValidateToken => true;
		public override bool CanWriteToken => true;
		public override Type TokenType => typeof(JwtSecurityToken);

		/// <summary>Whether a text has the form of a signed token.</summary>
		public override bool CanReadToken(string token) => TokenHelpers.HasTokenForm(token, MaximumTokenSizeInBytes);

		public JwtSecurityToken ReadJwtToken(string token)
		{
			if (string.IsNullOrEmpty(token)) throw new ArgumentNullException("token");
			TokenHelpers.Split(token, MaximumTokenSizeInBytes);
			return new JwtSecurityToken(token);
		}

		public override SecurityToken ReadToken(string token) => ReadJwtToken(token);

		// ---- making tokens ----

		public override SecurityToken CreateToken(SecurityTokenDescriptor tokenDescriptor) => CreateJwtSecurityToken(tokenDescriptor);

		public virtual JwtSecurityToken CreateJwtSecurityToken(SecurityTokenDescriptor tokenDescriptor)
		{
			if (tokenDescriptor == null) throw new ArgumentNullException("tokenDescriptor");
			return Create(tokenDescriptor.Issuer, tokenDescriptor.Audience, tokenDescriptor.Subject, tokenDescriptor.NotBefore, tokenDescriptor.Expires, tokenDescriptor.IssuedAt,
				tokenDescriptor.SigningCredentials, tokenDescriptor.Claims, tokenDescriptor.TokenType);
		}

		public virtual JwtSecurityToken CreateJwtSecurityToken(string? issuer = null, string? audience = null, ClaimsIdentity? subject = null, DateTime? notBefore = null, DateTime? expires = null,
			DateTime? issuedAt = null, SigningCredentials? signingCredentials = null)
		{
			return Create(issuer, audience, subject, notBefore, expires, issuedAt, signingCredentials, null, null);
		}

		public virtual string CreateEncodedJwt(SecurityTokenDescriptor tokenDescriptor) => CreateJwtSecurityToken(tokenDescriptor).RawData;

		public virtual string CreateEncodedJwt(string? issuer, string? audience, ClaimsIdentity? subject, DateTime? notBefore, DateTime? expires, DateTime? issuedAt, SigningCredentials? signingCredentials)
		{
			return Create(issuer, audience, subject, notBefore, expires, issuedAt, signingCredentials, null, null).RawData;
		}

		/// <summary>
		/// A token of a description. Like .NET: missing times are now and now plus <see cref="TokenHandler.TokenLifetimeInMinutes"/>,
		/// and the claim types of .NET are replaced by the short names of tokens (<see cref="OutboundClaimTypeMap"/>).
		/// </summary>
		private JwtSecurityToken Create(string? issuer, string? audience, ClaimsIdentity? subject, DateTime? notBefore, DateTime? expires, DateTime? issuedAt,
			SigningCredentials? signingCredentials, IDictionary<string, object>? claimCollection, string? tokenType)
		{
			if (SetDefaultTimesOnTokenCreation && (!expires.HasValue || !issuedAt.HasValue || !notBefore.HasValue))
			{
				DateTime now = DateTime.UtcNow;
				if (!expires.HasValue) expires = now + TimeSpan.FromMinutes(TokenLifetimeInMinutes);
				if (!issuedAt.HasValue) issuedAt = now;
				if (!notBefore.HasValue) notBefore = now;
			}

			var payload = new JwtPayload();
			if (subject != null) TokenHelpers.AddClaims(payload, subject.Claims, _outboundClaimTypeMap);
			if (claimCollection != null)
			{
				foreach (KeyValuePair<string, object> pair in claimCollection)
				{
					string type = _outboundClaimTypeMap.TryGetValue(pair.Key, out string? mapped) ? mapped : pair.Key;
					payload[type] = pair.Value;
				}
			}

			// the rest in the order of the constructor of the payload
			var times = new JwtPayload(issuer, audience, null, notBefore, expires, issuedAt);
			foreach (KeyValuePair<string, object> pair in times)
			{
				if (pair.Key == "aud" && payload.ContainsKey("aud")) payload.AddClaim(new Claim("aud", audience!, ClaimValueTypes.String));
				else payload[pair.Key] = pair.Value;
			}

			var header = new JwtHeader(signingCredentials, null, tokenType);
			string rawHeader = header.Base64UrlEncode();
			string rawPayload = payload.Base64UrlEncode();
			string rawSignature = signingCredentials == null ? string.Empty : TokenHelpers.CreateSignature(rawHeader + "." + rawPayload, signingCredentials);
			return new JwtSecurityToken(header, payload, rawHeader, rawPayload, rawSignature);
		}

		/// <summary>The text of a token. A token with signing credentials is signed here; one that was read keeps its signature.</summary>
		public override string WriteToken(SecurityToken token)
		{
			if (token == null) throw new ArgumentNullException("token");

			var jwt = token as JwtSecurityToken;
			if (jwt == null) throw new ArgumentException("IDX12706: 'JwtSecurityTokenHandler' can only write SecurityTokens of type: 'System.IdentityModel.Tokens.Jwt.JwtSecurityToken', 'token' type is: '" + token.GetType() + "'.", "token");

			string encodedHeader = jwt.EncodedHeader;
			string encodedPayload = jwt.EncodedPayload;
			string signature = jwt.RawSignature;
			if (jwt.SigningCredentials != null) signature = TokenHelpers.CreateSignature(encodedHeader + "." + encodedPayload, jwt.SigningCredentials);
			return encodedHeader + "." + encodedPayload + "." + signature;
		}

		// ---- checking tokens ----

		/// <summary>
		/// Checks a token (signature, times, audience, issuer) and returns who it is about. Throws the
		/// SecurityTokenException that says what is wrong; a text that is no token is an ArgumentException
		/// (SecurityTokenMalformedException when it has not three parts).
		/// </summary>
		public override ClaimsPrincipal ValidateToken(string token, TokenValidationParameters validationParameters, out SecurityToken validatedToken)
		{
			if (validationParameters == null) throw new ArgumentNullException("validationParameters");

			string[] parts = TokenHelpers.Split(token, MaximumTokenSizeInBytes);
			var jwt = new JwtSecurityToken(token);
			string issuer = TokenHelpers.Validate(token, parts, jwt.Header, jwt.Payload, jwt, validationParameters, out SecurityKey? key);
			jwt.SigningKey = key;

			ClaimsIdentity identity = TokenHelpers.CreateIdentity(jwt.Claims, issuer, validationParameters, _mapInboundClaims ? _inboundClaimTypeMap : null);
			validatedToken = jwt;
			return new ClaimsPrincipal(identity);
		}

		/// <summary>Like <see cref="ValidateToken"/>, with what is wrong in the result instead of thrown.</summary>
		public override Task<TokenValidationResult> ValidateTokenAsync(string token, TokenValidationParameters validationParameters)
		{
			var result = new TokenValidationResult();
			try
			{
				ClaimsPrincipal principal = ValidateToken(token, validationParameters, out SecurityToken validated);
				result.ClaimsIdentity = (ClaimsIdentity)principal.Identity!;
				result.SecurityToken = validated;
				result.Issuer = validated.Issuer;
				result.TokenType = ((JwtSecurityToken)validated).Header.Typ;
				result.IsValid = true;
			}
			catch (Exception error)
			{
				result.Exception = error;
			}
			return Task.FromResult(result);
		}

		public override Task<TokenValidationResult> ValidateTokenAsync(SecurityToken token, TokenValidationParameters validationParameters)
		{
			var jwt = token as JwtSecurityToken;
			if (jwt == null || jwt.RawData.Length == 0) throw new ArgumentException("IDX12707: The token is not a JwtSecurityToken that was read from a text.", "token");
			return ValidateTokenAsync(jwt.RawData, validationParameters);
		}
	}
}

namespace Microsoft.IdentityModel.JsonWebTokens
{
	/// <summary>The names of the claims every JSON Web Token knows.</summary>
	public struct JwtRegisteredClaimNames
	{
		public const string Actort = "actort";
		public const string Acr = "acr";
		public const string Amr = "amr";
		public const string Aud = "aud";
		public const string AuthTime = "auth_time";
		public const string Azp = "azp";
		public const string Birthdate = "birthdate";
		public const string CHash = "c_hash";
		public const string AtHash = "at_hash";
		public const string Email = "email";
		public const string Exp = "exp";
		public const string Gender = "gender";
		public const string FamilyName = "family_name";
		public const string GivenName = "given_name";
		public const string Iat = "iat";
		public const string Iss = "iss";
		public const string Jti = "jti";
		public const string Name = "name";
		public const string NameId = "nameid";
		public const string Nonce = "nonce";
		public const string Nbf = "nbf";
		public const string PhoneNumber = "phone_number";
		public const string PhoneNumberVerified = "phone_number_verified";
		public const string Prn = "prn";
		public const string Sid = "sid";
		public const string Sub = "sub";
		public const string Typ = "typ";
		public const string UniqueName = "unique_name";
		public const string Website = "website";
	}

	/// <summary>A JSON Web Token that was read from its text.</summary>
	public class JsonWebToken : SecurityToken
	{
		private readonly Dictionary<string, object> _header = new Dictionary<string, object>();
		private readonly Dictionary<string, object> _payload = new Dictionary<string, object>();

		/// <summary>Reads a token: 'header.payload.signature'. Nothing is checked.</summary>
		public JsonWebToken(string jwtEncodedString)
		{
			if (string.IsNullOrEmpty(jwtEncodedString)) throw new ArgumentNullException("jwtEncodedString");

			string[] parts = TokenHelpers.Split(jwtEncodedString, int.MaxValue);
			try
			{
				TokenHelpers.Decode(parts[0], "header", _header);
				TokenHelpers.Decode(parts[1], "payload", _payload);
			}
			catch (ArgumentException error)
			{
				throw new SecurityTokenMalformedException("IDX14102: Unable to decode the header or the payload of the token as Base64Url encoded JSON.", error);
			}

			EncodedToken = jwtEncodedString;
			EncodedHeader = parts[0];
			EncodedPayload = parts[1];
			EncodedSignature = parts[2];
		}

		internal Dictionary<string, object> HeaderValues => _header;
		internal Dictionary<string, object> PayloadValues => _payload;

		public string EncodedToken { get; }
		public string EncodedHeader { get; }
		public string EncodedPayload { get; }
		public string EncodedSignature { get; }

		public string Alg => TokenHelpers.String(_header, "alg") ?? string.Empty;
		public string Cty => TokenHelpers.String(_header, "cty") ?? string.Empty;
		public string Kid => TokenHelpers.String(_header, "kid") ?? string.Empty;
		public string Typ => TokenHelpers.String(_header, "typ") ?? string.Empty;

		public override string Id => TokenHelpers.String(_payload, "jti") ?? string.Empty;
		public override string Issuer => TokenHelpers.String(_payload, "iss") ?? string.Empty;
		public IEnumerable<string> Audiences => TokenHelpers.Strings(_payload, "aud");
		public string Subject => TokenHelpers.String(_payload, "sub") ?? string.Empty;
		public string Actor => TokenHelpers.String(_payload, "actort") ?? string.Empty;
		public string Azp => TokenHelpers.String(_payload, "azp") ?? string.Empty;

		public DateTime IssuedAt => TokenHelpers.Time(_payload, "iat") ?? DateTime.MinValue;
		public override DateTime ValidFrom => TokenHelpers.Time(_payload, "nbf") ?? DateTime.MinValue;
		public override DateTime ValidTo => TokenHelpers.Time(_payload, "exp") ?? DateTime.MinValue;

		public override SecurityKey? SecurityKey => null;

		/// <summary>The key that made the signature, once a handler has checked it.</summary>
		public override SecurityKey? SigningKey { get; set; }

		/// <summary>What the payload says as claims: a list is a claim for each of its values.</summary>
		public virtual IEnumerable<Claim> Claims
		{
			get
			{
				var claims = new List<Claim>();
				string issuer = Issuer.Length != 0 ? Issuer : ClaimsIdentity.DefaultIssuer;
				foreach (KeyValuePair<string, object> pair in _payload) TokenHelpers.AddClaimsOf(claims, pair.Key, pair.Value, issuer);
				return claims;
			}
		}

		/// <summary>The first claim with a name; ArgumentException when there is none.</summary>
		public Claim GetClaim(string key)
		{
			if (!TryGetClaim(key, out Claim claim)) throw new ArgumentException("IDX14304: Claim with name '" + key + "' does not exist in the JsonClaimSet.");
			return claim;
		}

		public bool TryGetClaim(string key, out Claim value)
		{
			value = null!;
			if (key == null || !_payload.TryGetValue(key, out object? found)) return false;

			var claims = new List<Claim>();
			TokenHelpers.AddClaimsOf(claims, key, found, Issuer.Length != 0 ? Issuer : ClaimsIdentity.DefaultIssuer);
			if (claims.Count == 0) return false;
			value = claims[0];
			return true;
		}

		/// <summary>
		/// A value of the payload as a type. Deviation from .NET, which converts with its JSON serializer: the
		/// types are string, int, long, double, bool, DateTime (of seconds since 1970), lists of strings and object.
		/// </summary>
		public T GetPayloadValue<T>(string key)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (!_payload.TryGetValue(key, out object? found)) throw new ArgumentException("IDX14304: Claim with name '" + key + "' does not exist in the JsonClaimSet.");
			if (!TokenHelpers.TryConvert(found, out T result)) throw new ArgumentException("IDX14305: Unable to convert the '" + key + "' json property to the following type: '" + typeof(T) + "'.");
			return result;
		}

		public bool TryGetPayloadValue<T>(string key, out T value)
		{
			value = default!;
			return key != null && _payload.TryGetValue(key, out object? found) && TokenHelpers.TryConvert(found, out value);
		}

		public T GetHeaderValue<T>(string key)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (!_header.TryGetValue(key, out object? found)) throw new ArgumentException("IDX14304: Claim with name '" + key + "' does not exist in the header.");
			if (!TokenHelpers.TryConvert(found, out T result)) throw new ArgumentException("IDX14305: Unable to convert the '" + key + "' json property to the following type: '" + typeof(T) + "'.");
			return result;
		}

		public bool TryGetHeaderValue<T>(string key, out T value)
		{
			value = default!;
			return key != null && _header.TryGetValue(key, out object? found) && TokenHelpers.TryConvert(found, out value);
		}

		public override string ToString() => EncodedToken;
	}

	/// <summary>
	/// Makes, reads and checks JSON Web Tokens; the handler ASP.NET Core checks bearer tokens with. Checking
	/// never throws for a token that is refused: the result says what is wrong.
	/// </summary>
	public class JsonWebTokenHandler : TokenHandler
	{
		public const string ShortClaimTypeProperty = TokenHelpers.ShortClaimTypeProperty;

		/// <summary>The claim types for the short names of tokens that new handlers start with.</summary>
		public static IDictionary<string, string> DefaultInboundClaimTypeMap = TokenHelpers.CreateInboundClaimTypeMap();

		/// <summary>Like .NET, this handler leaves the names of claims as they are unless told otherwise.</summary>
		public static bool DefaultMapInboundClaims = false;

		private IDictionary<string, string> _inboundClaimTypeMap;
		private bool _mapInboundClaims = DefaultMapInboundClaims;

		public JsonWebTokenHandler()
		{
			_inboundClaimTypeMap = new Dictionary<string, string>(DefaultInboundClaimTypeMap);
		}

		public Type TokenType => typeof(JsonWebToken);

		public bool MapInboundClaims
		{
			get => _mapInboundClaims;
			set => _mapInboundClaims = value;
		}

		public IDictionary<string, string> InboundClaimTypeMap
		{
			get => _inboundClaimTypeMap;
			set => _inboundClaimTypeMap = value ?? throw new ArgumentNullException("value");
		}

		public virtual bool CanValidateToken => true;

		public virtual bool CanReadToken(string token) => TokenHelpers.HasTokenForm(token, MaximumTokenSizeInBytes);

		public virtual JsonWebToken ReadJsonWebToken(string token)
		{
			if (string.IsNullOrEmpty(token)) throw new ArgumentNullException("token");
			if (token.Length > MaximumTokenSizeInBytes) throw new ArgumentException("IDX10209: Token has length: '" + token.Length + "' which is larger than the MaximumTokenSizeInBytes: '" + MaximumTokenSizeInBytes + "'.");
			return new JsonWebToken(token);
		}

		public override SecurityToken ReadToken(string token) => ReadJsonWebToken(token);

		/// <summary>
		/// The text of a token of a description. Like .NET, the payload starts with the audience, the issuer and
		/// the times that are given, followed by the claims (the dictionary first, then the ones of the subject
		/// that it has not), and by the times that were not given (now, for <see cref="TokenHandler.TokenLifetimeInMinutes"/>).
		/// The names of claims are written as they are.
		/// </summary>
		public virtual string CreateToken(SecurityTokenDescriptor tokenDescriptor)
		{
			if (tokenDescriptor == null) throw new ArgumentNullException("tokenDescriptor");

			var header = new Dictionary<string, object>();
			SigningCredentials? credentials = tokenDescriptor.SigningCredentials;
			header["alg"] = credentials == null ? SecurityAlgorithms.None : TokenHelpers.AlgorithmName(credentials.Algorithm);
			if (credentials != null && !string.IsNullOrEmpty(credentials.Key.KeyId)) header["kid"] = credentials.Key.KeyId!;
			header["typ"] = string.IsNullOrEmpty(tokenDescriptor.TokenType) ? "JWT" : tokenDescriptor.TokenType!;
			if (tokenDescriptor.AdditionalHeaderClaims != null)
			{
				foreach (KeyValuePair<string, object> pair in tokenDescriptor.AdditionalHeaderClaims)
				{
					if (header.ContainsKey(pair.Key)) throw new SecurityTokenException("IDX14116: 'AdditionalHeaderClaims' must not contain the header claim '" + pair.Key + "'; it is added by default.");
					header[pair.Key] = pair.Value;
				}
			}

			var payload = new Dictionary<string, object>();
			if (!string.IsNullOrEmpty(tokenDescriptor.Audience)) payload["aud"] = tokenDescriptor.Audience!;
			if (!string.IsNullOrEmpty(tokenDescriptor.Issuer)) payload["iss"] = tokenDescriptor.Issuer!;
			if (tokenDescriptor.Expires.HasValue) payload["exp"] = EpochTime.GetIntDate(tokenDescriptor.Expires.Value);
			if (tokenDescriptor.IssuedAt.HasValue) payload["iat"] = EpochTime.GetIntDate(tokenDescriptor.IssuedAt.Value);
			if (tokenDescriptor.NotBefore.HasValue) payload["nbf"] = EpochTime.GetIntDate(tokenDescriptor.NotBefore.Value);

			if (tokenDescriptor.Claims != null)
			{
				foreach (KeyValuePair<string, object> pair in tokenDescriptor.Claims)
				{
					if (!payload.ContainsKey(pair.Key)) payload[pair.Key] = pair.Value;
				}
			}
			if (tokenDescriptor.Subject != null)
			{
				var ofSubject = new Dictionary<string, object>();
				TokenHelpers.AddClaims(ofSubject, tokenDescriptor.Subject.Claims, null);
				foreach (KeyValuePair<string, object> pair in ofSubject)
				{
					if (!payload.ContainsKey(pair.Key)) payload[pair.Key] = pair.Value;
				}
			}

			if (SetDefaultTimesOnTokenCreation)
			{
				DateTime now = DateTime.UtcNow;
				if (!payload.ContainsKey("exp")) payload["exp"] = EpochTime.GetIntDate(now + TimeSpan.FromMinutes(TokenLifetimeInMinutes));
				if (!payload.ContainsKey("iat")) payload["iat"] = EpochTime.GetIntDate(now);
				if (!payload.ContainsKey("nbf")) payload["nbf"] = EpochTime.GetIntDate(now);
			}

			string text = Base64UrlEncoder.Encode(TokenHelpers.WriteObject(header)) + "." + Base64UrlEncoder.Encode(TokenHelpers.WriteObject(payload));
			return text + "." + (credentials == null ? string.Empty : TokenHelpers.CreateSignature(text, credentials));
		}

		/// <summary>Checks a token: signature, times, audience, issuer. The result has the identity, or the exception that says what is wrong.</summary>
		public override Task<TokenValidationResult> ValidateTokenAsync(string token, TokenValidationParameters validationParameters)
		{
			if (string.IsNullOrEmpty(token)) return Task.FromResult(new TokenValidationResult { Exception = new ArgumentNullException("token") });
			if (validationParameters == null) return Task.FromResult(new TokenValidationResult { Exception = new ArgumentNullException("validationParameters") });

			var result = new TokenValidationResult();
			try
			{
				if (token.Length > MaximumTokenSizeInBytes)
				{
					throw new ArgumentException("IDX10209: Token has length: '" + token.Length + "' which is larger than the MaximumTokenSizeInBytes: '" + MaximumTokenSizeInBytes + "'.");
				}

				string[] parts = TokenHelpers.Split(token, int.MaxValue);
				var jwt = new JsonWebToken(token);
				string issuer = TokenHelpers.Validate(token, parts, jwt.HeaderValues, jwt.PayloadValues, jwt, validationParameters, out SecurityKey? key);
				jwt.SigningKey = key;

				result.ClaimsIdentity = TokenHelpers.CreateIdentity(jwt.Claims, issuer, validationParameters, _mapInboundClaims ? _inboundClaimTypeMap : null);
				result.SecurityToken = jwt;
				result.Issuer = issuer;
				result.TokenType = jwt.Typ;
				result.IsValid = true;
			}
			catch (Exception error)
			{
				result.Exception = error;
			}
			return Task.FromResult(result);
		}

		public override Task<TokenValidationResult> ValidateTokenAsync(SecurityToken token, TokenValidationParameters validationParameters)
		{
			var jwt = token as JsonWebToken;
			if (jwt == null) return Task.FromResult(new TokenValidationResult { Exception = new ArgumentException("IDX14100: The token is not a JsonWebToken.", "token") });
			return ValidateTokenAsync(jwt.EncodedToken, validationParameters);
		}
	}
}
