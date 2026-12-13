using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

// The value types of System.Drawing: Point, Size, Rectangle and their single-precision forms.
// ExpectedOutput.txt is the output of this program on .NET.
internal static class Program
{
	private static void Show(string label, object value) => Console.WriteLine(label + ": " + value);

	private static int Main()
	{
		Points();
		Sizes();
		Rectangles();
		FloatingRectangles();
		Console.WriteLine("done");
		return 0;
	}

	private static void Points()
	{
		Console.WriteLine("-- points");
		var point = new Point(3, -4);
		Show("point", point);
		Show("empty", Point.Empty.IsEmpty + " " + point.IsEmpty + " " + default(Point));
		point.Offset(2, 2);
		point.Offset(new Point(10, 20));
		point.X += 1;
		Show("moved", point + " " + point.X + " " + point.Y);
		Show("with a size", (point + new Size(1, 2)) + " " + (point - new Size(1, 2)) + " " + Point.Add(point, new Size(5, 5)));
		Show("from a size", new Point(new Size(7, 8)) + " " + (Size)point + " " + (Point)new Size(1, 2));
		Show("from words", new Point(0x00050003) + " " + new Point(unchecked((int)0xFFFE8000)));
		Show("equal", (point == new Point(16, 18)) + " " + (point != new Point(16, 18)) + " " + point.Equals((object)new Point(16, 18)) + " " + point.Equals("no")
			+ " " + (point.GetHashCode() == new Point(16, 18).GetHashCode()));

		PointF real = point;
		Show("real", real + " " + new PointF(1.5f, -2.25f) + " " + PointF.Empty.IsEmpty);
		Show("real with sizes", (real + new SizeF(0.5f, 0.5f)) + " " + (real - new Size(1, 1)) + " " + PointF.Subtract(real, new SizeF(0.25f, 0.75f)));
		Show("rounded", Point.Round(new PointF(2.5f, 3.5f)) + " " + Point.Ceiling(new PointF(2.1f, -2.9f)) + " " + Point.Truncate(new PointF(2.9f, -2.9f)));
		Show("vectors", new PointF(new Vector2(1, 2)).ToVector2() + " " + (Vector2)new PointF(3, 4) + " " + (PointF)new Vector2(5, 6));

		var seen = new HashSet<Point> { new Point(1, 2), new Point(2, 1), new Point(1, 2) };
		var byPoint = new Dictionary<Point, string> { [new Point(1, 2)] = "a" };
		Show("as keys", seen.Count + " " + byPoint[new Point(1, 2)] + " " + byPoint.ContainsKey(new Point(2, 1)));
	}

	private static void Sizes()
	{
		Console.WriteLine("-- sizes");
		var size = new Size(6, 9);
		Show("size", size + " " + size.Width + " " + size.Height + " " + Size.Empty.IsEmpty + " " + new Size(new Point(1, 2)));
		Show("arithmetic", (size + new Size(1, 1)) + " " + (size - new Size(1, 1)) + " " + (size * 2) + " " + (3 * size) + " " + (size / 2));
		Show("by a real", (size * 1.5f) + " " + (0.5f * size) + " " + (size / 4f));
		Show("equal", (size == new Size(6, 9)) + " " + (size != new Size(9, 6)) + " " + size.Equals(new Size(6, 9)));

		SizeF real = size;
		real.Width += 0.5f;
		Show("real", real + " " + new SizeF(real) + " " + new SizeF(new PointF(1, 2)) + " " + new SizeF(new Vector2(3, 4)).ToVector2() + " " + SizeF.Empty.IsEmpty);
		Show("real arithmetic", (real + real) + " " + (real - new SizeF(1, 1)) + " " + (real * 2) + " " + (2 * real) + " " + (real / 2));
		Show("converted", real.ToSize() + " " + real.ToPointF() + " " + Size.Round(real) + " " + Size.Ceiling(real) + " " + Size.Truncate(new SizeF(-1.5f, 1.5f)) + " " + (PointF)real);
	}

	private static void Rectangles()
	{
		Console.WriteLine("-- rectangles");
		var area = new Rectangle(10, 20, 30, 40);
		Show("rectangle", area + " " + new Rectangle(new Point(1, 2), new Size(3, 4)) + " " + Rectangle.FromLTRB(1, 2, 11, 22));
		Show("edges", area.Left + " " + area.Top + " " + area.Right + " " + area.Bottom + " " + area.Location + " " + area.Size);
		Show("empty", Rectangle.Empty.IsEmpty + " " + area.IsEmpty + " " + new Rectangle(1, 0, 0, 0).IsEmpty);
		Show("contains", area.Contains(10, 20) + " " + area.Contains(40, 20) + " " + area.Contains(new Point(39, 59)) + " " + area.Contains(new Rectangle(15, 25, 5, 5)) + " " + area.Contains(new Rectangle(15, 25, 50, 5)));
		Show("intersects", area.IntersectsWith(new Rectangle(35, 55, 100, 100)) + " " + area.IntersectsWith(new Rectangle(40, 60, 5, 5))
			+ " " + Rectangle.Intersect(area, new Rectangle(35, 55, 100, 100)) + " " + Rectangle.Intersect(area, new Rectangle(100, 100, 5, 5)));
		Show("union", Rectangle.Union(area, new Rectangle(0, 0, 5, 5)) + " " + Rectangle.Inflate(area, 2, 3));

		Rectangle changed = area;
		changed.Inflate(new Size(1, 1));
		changed.Offset(5, -5);
		changed.Offset(new Point(1, 1));
		changed.Intersect(new Rectangle(0, 0, 30, 30));
		Show("changed", changed);
		changed.Location = new Point(1, 2);
		changed.Size = new Size(3, 4);
		changed.Width *= 2;
		Show("set", changed + " " + (changed == new Rectangle(1, 2, 6, 4)) + " " + (changed != area) + " " + changed.Equals((object)area));
		Show("from reals", Rectangle.Round(new RectangleF(1.5f, 2.5f, 3.4f, 4.6f)) + " " + Rectangle.Ceiling(new RectangleF(1.1f, 2.1f, 3.1f, 4.1f)) + " " + Rectangle.Truncate(new RectangleF(1.9f, 2.9f, 3.9f, 4.9f)));
	}

	private static void FloatingRectangles()
	{
		Console.WriteLine("-- real rectangles");
		RectangleF area = new Rectangle(1, 2, 3, 4);
		area.Inflate(0.5f, 0.25f);
		Show("rectangle", area + " " + new RectangleF(new PointF(1, 2), new SizeF(3, 4)) + " " + RectangleF.FromLTRB(0.5f, 1, 2, 4));
		Show("edges", area.Left + " " + area.Top + " " + area.Right + " " + area.Bottom + " " + area.Location + " " + area.Size);
		Show("empty", RectangleF.Empty.IsEmpty + " " + area.IsEmpty + " " + new RectangleF(1, 1, 0, 5).IsEmpty + " " + new RectangleF(1, 1, -1, 5).IsEmpty);
		Show("contains", area.Contains(0.5f, 1.75f) + " " + area.Contains(new PointF(4.5f, 2)) + " " + area.Contains(new RectangleF(1, 2, 1, 1)));
		Show("intersects", area.IntersectsWith(new RectangleF(4, 4, 9, 9)) + " " + RectangleF.Intersect(area, new RectangleF(4, 4, 9, 9)) + " " + RectangleF.Union(area, new RectangleF(-1, -1, 1, 1)));
		area.Offset(new PointF(1, 1));
		area.Intersect(new RectangleF(0, 0, 3, 3));
		Show("changed", area + " " + RectangleF.Inflate(area, 1, 1) + " " + (area == new RectangleF(1.5f, 2.75f, 1.5f, 0.25f)) + " " + area.Equals(RectangleF.Empty));
		Show("vectors", new RectangleF(new Vector4(1, 2, 3, 4)).ToVector4() + " " + (RectangleF)new Vector4(4, 3, 2, 1));
	}
}
