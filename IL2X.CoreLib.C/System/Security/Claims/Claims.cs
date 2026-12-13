using System.Collections.Generic;
using System.Security.Principal;

namespace System.Security.Principal
{
	/// <summary>Who a user is.</summary>
	public interface IIdentity
	{
		string? Name { get; }
		string? AuthenticationType { get; }
		bool IsAuthenticated { get; }
	}

	/// <summary>A user: an identity and the roles it has.</summary>
	public interface IPrincipal
	{
		IIdentity? Identity { get; }
		bool IsInRole(string role);
	}
}

namespace System.Security.Claims
{
	/// <summary>The names of the kinds of statements about a user that are known everywhere.</summary>
	public static class ClaimTypes
	{
		internal const string ClaimTypeNamespace = "http://schemas.microsoft.com/ws/2008/06/identity/claims";
		internal const string ClaimType2005Namespace = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims";
		internal const string ClaimType2009Namespace = "http://schemas.xmlsoap.org/ws/2009/09/identity/claims";

		public const string AuthenticationInstant = ClaimTypeNamespace + "/authenticationinstant";
		public const string AuthenticationMethod = ClaimTypeNamespace + "/authenticationmethod";
		public const string CookiePath = ClaimTypeNamespace + "/cookiepath";
		public const string DenyOnlyPrimarySid = ClaimTypeNamespace + "/denyonlyprimarysid";
		public const string DenyOnlyPrimaryGroupSid = ClaimTypeNamespace + "/denyonlyprimarygroupsid";
		public const string DenyOnlyWindowsDeviceGroup = ClaimTypeNamespace + "/denyonlywindowsdevicegroup";
		public const string Dsa = ClaimTypeNamespace + "/dsa";
		public const string Expiration = ClaimTypeNamespace + "/expiration";
		public const string Expired = ClaimTypeNamespace + "/expired";
		public const string GroupSid = ClaimTypeNamespace + "/groupsid";
		public const string IsPersistent = ClaimTypeNamespace + "/ispersistent";
		public const string PrimaryGroupSid = ClaimTypeNamespace + "/primarygroupsid";
		public const string PrimarySid = ClaimTypeNamespace + "/primarysid";
		public const string Role = ClaimTypeNamespace + "/role";
		public const string SerialNumber = ClaimTypeNamespace + "/serialnumber";
		public const string UserData = ClaimTypeNamespace + "/userdata";
		public const string Version = ClaimTypeNamespace + "/version";
		public const string WindowsAccountName = ClaimTypeNamespace + "/windowsaccountname";
		public const string WindowsDeviceClaim = ClaimTypeNamespace + "/windowsdeviceclaim";
		public const string WindowsDeviceGroup = ClaimTypeNamespace + "/windowsdevicegroup";
		public const string WindowsUserClaim = ClaimTypeNamespace + "/windowsuserclaim";
		public const string WindowsFqbnVersion = ClaimTypeNamespace + "/windowsfqbnversion";
		public const string WindowsSubAuthority = ClaimTypeNamespace + "/windowssubauthority";

		public const string Anonymous = ClaimType2005Namespace + "/anonymous";
		public const string Authentication = ClaimType2005Namespace + "/authentication";
		public const string AuthorizationDecision = ClaimType2005Namespace + "/authorizationdecision";
		public const string Country = ClaimType2005Namespace + "/country";
		public const string DateOfBirth = ClaimType2005Namespace + "/dateofbirth";
		public const string Dns = ClaimType2005Namespace + "/dns";
		public const string DenyOnlySid = ClaimType2005Namespace + "/denyonlysid";
		public const string Email = ClaimType2005Namespace + "/emailaddress";
		public const string Gender = ClaimType2005Namespace + "/gender";
		public const string GivenName = ClaimType2005Namespace + "/givenname";
		public const string Hash = ClaimType2005Namespace + "/hash";
		public const string HomePhone = ClaimType2005Namespace + "/homephone";
		public const string Locality = ClaimType2005Namespace + "/locality";
		public const string MobilePhone = ClaimType2005Namespace + "/mobilephone";
		public const string Name = ClaimType2005Namespace + "/name";
		public const string NameIdentifier = ClaimType2005Namespace + "/nameidentifier";
		public const string OtherPhone = ClaimType2005Namespace + "/otherphone";
		public const string PostalCode = ClaimType2005Namespace + "/postalcode";
		public const string Rsa = ClaimType2005Namespace + "/rsa";
		public const string Sid = ClaimType2005Namespace + "/sid";
		public const string Spn = ClaimType2005Namespace + "/spn";
		public const string StateOrProvince = ClaimType2005Namespace + "/stateorprovince";
		public const string StreetAddress = ClaimType2005Namespace + "/streetaddress";
		public const string Surname = ClaimType2005Namespace + "/surname";
		public const string System = ClaimType2005Namespace + "/system";
		public const string Thumbprint = ClaimType2005Namespace + "/thumbprint";
		public const string Upn = ClaimType2005Namespace + "/upn";
		public const string Uri = ClaimType2005Namespace + "/uri";
		public const string Webpage = ClaimType2005Namespace + "/webpage";
		public const string X500DistinguishedName = ClaimType2005Namespace + "/x500distinguishedname";

		public const string Actor = ClaimType2009Namespace + "/actor";
	}

	/// <summary>The names of the kinds of values a claim can have.</summary>
	public static class ClaimValueTypes
	{
		private const string XmlSchemaNamespace = "http://www.w3.org/2001/XMLSchema";

		public const string Base64Binary = XmlSchemaNamespace + "#base64Binary";
		public const string Base64Octet = XmlSchemaNamespace + "#base64Octet";
		public const string Boolean = XmlSchemaNamespace + "#boolean";
		public const string Date = XmlSchemaNamespace + "#date";
		public const string DateTime = XmlSchemaNamespace + "#dateTime";
		public const string Double = XmlSchemaNamespace + "#double";
		public const string Fqbn = XmlSchemaNamespace + "#fqbn";
		public const string HexBinary = XmlSchemaNamespace + "#hexBinary";
		public const string Integer = XmlSchemaNamespace + "#integer";
		public const string Integer32 = XmlSchemaNamespace + "#integer32";
		public const string Integer64 = XmlSchemaNamespace + "#integer64";
		public const string Sid = XmlSchemaNamespace + "#sid";
		public const string String = XmlSchemaNamespace + "#string";
		public const string Time = XmlSchemaNamespace + "#time";
		public const string UInteger32 = XmlSchemaNamespace + "#uinteger32";
		public const string UInteger64 = XmlSchemaNamespace + "#uinteger64";

		public const string Email = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress";
		public const string Rsa = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/rsa";
		public const string UpnName = "http://schemas.xmlsoap.org/claims/UPN";
		public const string YearMonthDuration = "http://www.w3.org/TR/2002/WD-xquery-operators-20020816#yearMonthDuration";
		public const string DaytimeDuration = "http://www.w3.org/TR/2002/WD-xquery-operators-20020816#dayTimeDuration";
	}

	/// <summary>A statement about a user by someone: a name, a role, an age.</summary>
	public class Claim
	{
		private Dictionary<string, string>? _properties;

		public Claim(string type, string value) : this(type, value, ClaimValueTypes.String, ClaimsIdentity.DefaultIssuer, ClaimsIdentity.DefaultIssuer, null)
		{
		}

		public Claim(string type, string value, string? valueType) : this(type, value, valueType, ClaimsIdentity.DefaultIssuer, ClaimsIdentity.DefaultIssuer, null)
		{
		}

		public Claim(string type, string value, string? valueType, string? issuer) : this(type, value, valueType, issuer, issuer, null)
		{
		}

		public Claim(string type, string value, string? valueType, string? issuer, string? originalIssuer) : this(type, value, valueType, issuer, originalIssuer, null)
		{
		}

		public Claim(string type, string value, string? valueType, string? issuer, string? originalIssuer, ClaimsIdentity? subject)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (value == null) throw new ArgumentNullException("value");

			Type = type;
			Value = value;
			ValueType = string.IsNullOrEmpty(valueType) ? ClaimValueTypes.String : valueType!;
			Issuer = string.IsNullOrEmpty(issuer) ? ClaimsIdentity.DefaultIssuer : issuer!;
			OriginalIssuer = string.IsNullOrEmpty(originalIssuer) ? Issuer : originalIssuer!;
			Subject = subject;
		}

		protected Claim(Claim other) : this(other, other != null ? other.Subject : null)
		{
		}

		protected Claim(Claim other, ClaimsIdentity? subject)
		{
			if (other == null) throw new ArgumentNullException("other");

			Type = other.Type;
			Value = other.Value;
			ValueType = other.ValueType;
			Issuer = other.Issuer;
			OriginalIssuer = other.OriginalIssuer;
			Subject = subject;
			if (other._properties != null) _properties = new Dictionary<string, string>(other._properties);
		}

		public string Type { get; }
		public string Value { get; }
		public string ValueType { get; }

		/// <summary>Who makes the statement; "LOCAL AUTHORITY" when nobody is named.</summary>
		public string Issuer { get; }
		public string OriginalIssuer { get; }

		/// <summary>The identity the claim is part of.</summary>
		public ClaimsIdentity? Subject { get; internal set; }

		public IDictionary<string, string> Properties => _properties ??= new Dictionary<string, string>();

		public virtual Claim Clone() => Clone(null);
		public virtual Claim Clone(ClaimsIdentity? identity) => new Claim(this, identity);

		public override string ToString() => Type + ": " + Value;
	}

	/// <summary>
	/// An identity that is described by claims.
	///
	/// Deviations from .NET: no serialization (BinaryReader/BinaryWriter), no bootstrap context and no
	/// custom data.
	/// </summary>
	public class ClaimsIdentity : IIdentity
	{
		public const string DefaultIssuer = "LOCAL AUTHORITY";
		public const string DefaultNameClaimType = ClaimTypes.Name;
		public const string DefaultRoleClaimType = ClaimTypes.Role;

		private readonly List<Claim> _claims = new List<Claim>();
		private readonly string? _authenticationType;
		private readonly string _nameType;
		private readonly string _roleType;

		public ClaimsIdentity() : this(null, null, null, null, null)
		{
		}

		public ClaimsIdentity(IIdentity? identity) : this(identity, null, null, null, null)
		{
		}

		public ClaimsIdentity(IEnumerable<Claim>? claims) : this(null, claims, null, null, null)
		{
		}

		public ClaimsIdentity(string? authenticationType) : this(null, null, authenticationType, null, null)
		{
		}

		public ClaimsIdentity(IEnumerable<Claim>? claims, string? authenticationType) : this(null, claims, authenticationType, null, null)
		{
		}

		public ClaimsIdentity(IIdentity? identity, IEnumerable<Claim>? claims) : this(identity, claims, null, null, null)
		{
		}

		public ClaimsIdentity(string? authenticationType, string? nameType, string? roleType) : this(null, null, authenticationType, nameType, roleType)
		{
		}

		public ClaimsIdentity(IEnumerable<Claim>? claims, string? authenticationType, string? nameType, string? roleType) : this(null, claims, authenticationType, nameType, roleType)
		{
		}

		public ClaimsIdentity(IIdentity? identity, IEnumerable<Claim>? claims, string? authenticationType, string? nameType, string? roleType)
		{
			var claimsIdentity = identity as ClaimsIdentity;

			_authenticationType = !string.IsNullOrEmpty(authenticationType) ? authenticationType : identity != null ? identity.AuthenticationType : null;
			_nameType = !string.IsNullOrEmpty(nameType) ? nameType! : claimsIdentity != null ? claimsIdentity._nameType : DefaultNameClaimType;
			_roleType = !string.IsNullOrEmpty(roleType) ? roleType! : claimsIdentity != null ? claimsIdentity._roleType : DefaultRoleClaimType;

			if (claimsIdentity != null)
			{
				Label = claimsIdentity.Label;
				Actor = claimsIdentity.Actor;
				AddCopies(claimsIdentity._claims);
			}
			else if (identity != null && !string.IsNullOrEmpty(identity.Name))
			{
				// an identity that is no list of claims is its name
				AddOwned(new Claim(_nameType, identity.Name!, ClaimValueTypes.String, DefaultIssuer, DefaultIssuer, this));
			}

			if (claims != null) AddCopies(claims);
		}

		protected ClaimsIdentity(ClaimsIdentity other)
		{
			if (other == null) throw new ArgumentNullException("other");

			_authenticationType = other._authenticationType;
			_nameType = other._nameType;
			_roleType = other._roleType;
			Label = other.Label;
			Actor = other.Actor;
			AddCopies(other._claims);
		}

		/// <summary>A claim can be part of one identity: one that belongs to another is copied.</summary>
		private void AddCopies(IEnumerable<Claim> claims)
		{
			foreach (Claim claim in claims)
			{
				if (claim == null) continue;
				if (ReferenceEquals(claim.Subject, this)) _claims.Add(claim);
				else if (claim.Subject == null) AddOwned(claim);
				else _claims.Add(claim.Clone(this));
			}
		}

		private void AddOwned(Claim claim)
		{
			claim.Subject = this;
			_claims.Add(claim);
		}

		public virtual string? AuthenticationType => _authenticationType;

		/// <summary>Like .NET: an identity is authenticated when it says how.</summary>
		public virtual bool IsAuthenticated => !string.IsNullOrEmpty(_authenticationType);

		public ClaimsIdentity? Actor { get; set; }
		public string? Label { get; set; }

		/// <summary>The type of the claims that are the name (<see cref="Name"/>).</summary>
		public string NameClaimType => _nameType;

		/// <summary>The type of the claims that are roles (<see cref="ClaimsPrincipal.IsInRole"/>).</summary>
		public string RoleClaimType => _roleType;

		public virtual IEnumerable<Claim> Claims => _claims;

		/// <summary>The value of the first claim of the name type; null without one.</summary>
		public virtual string? Name
		{
			get
			{
				Claim? claim = FindFirst(_nameType);
				return claim != null ? claim.Value : null;
			}
		}

		public virtual void AddClaim(Claim claim)
		{
			if (claim == null) throw new ArgumentNullException("claim");

			if (ReferenceEquals(claim.Subject, this)) _claims.Add(claim);
			else if (claim.Subject == null) AddOwned(claim);
			else _claims.Add(claim.Clone(this));
		}

		public virtual void AddClaims(IEnumerable<Claim?> claims)
		{
			if (claims == null) throw new ArgumentNullException("claims");

			foreach (Claim? claim in claims)
			{
				if (claim != null) AddClaim(claim);
			}
		}

		public virtual bool TryRemoveClaim(Claim? claim)
		{
			if (claim == null) return false;

			for (int i = 0; i != _claims.Count; ++i)
			{
				if (!ReferenceEquals(_claims[i], claim)) continue;
				_claims.RemoveAt(i);
				claim.Subject = null;
				return true;
			}
			return false;
		}

		public virtual void RemoveClaim(Claim? claim)
		{
			if (!TryRemoveClaim(claim)) throw new InvalidOperationException("The Claim '" + claim + "' was not able to be removed.  It is either not part of this Identity or it is a claim that is owned by the Principal that contains this Identity. For example, the Principal will own the claim when creating a GenericPrincipal with roles. The roles will be exposed through the Identity that is passed in the constructor, but not actually owned by the Identity.  Similar logic exists for a RolePrincipal.");
		}

		public virtual IEnumerable<Claim> FindAll(Predicate<Claim> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			var found = new List<Claim>();
			foreach (Claim claim in Claims)
			{
				if (match(claim)) found.Add(claim);
			}
			return found;
		}

		/// <summary>The claims of a type. Like .NET, types are compared without a look at upper and lower case.</summary>
		public virtual IEnumerable<Claim> FindAll(string type)
		{
			if (type == null) throw new ArgumentNullException("type");

			var found = new List<Claim>();
			foreach (Claim claim in Claims)
			{
				if (string.Equals(claim.Type, type, StringComparison.OrdinalIgnoreCase)) found.Add(claim);
			}
			return found;
		}

		public virtual Claim? FindFirst(Predicate<Claim> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			foreach (Claim claim in Claims)
			{
				if (match(claim)) return claim;
			}
			return null;
		}

		public virtual Claim? FindFirst(string type)
		{
			if (type == null) throw new ArgumentNullException("type");

			foreach (Claim claim in Claims)
			{
				if (string.Equals(claim.Type, type, StringComparison.OrdinalIgnoreCase)) return claim;
			}
			return null;
		}

		public virtual bool HasClaim(Predicate<Claim> match) => FindFirst(match) != null;

		/// <summary>Whether there is a claim of a type (compared without case) with a value (compared exactly).</summary>
		public virtual bool HasClaim(string type, string value)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (value == null) throw new ArgumentNullException("value");

			foreach (Claim claim in Claims)
			{
				if (string.Equals(claim.Type, type, StringComparison.OrdinalIgnoreCase) && string.Equals(claim.Value, value, StringComparison.Ordinal)) return true;
			}
			return false;
		}

		public virtual ClaimsIdentity Clone() => new ClaimsIdentity(this);
	}

	/// <summary>
	/// A user: one or more identities that are described by claims.
	///
	/// Deviations from .NET: no serialization, and <see cref="Current"/> is null unless
	/// <see cref="ClaimsPrincipalSelector"/> is set (there is no principal of the thread).
	/// </summary>
	public class ClaimsPrincipal : IPrincipal
	{
		private readonly List<ClaimsIdentity> _identities = new List<ClaimsIdentity>();

		/// <summary>Picks the identity <see cref="Identity"/> returns; the first one when null.</summary>
		public static Func<IEnumerable<ClaimsIdentity>, ClaimsIdentity?>? PrimaryIdentitySelector { get; set; }

		public static Func<ClaimsPrincipal>? ClaimsPrincipalSelector { get; set; }

		public static ClaimsPrincipal? Current => ClaimsPrincipalSelector != null ? ClaimsPrincipalSelector() : null;

		public ClaimsPrincipal()
		{
		}

		public ClaimsPrincipal(IEnumerable<ClaimsIdentity> identities)
		{
			if (identities == null) throw new ArgumentNullException("identities");
			_identities.AddRange(identities);
		}

		public ClaimsPrincipal(IIdentity identity)
		{
			if (identity == null) throw new ArgumentNullException("identity");
			_identities.Add(identity as ClaimsIdentity ?? new ClaimsIdentity(identity));
		}

		public ClaimsPrincipal(IPrincipal principal)
		{
			if (principal == null) throw new ArgumentNullException("principal");

			if (principal is ClaimsPrincipal claimsPrincipal) _identities.AddRange(claimsPrincipal._identities);
			else if (principal.Identity != null) _identities.Add(new ClaimsIdentity(principal.Identity));
		}

		public virtual IEnumerable<ClaimsIdentity> Identities => _identities;

		/// <summary>The identity that stands for the user: the first one, unless a selector says otherwise.</summary>
		public virtual IIdentity? Identity
		{
			get
			{
				if (PrimaryIdentitySelector != null) return PrimaryIdentitySelector(_identities);
				return _identities.Count != 0 ? _identities[0] : null;
			}
		}

		/// <summary>The claims of all identities.</summary>
		public virtual IEnumerable<Claim> Claims
		{
			get
			{
				var all = new List<Claim>();
				foreach (ClaimsIdentity identity in Identities) all.AddRange(identity.Claims);
				return all;
			}
		}

		public virtual void AddIdentity(ClaimsIdentity identity)
		{
			if (identity == null) throw new ArgumentNullException("identity");
			_identities.Add(identity);
		}

		public virtual void AddIdentities(IEnumerable<ClaimsIdentity> identities)
		{
			if (identities == null) throw new ArgumentNullException("identities");
			_identities.AddRange(identities);
		}

		public virtual IEnumerable<Claim> FindAll(Predicate<Claim> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			var found = new List<Claim>();
			foreach (ClaimsIdentity identity in Identities) found.AddRange(identity.FindAll(match));
			return found;
		}

		public virtual IEnumerable<Claim> FindAll(string type)
		{
			if (type == null) throw new ArgumentNullException("type");

			var found = new List<Claim>();
			foreach (ClaimsIdentity identity in Identities) found.AddRange(identity.FindAll(type));
			return found;
		}

		public virtual Claim? FindFirst(Predicate<Claim> match)
		{
			if (match == null) throw new ArgumentNullException("match");

			foreach (ClaimsIdentity identity in Identities)
			{
				Claim? claim = identity.FindFirst(match);
				if (claim != null) return claim;
			}
			return null;
		}

		public virtual Claim? FindFirst(string type)
		{
			if (type == null) throw new ArgumentNullException("type");

			foreach (ClaimsIdentity identity in Identities)
			{
				Claim? claim = identity.FindFirst(type);
				if (claim != null) return claim;
			}
			return null;
		}

		public virtual bool HasClaim(Predicate<Claim> match) => FindFirst(match) != null;

		public virtual bool HasClaim(string type, string value)
		{
			foreach (ClaimsIdentity identity in Identities)
			{
				if (identity.HasClaim(type, value)) return true;
			}
			return false;
		}

		/// <summary>Whether an identity has a claim of its role type with this value.</summary>
		public virtual bool IsInRole(string role)
		{
			foreach (ClaimsIdentity identity in Identities)
			{
				if (identity.HasClaim(identity.RoleClaimType, role)) return true;
			}
			return false;
		}

		public virtual ClaimsPrincipal Clone() => new ClaimsPrincipal(this);
	}
}
