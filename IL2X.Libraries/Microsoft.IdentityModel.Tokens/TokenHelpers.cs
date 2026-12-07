using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Microsoft.IdentityModel.Tokens
{
	/// <summary>The types of the values of claims that are JSON.</summary>
	public static class JsonClaimValueTypes
	{
		public const string Json = "JSON";
		public const string JsonArray = "JSON_ARRAY";
		public const string JsonNull = "JSON_NULL";
	}

	/// <summary>What the two handlers of JSON Web Tokens share: the JSON of headers and payloads, signatures and the checks.</summary>
	internal static class TokenHelpers
	{
		internal const string ShortClaimTypeProperty = "http://schemas.xmlsoap.org/ws/2005/05/identity/claimproperties/ShortTypeName";

		/// <summary>
		/// The claim types of .NET for the short names tokens use. Deviation from .NET: the table has the names of
		/// OpenID Connect and of JWT; the ones of ADFS and of Windows accounts (about sixty more) are not here.
		/// </summary>
		internal static Dictionary<string, string> CreateInboundClaimTypeMap()
		{
			return new Dictionary<string, string>
			{
				["actort"] = ClaimTypes.Actor,
				["birthdate"] = ClaimTypes.DateOfBirth,
				["email"] = ClaimTypes.Email,
				["family_name"] = ClaimTypes.Surname,
				["gender"] = ClaimTypes.Gender,
				["given_name"] = ClaimTypes.GivenName,
				["nameid"] = ClaimTypes.NameIdentifier,
				["sub"] = ClaimTypes.NameIdentifier,
				["website"] = ClaimTypes.Webpage,
				["unique_name"] = ClaimTypes.Name,
				["oid"] = "http://schemas.microsoft.com/identity/claims/objectidentifier",
				["scp"] = "http://schemas.microsoft.com/identity/claims/scope",
				["tid"] = "http://schemas.microsoft.com/identity/claims/tenantid",
				["acr"] = "http://schemas.microsoft.com/claims/authnclassreference",
				["amr"] = "http://schemas.microsoft.com/claims/authnmethodsreferences",
				["authmethod"] = ClaimTypes.AuthenticationMethod,
				["idp"] = "http://schemas.microsoft.com/identity/claims/identityprovider",
				["role"] = ClaimTypes.Role,
				["roles"] = ClaimTypes.Role,
				["upn"] = ClaimTypes.Upn,
				["winaccountname"] = ClaimTypes.WindowsAccountName,
				["primarysid"] = ClaimTypes.PrimarySid,
				["primarygroupsid"] = ClaimTypes.PrimaryGroupSid,
				["groupsid"] = ClaimTypes.GroupSid
			};
		}

		/// <summary>The other way around: the short names for the claim types of .NET.</summary>
		internal static Dictionary<string, string> CreateOutboundClaimTypeMap()
		{
			var map = new Dictionary<string, string>();
			foreach (KeyValuePair<string, string> pair in CreateInboundClaimTypeMap())
			{
				if (!map.ContainsKey(pair.Value)) map.Add(pair.Value, pair.Key);
			}
			return map;
		}

		// ---- claims and the values of JSON ----

		internal static string Text(object? value)
		{
			if (value == null) return string.Empty;
			if (value is string text) return text;
			if (value is bool flag) return flag ? "true" : "false";
			if (value is int number) return number.ToString(CultureInfo.InvariantCulture);
			if (value is long big) return big.ToString(CultureInfo.InvariantCulture);
			if (value is double real) return real.ToString(CultureInfo.InvariantCulture);
			if (value is DateTime time) return time.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
			if (value is JsonElement element) return element.ValueKind == JsonValueKind.String ? element.GetString()! : element.GetRawText();
			return value.ToString() ?? string.Empty;
		}

		/// <summary>The value of a claim as the type its value type names; the text when it is not that.</summary>
		internal static object? ClaimValue(Claim claim)
		{
			string type = claim.ValueType;
			string value = claim.Value;
			if (type == ClaimValueTypes.String) return value;

			if (type == ClaimValueTypes.Boolean)
			{
				if (bool.TryParse(value, out bool flag)) return flag;
			}
			else if (type == ClaimValueTypes.Integer || type == ClaimValueTypes.Integer32)
			{
				if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)) return number;
			}
			else if (type == ClaimValueTypes.Integer64)
			{
				if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long big)) return big;
			}
			else if (type == ClaimValueTypes.Double)
			{
				if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double real)) return real;
			}
			else if (type == JsonClaimValueTypes.JsonNull)
			{
				return null;
			}
			else if (type == JsonClaimValueTypes.Json || type == JsonClaimValueTypes.JsonArray)
			{
				try
				{
					using JsonDocument document = JsonDocument.Parse(value);
					return FromJson(document.RootElement, false);
				}
				catch (JsonException)
				{
				}
			}
			return value;
		}

		/// <summary>Adds claims to the values of a payload: a type that occurs more than once gets a list.</summary>
		internal static void AddClaims(IDictionary<string, object> target, IEnumerable<Claim> claims, IDictionary<string, string>? typeMap)
		{
			foreach (Claim claim in claims)
			{
				if (claim == null) continue;

				string type = claim.Type;
				if (typeMap != null && typeMap.TryGetValue(type, out string? mapped)) type = mapped;

				object? value = ClaimValue(claim);
				if (target.TryGetValue(type, out object? existing))
				{
					var values = existing as List<object>;
					if (values == null)
					{
						values = new List<object> { existing };
						target[type] = values;
					}
					values.Add(value!);
				}
				else
				{
					target[type] = value!;
				}
			}
		}

		/// <summary>A value of JSON as an object: text, a bool, an int, long or double, a list, or the element itself for an object.</summary>
		internal static object? FromJson(JsonElement element, bool time)
		{
			switch (element.ValueKind)
			{
				case JsonValueKind.String: return element.GetString();
				case JsonValueKind.True: return true;
				case JsonValueKind.False: return false;
				case JsonValueKind.Null: return null;
				case JsonValueKind.Number:
					if (!time && element.TryGetInt32(out int number)) return number;
					if (element.TryGetInt64(out long big)) return big;
					return element.GetDouble();
				case JsonValueKind.Array:
				{
					var list = new List<object>();
					foreach (JsonElement item in element.EnumerateArray()) list.Add(FromJson(item, false)!);
					return list;
				}
				default:
					return element.Clone();
			}
		}

		/// <summary>The values of a JSON object in their order. The times of a token (exp, nbf, iat) are longs like in .NET.</summary>
		internal static void ReadObject(byte[] utf8Json, IDictionary<string, object> target)
		{
			using JsonDocument document = JsonDocument.Parse(new ReadOnlyMemory<byte>(utf8Json));
			if (document.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("The JSON of a token is an object.");

			foreach (JsonProperty property in document.RootElement.EnumerateObject())
			{
				string name = property.Name;
				bool time = name == "exp" || name == "nbf" || name == "iat";
				target[name] = FromJson(property.Value, time)!;
			}
		}

		internal static void WriteValue(Utf8JsonWriter writer, object? value)
		{
			if (value == null) writer.WriteNullValue();
			else if (value is string text) writer.WriteStringValue(text);
			else if (value is bool flag) writer.WriteBooleanValue(flag);
			else if (value is int number) writer.WriteNumberValue(number);
			else if (value is long big) writer.WriteNumberValue(big);
			else if (value is double real) writer.WriteNumberValue(real);
			else if (value is float single) writer.WriteNumberValue(single);
			else if (value is uint unsigned) writer.WriteNumberValue(unsigned);
			else if (value is ulong unsignedBig) writer.WriteNumberValue(unsignedBig);
			else if (value is short small) writer.WriteNumberValue(small);
			else if (value is byte tiny) writer.WriteNumberValue(tiny);
			else if (value is DateTime time) writer.WriteStringValue(time.ToUniversalTime());
			else if (value is JsonElement element) element.WriteTo(writer);
			else if (value is IDictionary<string, object> values)
			{
				writer.WriteStartObject();
				foreach (KeyValuePair<string, object> pair in values)
				{
					writer.WritePropertyName(pair.Key);
					WriteValue(writer, pair.Value);
				}
				writer.WriteEndObject();
			}
			else if (value is IEnumerable items)
			{
				writer.WriteStartArray();
				foreach (object? item in items) WriteValue(writer, item);
				writer.WriteEndArray();
			}
			else
			{
				writer.WriteStringValue(value.ToString());
			}
		}

		/// <summary>A JSON object of names and values, written like .NET writes tokens: only what JSON requires is escaped.</summary>
		internal static byte[] WriteObject(IEnumerable<KeyValuePair<string, object>> values)
		{
			var buffer = new System.Buffers.ArrayBufferWriter<byte>();
			using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
			{
				writer.WriteStartObject();
				foreach (KeyValuePair<string, object> pair in values)
				{
					writer.WritePropertyName(pair.Key);
					WriteValue(writer, pair.Value);
				}
				writer.WriteEndObject();
			}
			return buffer.WrittenSpan.ToArray();
		}

		/// <summary>The claims a value of a payload stands for.</summary>
		internal static void AddClaimsOf(List<Claim> claims, string type, object? value, string issuer)
		{
			if (value == null) claims.Add(new Claim(type, string.Empty, JsonClaimValueTypes.JsonNull, issuer, issuer));
			else if (value is string text) claims.Add(new Claim(type, text, ClaimValueTypes.String, issuer, issuer));
			else if (value is bool) claims.Add(new Claim(type, Text(value), ClaimValueTypes.Boolean, issuer, issuer));
			else if (value is int) claims.Add(new Claim(type, Text(value), ClaimValueTypes.Integer32, issuer, issuer));
			else if (value is long) claims.Add(new Claim(type, Text(value), ClaimValueTypes.Integer64, issuer, issuer));
			else if (value is double) claims.Add(new Claim(type, Text(value), ClaimValueTypes.Double, issuer, issuer));
			else if (value is DateTime) claims.Add(new Claim(type, Text(value), ClaimValueTypes.DateTime, issuer, issuer));
			else if (value is JsonElement element)
			{
				claims.Add(new Claim(type, element.GetRawText(), element.ValueKind == JsonValueKind.Array ? JsonClaimValueTypes.JsonArray : JsonClaimValueTypes.Json, issuer, issuer));
			}
			else if (value is List<object> list)
			{
				foreach (object? item in list) AddClaimsOf(claims, type, item, issuer);
			}
			else
			{
				claims.Add(new Claim(type, Text(value), ClaimValueTypes.String, issuer, issuer));
			}
		}

		/// <summary>A value of a header or payload as the type that is asked for.</summary>
		internal static bool TryConvert<T>(object? value, out T result)
		{
			if (value is T typed)
			{
				result = typed;
				return true;
			}

			object? converted = null;
			Type type = typeof(T);
			if (value != null)
			{
				if (type == typeof(string))
				{
					converted = Text(value);
				}
				else if (type == typeof(int) || type == typeof(int?))
				{
					if (value is long big && big >= int.MinValue && big <= int.MaxValue) converted = (int)big;
					else if (value is string text && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)) converted = number;
				}
				else if (type == typeof(long) || type == typeof(long?))
				{
					if (value is int number) converted = (long)number;
					else if (value is string text && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long big)) converted = big;
				}
				else if (type == typeof(double) || type == typeof(double?))
				{
					if (value is int number) converted = (double)number;
					else if (value is long big) converted = (double)big;
				}
				else if (type == typeof(bool) || type == typeof(bool?))
				{
					if (value is string text && bool.TryParse(text, out bool flag)) converted = flag;
				}
				else if (type == typeof(DateTime) || type == typeof(DateTime?))
				{
					if (value is int number) converted = EpochTime.DateTime(number);
					else if (value is long big) converted = EpochTime.DateTime(big);
				}
				else if (type == typeof(string[]) || type == typeof(List<string>) || type == typeof(IList<string>) || type == typeof(IEnumerable<string>))
				{
					var texts = new List<string>();
					if (value is List<object> list)
					{
						foreach (object? item in list) texts.Add(Text(item));
					}
					else
					{
						texts.Add(Text(value));
					}
					converted = type == typeof(string[]) ? texts.ToArray() : texts;
				}
				else if (type == typeof(object))
				{
					converted = value;
				}
			}

			if (converted != null)
			{
				result = (T)converted;
				return true;
			}
			result = default!;
			return false;
		}

		internal static DateTime? Time(IDictionary<string, object> payload, string name)
		{
			if (!payload.TryGetValue(name, out object? value) || value == null) return null;
			if (value is long big) return EpochTime.DateTime(big);
			if (value is int number) return EpochTime.DateTime(number);
			if (value is double real) return EpochTime.DateTime((long)real);
			if (value is string text && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed)) return EpochTime.DateTime(parsed);
			return null;
		}

		internal static string? String(IDictionary<string, object> values, string name)
		{
			if (!values.TryGetValue(name, out object? value) || value == null) return null;
			return value is string text ? text : value is List<object> list ? (list.Count != 0 ? Text(list[0]) : null) : Text(value);
		}

		internal static List<string> Strings(IDictionary<string, object> values, string name)
		{
			var result = new List<string>();
			if (!values.TryGetValue(name, out object? value) || value == null) return result;

			if (value is List<object> list)
			{
				foreach (object? item in list) result.Add(Text(item));
			}
			else
			{
				result.Add(Text(value));
			}
			return result;
		}

		// ---- the text of a token ----

		/// <summary>The three parts of a signed token (JWS): header, payload, signature.</summary>
		internal static string[] Split(string token, int maximumSize)
		{
			if (token == null) throw new ArgumentNullException("token");
			if (token.Length == 0 || string.IsNullOrWhiteSpace(token)) throw new ArgumentNullException("token");
			if (token.Length > maximumSize) throw new ArgumentException("IDX10209: Token has length: '" + token.Length + "' which is larger than the MaximumTokenSizeInBytes: '" + maximumSize + "'.");

			string[] parts = token.Split('.');
			if (parts.Length == 5) throw new SecurityTokenMalformedException("IDX14100: The token is an encrypted token (JWE), which is not supported; only signed tokens (JWS) are.");
			if (parts.Length != 3)
			{
				throw new SecurityTokenMalformedException("IDX14100: JWT is not well formed, there are no dots (.).\nThe token needs to be in JWS or JWE Compact Serialization Format. "
					+ "(JWS): 'EncodedHeader.EncodedPayload.EncodedSignature'. (JWE): 'EncodedProtectedHeader.EncodedEncryptedKey.EncodedInitializationVector.EncodedCiphertext.EncodedAuthenticationTag'.");
			}
			return parts;
		}

		/// <summary>Whether a text has the form of a signed token: three parts of Base64 characters, the last one may be empty.</summary>
		internal static bool HasTokenForm(string? token, int maximumSize)
		{
			if (string.IsNullOrWhiteSpace(token) || token!.Length > maximumSize) return false;

			int dots = 0;
			int length = 0;
			for (int i = 0; i != token.Length; ++i)
			{
				char c = token[i];
				if (c == '.')
				{
					if (length == 0) return false;
					++dots;
					length = 0;
				}
				else if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
				{
					++length;
				}
				else
				{
					return false;
				}
			}
			return dots == 2;
		}

		/// <summary>The values of the header or the payload of a token: Base64 of the JSON of an object.</summary>
		internal static void Decode(string part, string what, IDictionary<string, object> target)
		{
			try
			{
				ReadObject(Base64UrlEncoder.DecodeBytes(part), target);
			}
			catch (Exception error) when (error is FormatException || error is JsonException || error is InvalidOperationException)
			{
				throw new ArgumentException("IDX12729: Unable to decode the " + what + " '" + part + "' as Base64Url encoded string.", error);
			}
		}

		// ---- signatures ----

		/// <summary>The short name of an algorithm ("HS256") for the long one XML signatures use.</summary>
		internal static string AlgorithmName(string algorithm)
		{
			switch (algorithm)
			{
				case SecurityAlgorithms.HmacSha256Signature: return SecurityAlgorithms.HmacSha256;
				case SecurityAlgorithms.HmacSha384Signature: return SecurityAlgorithms.HmacSha384;
				case SecurityAlgorithms.HmacSha512Signature: return SecurityAlgorithms.HmacSha512;
				default: return algorithm;
			}
		}

		private static int MinimumKeySize(string algorithm)
		{
			switch (algorithm)
			{
				case SecurityAlgorithms.HmacSha256: return 256;
				case SecurityAlgorithms.HmacSha384: return 384;
				case SecurityAlgorithms.HmacSha512: return 512;
				default: return 0;
			}
		}

		/// <summary>
		/// The signature of some bytes. Like .NET, a key that is shorter than the hash of the algorithm is refused
		/// (ArgumentOutOfRangeException); any algorithm but the HMAC ones is not supported here.
		/// </summary>
		internal static byte[] Sign(SecurityKey key, string algorithm, byte[] data)
		{
			string name = AlgorithmName(algorithm);
			int minimum = MinimumKeySize(name);
			var symmetric = key as SymmetricSecurityKey;
			if (minimum == 0 || symmetric == null)
			{
				throw new NotSupportedException("IDX10634: Unable to create the SignatureProvider.\nAlgorithm: '" + algorithm + "', SecurityKey: '" + key
					+ "'\n is not supported. Signatures are HMAC SHA-256, SHA-384 and SHA-512 with a SymmetricSecurityKey.");
			}
			if (symmetric.KeySize < minimum)
			{
				throw new ArgumentOutOfRangeException("keyBytes", "IDX10720: Unable to create KeyedHashAlgorithm for algorithm '" + name + "', the key size must be greater than: '"
					+ minimum + "' bits, key has '" + symmetric.KeySize + "' bits.");
			}

			byte[] bytes = symmetric.Bytes;
			if (name == SecurityAlgorithms.HmacSha256) return HMACSHA256.HashData(bytes, data);
			if (name == SecurityAlgorithms.HmacSha384) return HMACSHA384.HashData(bytes, data);
			return HMACSHA512.HashData(bytes, data);
		}

		internal static string CreateSignature(string encodedHeaderAndPayload, SigningCredentials credentials)
		{
			return Base64UrlEncoder.Encode(Sign(credentials.Key, credentials.Algorithm, Encoding.UTF8.GetBytes(encodedHeaderAndPayload)));
		}

		private static bool IsSignedWith(SecurityKey key, string algorithm, byte[] data, byte[] signature, TokenValidationParameters parameters)
		{
			if (parameters.ValidAlgorithms != null)
			{
				bool listed = false;
				bool any = false;
				foreach (string valid in parameters.ValidAlgorithms)
				{
					any = true;
					if (valid == algorithm) listed = true;
				}
				if (any && !listed) return false;
			}

			try
			{
				return CryptographicOperations.FixedTimeEquals(Sign(key, algorithm, data), signature);
			}
			catch (Exception error) when (error is NotSupportedException || error is ArgumentOutOfRangeException)
			{
				// a key that cannot make signatures of this algorithm did not make this one
				return false;
			}
		}

		/// <summary>
		/// The keys of a list. Programs write 'IssuerSigningKeys = new[] { key }', which is an array of the class
		/// of the key (SymmetricSecurityKey[]) used as IEnumerable&lt;SecurityKey&gt;. IL2X has no variance of generic
		/// interfaces (see CMethodEmitter.TypeCheck), so the list is read as the IEnumerable every list is.
		/// </summary>
		internal static void AddKeys(List<SecurityKey> target, System.Collections.IEnumerable keys)
		{
			foreach (object? key in keys)
			{
				if (key is SecurityKey known) target.Add(known);
			}
		}

		/// <summary>
		/// Finds the key that made the signature of a token. Like .NET: keys with the name the token carries are
		/// tried first; when none of the keys made it, the exception says so (the key was not found), and only
		/// when a key with the name of the token did not make it the signature is called invalid.
		/// </summary>
		internal static SecurityKey? ValidateSignature(string token, string[] parts, string? algorithm, string? kid, SecurityToken securityToken, TokenValidationParameters parameters)
		{
			if (parts[2].Length == 0)
			{
				if (parameters.RequireSignedTokens) throw new SecurityTokenInvalidSignatureException("IDX10504: Unable to validate signature, token does not have a signature: '" + token + "'.");
				return null;
			}

			var keys = new List<SecurityKey>();
			if (parameters.IssuerSigningKeyResolver != null)
			{
				IEnumerable<SecurityKey>? resolved = parameters.IssuerSigningKeyResolver(token, securityToken, kid ?? string.Empty, parameters);
				if (resolved != null) AddKeys(keys, resolved);
			}
			else
			{
				if (parameters.IssuerSigningKey != null) keys.Add(parameters.IssuerSigningKey);
				if (parameters.IssuerSigningKeys != null) AddKeys(keys, parameters.IssuerSigningKeys);
			}
			if (keys.Count == 0) throw new SecurityTokenSignatureKeyNotFoundException("IDX10500: Signature validation failed. No security keys were provided to validate the signature.");

			byte[] signature;
			try
			{
				signature = Base64UrlEncoder.DecodeBytes(parts[2]);
			}
			catch (FormatException)
			{
				signature = new byte[0];
			}
			byte[] data = Encoding.UTF8.GetBytes(parts[0] + "." + parts[1]);
			string name = algorithm ?? string.Empty;

			bool named = false;
			if (!string.IsNullOrEmpty(kid))
			{
				foreach (SecurityKey key in keys)
				{
					if (key == null || key.KeyId != kid) continue;
					named = true;
					if (IsSignedWith(key, name, data, signature, parameters)) return key;
				}
			}

			if (!named || parameters.TryAllIssuerSigningKeys)
			{
				foreach (SecurityKey key in keys)
				{
					if (key == null || (named && key.KeyId == kid)) continue;
					if (IsSignedWith(key, name, data, signature, parameters)) return key;
				}
			}

			if (named) throw new SecurityTokenInvalidSignatureException("IDX10511: Signature validation failed. Keys tried: '" + keys.Count + "'. kid: '" + kid + "'.");
			if (string.IsNullOrEmpty(kid)) throw new SecurityTokenSignatureKeyNotFoundException("IDX10503: Signature validation failed. Token does not have a kid. Keys tried: '" + keys.Count + "'.");
			throw new SecurityTokenSignatureKeyNotFoundException("IDX10501: Signature validation failed. Unable to match key: \nkid: '" + kid + "'.");
		}

		// ---- the checks of what a token says ----

		private static string Utc(DateTime time) => time.ToString("MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

		internal static void ValidateLifetime(DateTime? notBefore, DateTime? expires, SecurityToken token, TokenValidationParameters parameters)
		{
			if (!parameters.ValidateLifetime) return;

			if (parameters.LifetimeValidator != null)
			{
				if (!parameters.LifetimeValidator(notBefore, expires, token, parameters))
				{
					throw new SecurityTokenInvalidLifetimeException("IDX10230: Lifetime validation failed. Delegate returned false, securitytoken: '" + token + "'.") { NotBefore = notBefore, Expires = expires };
				}
				return;
			}

			if (!expires.HasValue && parameters.RequireExpirationTime)
			{
				throw new SecurityTokenNoExpirationException("IDX10225: Lifetime validation failed. The token is missing an Expiration Time. Tokentype: '" + token.GetType() + "'.");
			}
			if (notBefore.HasValue && expires.HasValue && notBefore.Value > expires.Value)
			{
				throw new SecurityTokenInvalidLifetimeException("IDX10224: Lifetime validation failed. The NotBefore (UTC): '" + Utc(notBefore.Value) + "' is after Expires (UTC): '" + Utc(expires.Value) + "'.")
				{
					NotBefore = notBefore,
					Expires = expires
				};
			}

			DateTime now = DateTime.UtcNow;
			if (notBefore.HasValue && notBefore.Value.Ticks > now.Ticks + parameters.ClockSkew.Ticks)
			{
				throw new SecurityTokenNotYetValidException("IDX10222: Lifetime validation failed. The token is not yet valid. ValidFrom (UTC): '" + Utc(notBefore.Value) + "', Current time (UTC): '" + Utc(now) + "'.")
				{
					NotBefore = notBefore.Value
				};
			}
			if (expires.HasValue && expires.Value.Ticks < now.Ticks - parameters.ClockSkew.Ticks)
			{
				throw new SecurityTokenExpiredException("IDX10223: Lifetime validation failed. The token is expired. ValidTo (UTC): '" + Utc(expires.Value) + "', Current time (UTC): '" + Utc(now) + "'.")
				{
					Expires = expires.Value
				};
			}
		}

		private static bool AudienceMatches(string audience, string valid, bool ignoreTrailingSlash)
		{
			if (string.Equals(audience, valid, StringComparison.Ordinal)) return true;
			if (!ignoreTrailingSlash) return false;

			// one of the two may end with a slash the other does not have
			if (audience.Length == valid.Length + 1 && audience.EndsWith("/", StringComparison.Ordinal)) return string.CompareOrdinal(audience, 0, valid, 0, valid.Length) == 0;
			if (valid.Length == audience.Length + 1 && valid.EndsWith("/", StringComparison.Ordinal)) return string.CompareOrdinal(audience, 0, valid, 0, audience.Length) == 0;
			return false;
		}

		internal static void ValidateAudience(List<string> audiences, SecurityToken token, TokenValidationParameters parameters)
		{
			if (!parameters.ValidateAudience) return;

			if (parameters.AudienceValidator != null)
			{
				if (!parameters.AudienceValidator(audiences, token, parameters))
				{
					throw new SecurityTokenInvalidAudienceException("IDX10231: Audience validation failed. Delegate returned false, securitytoken: '" + token + "'.");
				}
				return;
			}

			if (audiences.Count == 0) throw new SecurityTokenInvalidAudienceException("IDX10206: Unable to validate audience. The 'audiences' parameter is empty.");
			if (string.IsNullOrWhiteSpace(parameters.ValidAudience) && parameters.ValidAudiences == null)
			{
				throw new SecurityTokenInvalidAudienceException("IDX10208: Unable to validate audience. validationParameters.ValidAudience is null or whitespace and validationParameters.ValidAudiences is null.");
			}

			bool ignoreSlash = parameters.IgnoreTrailingSlashWhenValidatingAudience;
			foreach (string audience in audiences)
			{
				if (string.IsNullOrWhiteSpace(audience)) continue;
				if (!string.IsNullOrWhiteSpace(parameters.ValidAudience) && AudienceMatches(audience, parameters.ValidAudience!, ignoreSlash)) return;
				if (parameters.ValidAudiences == null) continue;

				foreach (string valid in parameters.ValidAudiences)
				{
					if (!string.IsNullOrWhiteSpace(valid) && AudienceMatches(audience, valid, ignoreSlash)) return;
				}
			}

			throw new SecurityTokenInvalidAudienceException("IDX10214: Audience validation failed. Audiences: '" + string.Join(", ", audiences) + "'. Did not match: validationParameters.ValidAudience: '"
				+ parameters.ValidAudience + "' or validationParameters.ValidAudiences: '" + (parameters.ValidAudiences != null ? string.Join(", ", parameters.ValidAudiences) : "null") + "'.");
		}

		internal static string ValidateIssuer(string? issuer, SecurityToken token, TokenValidationParameters parameters)
		{
			if (!parameters.ValidateIssuer) return issuer ?? string.Empty;
			if (parameters.IssuerValidator != null) return parameters.IssuerValidator(issuer ?? string.Empty, token, parameters);

			if (string.IsNullOrWhiteSpace(issuer))
			{
				throw new SecurityTokenInvalidIssuerException("IDX10211: Unable to validate issuer. The 'issuer' parameter is null or whitespace.") { InvalidIssuer = issuer };
			}

			bool any = !string.IsNullOrWhiteSpace(parameters.ValidIssuer);
			if (any && string.Equals(parameters.ValidIssuer, issuer, StringComparison.Ordinal)) return issuer!;
			if (parameters.ValidIssuers != null)
			{
				foreach (string valid in parameters.ValidIssuers)
				{
					if (string.IsNullOrEmpty(valid)) continue;
					any = true;
					if (string.Equals(valid, issuer, StringComparison.Ordinal)) return issuer!;
				}
			}

			if (!any)
			{
				throw new SecurityTokenInvalidIssuerException("IDX10204: Unable to validate issuer. validationParameters.ValidIssuer is null or whitespace AND validationParameters.ValidIssuers is null or empty.") { InvalidIssuer = issuer };
			}
			throw new SecurityTokenInvalidIssuerException("IDX10205: Issuer validation failed. Issuer: '" + issuer + "'. Did not match: validationParameters.ValidIssuer: '" + parameters.ValidIssuer
				+ "' or validationParameters.ValidIssuers: '" + (parameters.ValidIssuers != null ? string.Join(", ", parameters.ValidIssuers) : "null") + "'.")
			{
				InvalidIssuer = issuer
			};
		}

		internal static void ValidateType(string? type, TokenValidationParameters parameters)
		{
			if (parameters.ValidTypes == null) return;

			bool any = false;
			foreach (string valid in parameters.ValidTypes)
			{
				any = true;
				if (string.Equals(valid, type, StringComparison.Ordinal)) return;
			}
			if (!any) return;

			throw new SecurityTokenInvalidTypeException(string.IsNullOrEmpty(type)
				? "IDX10256: Unable to validate the type of token. The 'type' parameter is null or whitespace."
				: "IDX10257: Token type validation failed. Type: '" + type + "'. Did not match: validationParameters.TokenTypes: '" + string.Join(", ", parameters.ValidTypes) + "'.")
			{
				InvalidType = type
			};
		}

		/// <summary>
		/// The checks of a signed token in the order of .NET: signature, times, audience, issuer, type. Returns
		/// the issuer and the key that made the signature.
		/// </summary>
		internal static string Validate(string token, string[] parts, IDictionary<string, object> header, IDictionary<string, object> payload, SecurityToken securityToken,
			TokenValidationParameters parameters, out SecurityKey? key)
		{
			if (parameters == null) throw new ArgumentNullException("validationParameters");

			key = ValidateSignature(token, parts, String(header, "alg"), String(header, "kid"), securityToken, parameters);
			ValidateLifetime(Time(payload, "nbf"), Time(payload, "exp"), securityToken, parameters);
			ValidateAudience(Strings(payload, "aud"), securityToken, parameters);
			string issuer = ValidateIssuer(String(payload, "iss"), securityToken, parameters);
			ValidateType(String(header, "typ"), parameters);
			return issuer;
		}

		/// <summary>The identity of an accepted token: its claims, with the types of .NET for the short names when asked for.</summary>
		internal static ClaimsIdentity CreateIdentity(IEnumerable<Claim> claims, string issuer, TokenValidationParameters parameters, IDictionary<string, string>? inboundClaimTypeMap)
		{
			var identity = new ClaimsIdentity(parameters.AuthenticationType ?? TokenValidationParameters.DefaultAuthenticationType, parameters.NameClaimType, parameters.RoleClaimType);
			string claimIssuer = string.IsNullOrEmpty(issuer) ? ClaimsIdentity.DefaultIssuer : issuer;

			foreach (Claim claim in claims)
			{
				string type = claim.Type;
				if (inboundClaimTypeMap != null && inboundClaimTypeMap.TryGetValue(type, out string? mapped))
				{
					var renamed = new Claim(mapped, claim.Value, claim.ValueType, claimIssuer, claimIssuer, identity);
					renamed.Properties[ShortClaimTypeProperty] = type;
					identity.AddClaim(renamed);
				}
				else
				{
					identity.AddClaim(new Claim(type, claim.Value, claim.ValueType, claimIssuer, claimIssuer, identity));
				}
			}
			return identity;
		}
	}
}
