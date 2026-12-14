using System.Numerics;

namespace System.Drawing
{
	/// <summary>A rectangle of whole numbers: the location of its upper left corner and its size.</summary>
	public struct Rectangle : IEquatable<Rectangle>
	{
		public static readonly Rectangle Empty;

		private int x;
		private int y;
		private int width;
		private int height;

		public Rectangle(int x, int y, int width, int height)
		{
			this.x = x;
			this.y = y;
			this.width = width;
			this.height = height;
		}

		public Rectangle(Point location, Size size)
		{
			x = location.X;
			y = location.Y;
			width = size.Width;
			height = size.Height;
		}

		public static Rectangle FromLTRB(int left, int top, int right, int bottom) => new Rectangle(left, top, unchecked(right - left), unchecked(bottom - top));

		public Point Location
		{
			readonly get => new Point(x, y);
			set
			{
				x = value.X;
				y = value.Y;
			}
		}

		public Size Size
		{
			readonly get => new Size(width, height);
			set
			{
				width = value.Width;
				height = value.Height;
			}
		}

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

		public int Width
		{
			readonly get => width;
			set => width = value;
		}

		public int Height
		{
			readonly get => height;
			set => height = value;
		}

		public readonly int Left => x;

		public readonly int Top => y;

		public readonly int Right => unchecked(x + width);

		public readonly int Bottom => unchecked(y + height);

		public readonly bool IsEmpty => height == 0 && width == 0 && x == 0 && y == 0;

		public override readonly bool Equals(object? obj) => obj is Rectangle other && Equals(other);

		public readonly bool Equals(Rectangle other) => this == other;

		public static bool operator ==(Rectangle left, Rectangle right) => left.x == right.x && left.y == right.y && left.width == right.width && left.height == right.height;

		public static bool operator !=(Rectangle left, Rectangle right) => !(left == right);

		public static Rectangle Ceiling(RectangleF value)
		{
			unchecked
			{
				return new Rectangle((int)Math.Ceiling(value.X), (int)Math.Ceiling(value.Y), (int)Math.Ceiling(value.Width), (int)Math.Ceiling(value.Height));
			}
		}

		public static Rectangle Truncate(RectangleF value)
		{
			unchecked
			{
				return new Rectangle((int)value.X, (int)value.Y, (int)value.Width, (int)value.Height);
			}
		}

		public static Rectangle Round(RectangleF value)
		{
			unchecked
			{
				return new Rectangle((int)Math.Round(value.X), (int)Math.Round(value.Y), (int)Math.Round(value.Width), (int)Math.Round(value.Height));
			}
		}

		public readonly bool Contains(int x, int y) => this.x <= x && x < this.x + width && this.y <= y && y < this.y + height;

		public readonly bool Contains(Point pt) => Contains(pt.X, pt.Y);

		public readonly bool Contains(Rectangle rect) => x <= rect.x && rect.x + rect.width <= x + width && y <= rect.y && rect.y + rect.height <= y + height;

		public override readonly int GetHashCode() => HashCode.Combine(x, y, width, height);

		public void Inflate(int width, int height)
		{
			unchecked
			{
				x -= width;
				y -= height;
				this.width += 2 * width;
				this.height += 2 * height;
			}
		}

		public void Inflate(Size size) => Inflate(size.Width, size.Height);

		public static Rectangle Inflate(Rectangle rect, int x, int y)
		{
			Rectangle result = rect;
			result.Inflate(x, y);
			return result;
		}

		public void Intersect(Rectangle rect)
		{
			Rectangle result = Intersect(rect, this);
			x = result.x;
			y = result.y;
			width = result.width;
			height = result.height;
		}

		public static Rectangle Intersect(Rectangle a, Rectangle b)
		{
			int x1 = Math.Max(a.x, b.x);
			int x2 = Math.Min(a.x + a.width, b.x + b.width);
			int y1 = Math.Max(a.y, b.y);
			int y2 = Math.Min(a.y + a.height, b.y + b.height);
			return x2 >= x1 && y2 >= y1 ? new Rectangle(x1, y1, x2 - x1, y2 - y1) : Empty;
		}

		public readonly bool IntersectsWith(Rectangle rect) => rect.x < x + width && x < rect.x + rect.width && rect.y < y + height && y < rect.y + rect.height;

		public static Rectangle Union(Rectangle a, Rectangle b)
		{
			int x1 = Math.Min(a.x, b.x);
			int x2 = Math.Max(a.x + a.width, b.x + b.width);
			int y1 = Math.Min(a.y, b.y);
			int y2 = Math.Max(a.y + a.height, b.y + b.height);
			return new Rectangle(x1, y1, x2 - x1, y2 - y1);
		}

		public void Offset(Point pos) => Offset(pos.X, pos.Y);

		public void Offset(int x, int y)
		{
			unchecked
			{
				this.x += x;
				this.y += y;
			}
		}

		public override readonly string ToString() => "{X=" + x.ToString() + ",Y=" + y.ToString() + ",Width=" + width.ToString() + ",Height=" + height.ToString() + "}";
	}

	/// <summary>A rectangle of single-precision numbers: the location of its upper left corner and its size.</summary>
	public struct RectangleF : IEquatable<RectangleF>
	{
		public static readonly RectangleF Empty;

		private float x;
		private float y;
		private float width;
		private float height;

		public RectangleF(float x, float y, float width, float height)
		{
			this.x = x;
			this.y = y;
			this.width = width;
			this.height = height;
		}

		public RectangleF(PointF location, SizeF size)
		{
			x = location.X;
			y = location.Y;
			width = size.Width;
			height = size.Height;
		}

		public RectangleF(Vector4 vector)
		{
			x = vector.X;
			y = vector.Y;
			width = vector.Z;
			height = vector.W;
		}

		public readonly Vector4 ToVector4() => new Vector4(x, y, width, height);

		public static explicit operator Vector4(RectangleF rectangle) => rectangle.ToVector4();

		public static explicit operator RectangleF(Vector4 vector) => new RectangleF(vector);

		public static RectangleF FromLTRB(float left, float top, float right, float bottom) => new RectangleF(left, top, right - left, bottom - top);

		public PointF Location
		{
			readonly get => new PointF(x, y);
			set
			{
				x = value.X;
				y = value.Y;
			}
		}

		public SizeF Size
		{
			readonly get => new SizeF(width, height);
			set
			{
				width = value.Width;
				height = value.Height;
			}
		}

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

		public float Width
		{
			readonly get => width;
			set => width = value;
		}

		public float Height
		{
			readonly get => height;
			set => height = value;
		}

		public readonly float Left => x;

		public readonly float Top => y;

		public readonly float Right => x + width;

		public readonly float Bottom => y + height;

		public readonly bool IsEmpty => width <= 0 || height <= 0;

		public override readonly bool Equals(object? obj) => obj is RectangleF other && Equals(other);

		public readonly bool Equals(RectangleF other) => this == other;

		public static bool operator ==(RectangleF left, RectangleF right) => left.x == right.x && left.y == right.y && left.width == right.width && left.height == right.height;

		public static bool operator !=(RectangleF left, RectangleF right) => !(left == right);

		public readonly bool Contains(float x, float y) => this.x <= x && x < this.x + width && this.y <= y && y < this.y + height;

		public readonly bool Contains(PointF pt) => Contains(pt.X, pt.Y);

		public readonly bool Contains(RectangleF rect) => x <= rect.x && rect.x + rect.width <= x + width && y <= rect.y && rect.y + rect.height <= y + height;

		public override readonly int GetHashCode() => HashCode.Combine(x.GetHashCode(), y.GetHashCode(), width.GetHashCode(), height.GetHashCode());

		public void Inflate(float x, float y)
		{
			this.x -= x;
			this.y -= y;
			width += 2 * x;
			height += 2 * y;
		}

		public void Inflate(SizeF size) => Inflate(size.Width, size.Height);

		public static RectangleF Inflate(RectangleF rect, float x, float y)
		{
			RectangleF result = rect;
			result.Inflate(x, y);
			return result;
		}

		public void Intersect(RectangleF rect)
		{
			RectangleF result = Intersect(rect, this);
			x = result.x;
			y = result.y;
			width = result.width;
			height = result.height;
		}

		public static RectangleF Intersect(RectangleF a, RectangleF b)
		{
			float x1 = Math.Max(a.x, b.x);
			float x2 = Math.Min(a.x + a.width, b.x + b.width);
			float y1 = Math.Max(a.y, b.y);
			float y2 = Math.Min(a.y + a.height, b.y + b.height);
			return x2 >= x1 && y2 >= y1 ? new RectangleF(x1, y1, x2 - x1, y2 - y1) : Empty;
		}

		public readonly bool IntersectsWith(RectangleF rect) => rect.x < x + width && x < rect.x + rect.width && rect.y < y + height && y < rect.y + rect.height;

		public static RectangleF Union(RectangleF a, RectangleF b)
		{
			float x1 = Math.Min(a.x, b.x);
			float x2 = Math.Max(a.x + a.width, b.x + b.width);
			float y1 = Math.Min(a.y, b.y);
			float y2 = Math.Max(a.y + a.height, b.y + b.height);
			return new RectangleF(x1, y1, x2 - x1, y2 - y1);
		}

		public void Offset(PointF pos) => Offset(pos.X, pos.Y);

		public void Offset(float x, float y)
		{
			this.x += x;
			this.y += y;
		}

		public static implicit operator RectangleF(Rectangle r) => new RectangleF(r.X, r.Y, r.Width, r.Height);

		public override readonly string ToString() => "{X=" + x.ToString() + ",Y=" + y.ToString() + ",Width=" + width.ToString() + ",Height=" + height.ToString() + "}";
	}
}
