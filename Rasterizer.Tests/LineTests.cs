//kiekvienas testas paleidžiamas du kartus: su DrawLine (false) ir su DrawLineBresenham (true)
public class LineTests
{
	private static Image Line(bool bresenham, int x0, int y0, int x1, int y1)
	{
		Image img = ImageAssert.NewImage(10, 5);
		if (bresenham)
		{
			img.DrawLineBresenham(x0, y0, x1, y1, Colors.Red);
		}
		else
		{
			img.DrawLine(x0, y0, x1, y1, Colors.Red);
		}
		return img;
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Horizontal_line_reaches_both_image_edges(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, 0, 2, 9, 2),
			"..........",
			"..........",
			"RRRRRRRRRR",
			"..........",
			"..........");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Vertical_line_reaches_both_image_edges(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, 9, 0, 9, 4),
			".........R",
			".........R",
			".........R",
			".........R",
			".........R");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Diagonal_line(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, 0, 0, 4, 4),
			"R.........",
			".R........",
			"..R.......",
			"...R......",
			"....R.....");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Shallow_line(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, 1, 3, 8, 1),
			"..........",
			".......RR.",
			"...RRRR...",
			".RR.......",
			"..........");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Steep_line(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, 2, 0, 3, 3),
			"..R.......",
			"..R.......",
			"...R......",
			"...R......",
			"..........");
	}

	[Theory]
	[InlineData(false, 1, 3, 8, 1)]
	[InlineData(false, 2, 0, 3, 3)]
	[InlineData(true, 1, 3, 8, 1)]
	[InlineData(true, 2, 0, 3, 3)]
	public void Reversed_line_covers_the_same_pixels(bool bresenham, int x0, int y0, int x1, int y1)
	{
		ImageAssert.Equal(Line(bresenham, x0, y0, x1, y1), Line(bresenham, x1, y1, x0, y0));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Single_point_line_is_one_pixel(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, 4, 2, 4, 2),
			"..........",
			"..........",
			"....R.....",
			"..........",
			"..........");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Line_partly_outside_is_cut_off(bool bresenham)
	{
		ImageAssert.Looks(Line(bresenham, -5, 2, 3, 2),
			"..........",
			"..........",
			"RRRR......",
			"..........",
			"..........");
	}

	[Theory]
	[InlineData(false, -5, -5, 20, -5)]
	[InlineData(false, 10, 0, 10, 4)]
	[InlineData(false, 0, 5, 9, 5)]
	[InlineData(true, -5, -5, 20, -5)]
	[InlineData(true, 10, 0, 10, 4)]
	[InlineData(true, 0, 5, 9, 5)]
	public void Line_completely_outside_changes_nothing(bool bresenham, int x0, int y0, int x1, int y1)
	{
		ImageAssert.Equal(ImageAssert.NewImage(10, 5), Line(bresenham, x0, y0, x1, y1));
	}
}
