using System.Numerics;

namespace System.Drawing
{
	/// <summary>A point of whole numbers in a plane.</summary>
	public struct Point : IEquatable<Point>
	{
		public static readonly Point Empty;

		private int x;
		private int y;

		public Point(int x, int y)
		{
			this.x = x;
			this.y = y;
		}

		public Point(Size sz)
		{
			x = sz.Width;
			y = sz.Height;
		}

		/// <summary>The low 16 bits are X and the high 16 bits are Y, both signed.</summary>
		public Point(int dw)
		{
			x = unchecked((short)(dw & 0xFFFF));
			y = unchecked((short)((dw >> 16) & 0xFFFF));
		}

		public readonly bool IsEmpty => x == 0 && y == 0;

		public int X
		{
			readonly get => x;
			set => x = value;
		}

		public int Y
		{
			readonly get => y;
			set => y = value;
		}

		public static implicit operator PointF(Point p) => new PointF(p.x, p.y);

		public static explicit operator Size(Point p) => new Size(p.x, p.y);

		public static Point operator +(Point pt, Size sz) => Add(pt, sz);

		public static Point operator -(Point pt, Size sz) => Subtract(pt, sz);

		public static bool operator ==(Point left, Point right) => left.x == right.x && left.y == right.y;

		public static bool operator !=(Point left, Point right) => !(left == right);

		public static Point Add(Point pt, Size sz) => new Point(unchecked(pt.x + sz.Width), unchecked(pt.y + sz.Height));

		public static Point Subtract(Point pt, Size sz) => new Point(unchecked(pt.x - sz.Width), unchecked(pt.y - sz.Height));

		public static Point Ceiling(PointF value) => new Point(unchecked((int)Math.Ceiling(value.X)), unchecked((int)Math.Ceiling(value.Y)));

		public static Point Truncate(PointF value) => new Point(unchecked((int)value.X), unchecked((int)value.Y));

		public static Point Round(PointF value) => new Point(unchecked((int)Math.Round(value.X)), unchecked((int)Math.Round(value.Y)));

		public override readonly bool Equals(object? obj) => obj is Point other && Equals(other);

		public readonly bool Equals(Point other) => this == other;

		public override readonly int GetHashCode() => HashCode.Combine(x, y);

		public void Offset(int dx, int dy)
		{
			unchecked
			{
				x += dx;
				y += dy;
			}
		}

		public void Offset(Point p) => Offset(p.x, p.y);

		public override readonly string ToString() => "{X=" + x.ToString() + ",Y=" + y.ToString() + "}";
	}

	/// <summary>A point of single-precision numbers in a plane.</summary>
	public struct PointF : IEquatable<PointF>
	{
		public static readonly PointF Empty;

		private float x;
		private float y;

		public PointF(float x, float y)
		{
			this.x = x;
			this.y = y;
		}

		public PointF(Vector2 vector)
		{
			x = vector.X;
			y = vector.Y;
		}

		public readonly Vector2 ToVector2() => new Vector2(x, y);

		public readonly bool IsEmpty => x == 0f && y == 0f;

		public float X
		{
			readonly get => x;
			set => x = value;
		}

		public float Y
		{
			readonly get => y;
			set => y = value;
		}

		public static explicit operator Vector2(PointF point) => point.ToVector2();

		public static explicit operator PointF(Vector2 vector) => new PointF(vector);

		public static PointF operator +(PointF pt, Size sz) => Add(pt, sz);

		public static PointF operator -(PointF pt, Size sz) => Subtract(pt, sz);

		public static PointF operator +(PointF pt, SizeF sz) => Add(pt, sz);

		public static PointF operator -(PointF pt, SizeF sz) => Subtract(pt, sz);

		public static bool operator ==(PointF left, PointF right) => left.x == right.x && left.y == right.y;

		public static bool operator !=(PointF left, PointF right) => !(left == right);

		public static PointF Add(PointF pt, Size sz) => new PointF(pt.x + sz.Width, pt.y + sz.Height);

		public static PointF Subtract(PointF pt, Size sz) => new PointF(pt.x - sz.Width, pt.y - sz.Height);

		public static PointF Add(PointF pt, SizeF sz) => new PointF(pt.x + sz.Width, pt.y + sz.Height);

		public static PointF Subtract(PointF pt, SizeF sz) => new PointF(pt.x - sz.Width, pt.y - sz.Height);

		public override readonly bool Equals(object? obj) => obj is PointF other && Equals(other);

		public readonly bool Equals(PointF other) => this == other;

		public override readonly int GetHashCode() => HashCode.Combine(x.GetHashCode(), y.GetHashCode());

		public override readonly string ToString() => "{X=" + x.ToString() + ", Y=" + y.ToString() + "}";
	}
}
