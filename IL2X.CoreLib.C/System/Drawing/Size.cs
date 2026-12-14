using System.Numerics;

namespace System.Drawing
{
	/// <summary>A width and a height of whole numbers.</summary>
	public struct Size : IEquatable<Size>
	{
		public static readonly Size Empty;

		private int width;
		private int height;

		public Size(Point pt)
		{
			width = pt.X;
			height = pt.Y;
		}

		public Size(int width, int height)
		{
			this.width = width;
			this.height = height;
		}

		public static implicit operator SizeF(Size p) => new SizeF(p.width, p.height);

		public static Size operator +(Size sz1, Size sz2) => Add(sz1, sz2);

		public static Size operator -(Size sz1, Size sz2) => Subtract(sz1, sz2);

		public static Size operator *(int left, Size right) => Multiply(right, left);

		public static Size operator *(Size left, int right) => Multiply(left, right);

		public static Size operator /(Size left, int right) => new Size(unchecked(left.width / right), unchecked(left.height / right));

		public static SizeF operator *(float left, Size right) => Multiply(right, left);

		public static SizeF operator *(Size left, float right) => Multiply(left, right);

		public static SizeF operator /(Size left, float right) => new SizeF(left.width / right, left.height / right);

		public static bool operator ==(Size sz1, Size sz2) => sz1.width == sz2.width && sz1.height == sz2.height;

		public static bool operator !=(Size sz1, Size sz2) => !(sz1 == sz2);

		public static explicit operator Point(Size size) => new Point(size.width, size.height);

		public readonly bool IsEmpty => width == 0 && height == 0;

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

		public static Size Add(Size sz1, Size sz2) => new Size(unchecked(sz1.width + sz2.width), unchecked(sz1.height + sz2.height));

		public static Size Ceiling(SizeF value) => new Size(unchecked((int)Math.Ceiling(value.Width)), unchecked((int)Math.Ceiling(value.Height)));

		public static Size Subtract(Size sz1, Size sz2) => new Size(unchecked(sz1.width - sz2.width), unchecked(sz1.height - sz2.height));

		public static Size Truncate(SizeF value) => new Size(unchecked((int)value.Width), unchecked((int)value.Height));

		public static Size Round(SizeF value) => new Size(unchecked((int)Math.Round(value.Width)), unchecked((int)Math.Round(value.Height)));

		public override readonly bool Equals(object? obj) => obj is Size other && Equals(other);

		public readonly bool Equals(Size other) => this == other;

		public override readonly int GetHashCode() => HashCode.Combine(width, height);

		public override readonly string ToString() => "{Width=" + width.ToString() + ", Height=" + height.ToString() + "}";

		private static Size Multiply(Size size, int multiplier) => new Size(unchecked(size.width * multiplier), unchecked(size.height * multiplier));

		private static SizeF Multiply(Size size, float multiplier) => new SizeF(size.width * multiplier, size.height * multiplier);
	}

	/// <summary>A width and a height of single-precision numbers.</summary>
	public struct SizeF : IEquatable<SizeF>
	{
		public static readonly SizeF Empty;

		private float width;
		private float height;

		public SizeF(SizeF size)
		{
			width = size.width;
			height = size.height;
		}

		public SizeF(PointF pt)
		{
			width = pt.X;
			height = pt.Y;
		}

		public SizeF(Vector2 vector)
		{
			width = vector.X;
			height = vector.Y;
		}

		public SizeF(float width, float height)
		{
			this.width = width;
			this.height = height;
		}

		public readonly Vector2 ToVector2() => new Vector2(width, height);

		public static explicit operator Vector2(SizeF size) => size.ToVector2();

		public static explicit operator SizeF(Vector2 vector) => new SizeF(vector);

		public static SizeF operator +(SizeF sz1, SizeF sz2) => Add(sz1, sz2);

		public static SizeF operator -(SizeF sz1, SizeF sz2) => Subtract(sz1, sz2);

		public static SizeF operator *(float left, SizeF right) => Multiply(right, left);

		public static SizeF operator *(SizeF left, float right) => Multiply(left, right);

		public static SizeF operator /(SizeF left, float right) => new SizeF(left.width / right, left.height / right);

		public static bool operator ==(SizeF sz1, SizeF sz2) => sz1.width == sz2.width && sz1.height == sz2.height;

		public static bool operator !=(SizeF sz1, SizeF sz2) => !(sz1 == sz2);

		public static explicit operator PointF(SizeF size) => new PointF(size.width, size.height);

		public readonly bool IsEmpty => width == 0 && height == 0;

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

		public static SizeF Add(SizeF sz1, SizeF sz2) => new SizeF(sz1.width + sz2.width, sz1.height + sz2.height);

		public static SizeF Subtract(SizeF sz1, SizeF sz2) => new SizeF(sz1.width - sz2.width, sz1.height - sz2.height);

		public override readonly bool Equals(object? obj) => obj is SizeF other && Equals(other);

		public readonly bool Equals(SizeF other) => this == other;

		public override readonly int GetHashCode() => HashCode.Combine(width.GetHashCode(), height.GetHashCode());

		public readonly PointF ToPointF() => (PointF)this;

		public readonly Size ToSize() => Size.Truncate(this);

		public override readonly string ToString() => "{Width=" + width.ToString() + ", Height=" + height.ToString() + "}";

		private static SizeF Multiply(SizeF size, float multiplier) => new SizeF(size.width * multiplier, size.height * multiplier);
	}
}
