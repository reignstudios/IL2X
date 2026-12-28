using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// The exported methods that take and return structs by value. The host declares structs of its own with the
// same fields in the same order, and the functions with them: the C compiler of the library and the one of
// the host then pass each struct as the platform passes a struct of C. How that is done differs from one
// platform to the next and from one struct to the next (in one register or two, in floating point registers,
// through a hidden address), which is why there are several: two floats, three floats, a whole number with a
// floating point one, 16 bytes of whole numbers, 40 bytes, and structs with structs in them.
//
// Each method returns what it got with every field changed by another amount, so a field that arrived in the
// place of another one, or not at all, shows in what the host gets back.

internal static unsafe partial class Program
{
	public struct Vec2
	{
		public float X;
		public float Y;
	}

	public struct Vec3
	{
		public float X;
		public float Y;
		public float Z;
	}

	public struct Mixed
	{
		public int Count;
		public double Scale;
	}

	// 16 bytes of whole numbers of every size
	public struct Packed
	{
		public int A;
		public short B;
		public byte C;
		public sbyte D;
		public long E;
	}

	// 40 bytes
	public struct Large
	{
		public long Id;
		public double X;
		public double Y;
		public int Kind;
		public float Weight;
		public long Tag;
	}

	// a struct of structs: four floats
	public struct Segment
	{
		public Vec2 From;
		public Vec2 To;
	}

	// a struct of structs of other kinds, with a byte at its end
	public struct Framed
	{
		public Vec2 Origin;
		public Mixed Size;
		public byte Flag;
	}

	[UnmanagedCallersOnly(EntryPoint = "exports_vec2")]
	public static Vec2 OfVec2(Vec2 value) => new Vec2 { X = value.X + 1, Y = value.Y + 2 };

	[UnmanagedCallersOnly(EntryPoint = "exports_vec3")]
	public static Vec3 OfVec3(Vec3 value) => new Vec3 { X = value.X + 1, Y = value.Y + 2, Z = value.Z + 3 };

	[UnmanagedCallersOnly(EntryPoint = "exports_mixed")]
	public static Mixed OfMixed(Mixed value) => new Mixed { Count = value.Count + 1, Scale = value.Scale + 2 };

	[UnmanagedCallersOnly(EntryPoint = "exports_packed")]
	public static Packed OfPacked(Packed value) => new Packed
	{
		A = value.A + 1,
		B = (short)(value.B + 2),
		C = (byte)(value.C + 3),
		D = (sbyte)(value.D + 4),
		E = value.E + 5
	};

	[UnmanagedCallersOnly(EntryPoint = "exports_large")]
	public static Large OfLarge(Large value) => new Large
	{
		Id = value.Id + 1,
		X = value.X + 2,
		Y = value.Y + 3,
		Kind = value.Kind + 4,
		Weight = value.Weight + 5,
		Tag = value.Tag + 6
	};

	[UnmanagedCallersOnly(EntryPoint = "exports_segment")]
	public static Segment OfSegment(Segment value) => new Segment
	{
		From = new Vec2 { X = value.From.X + 1, Y = value.From.Y + 2 },
		To = new Vec2 { X = value.To.X + 3, Y = value.To.Y + 4 }
	};

	[UnmanagedCallersOnly(EntryPoint = "exports_framed")]
	public static Framed OfFramed(Framed value) => new Framed
	{
		Origin = new Vec2 { X = value.Origin.X + 1, Y = value.Origin.Y + 2 },
		Size = new Mixed { Count = value.Size.Count + 3, Scale = value.Size.Scale + 4 },
		Flag = (byte)(value.Flag + 5)
	};

	// two structs in, a third one out
	[UnmanagedCallersOnly(EntryPoint = "exports_combine")]
	public static Large Combine(Vec3 first, Mixed second) => new Large
	{
		Id = second.Count,
		X = first.X,
		Y = first.Y + second.Scale,
		Kind = second.Count * 2,
		Weight = first.Z,
		Tag = (long)second.Scale * 1000
	};

	// structs between numbers, and a calling convention that is named: every value counts for another amount
	[UnmanagedCallersOnly(EntryPoint = "exports_weigh", CallConvs = [typeof(CallConvCdecl)])]
	public static double Weigh(int before, Vec2 point, long between, Packed packed, float after)
	{
		return before + point.X * 2.0 + point.Y * 3.0 + between * 5.0
			+ packed.A * 7.0 + packed.B * 11.0 + packed.C * 13.0 + packed.D * 17.0 + packed.E * 19.0 + after * 23.0;
	}

	// functions of the host that take and return structs by value, which the program calls
	[UnmanagedCallersOnly(EntryPoint = "exports_transform")]
	public static Vec3 Transform(delegate* unmanaged[Cdecl]<Vec3, int, Vec3> function, Vec3 value)
	{
		Vec3 changed = function(value, 10);
		return new Vec3 { X = changed.X + 1, Y = changed.Y + 2, Z = changed.Z + 3 };
	}

	[UnmanagedCallersOnly(EntryPoint = "exports_relay")]
	public static Large Relay(delegate* unmanaged[Cdecl]<Large, Mixed, Large> function, Large value, Mixed other)
	{
		Large changed = function(value, other);
		changed.Id += 1;
		changed.Tag += 6;
		return changed;
	}
}
