public class TriangleTests
{
	private static Image Fill(int x1, int y1, int x2, int y2, int x3, int y3)
	{
		Image img = ImageAssert.NewImage(10, 10);
		img.FillTriangle(x1, y1, x2, y2, x3, y3, Colors.Red);
		return img;
	}

	[Fact]
	public void Outline_draws_only_the_sides()
	{
		Image img = ImageAssert.NewImage(10, 10);

		img.DrawTriangle(1, 1, 1, 8, 8, 8, Colors.Red);

		ImageAssert.Looks(img,
			"..........",
			".R........",
			".RR.......",
			".R.R......",
			".R..R.....",
			".R...R....",
			".R....R...",
			".R.....R..",
			".RRRRRRRR.",
			"..........");
	}

	[Fact]
	public void Fill_covers_the_sides_and_the_inside()
	{
		ImageAssert.Looks(Fill(1, 1, 1, 8, 8, 8),
			"..........",
			".R........",
			".RR.......",
			".RRR......",
			".RRRR.....",
			".RRRRR....",
			".RRRRRR...",
			".RRRRRRR..",
			".RRRRRRRR.",
			"..........");
	}

	[Fact]
	public void Fill_touching_all_image_edges()
	{
		ImageAssert.Looks(Fill(0, 0, 9, 4, 3, 9),
			"R.........",
			".RR.......",
			".RRRR.....",
			".RRRRRR...",
			"..RRRRRRRR",
			"..RRRRRR..",
			"..RRRRR...",
			"...RRR....",
			"...RR.....",
			"...R......");
	}

	[Fact]
	public void Fill_partly_outside_is_cut_off()
	{
		ImageAssert.Looks(Fill(5, 2, 14, 5, 5, 8),
			"..........",
			"..........",
			".....R....",
			".....RRRR.",
			".....RRRRR",
			".....RRRRR",
			".....RRRRR",
			".....RRRR.",
			".....R....",
			"..........");
	}

	[Fact]
	public void Fill_larger_than_image_covers_everything()
	{
		Image red = new Image(10, 10);
		red.Clear(Colors.Red);

		ImageAssert.Equal(red, Fill(-20, -20, 40, -20, -20, 40));
	}

	[Fact]
	public void Fill_completely_outside_changes_nothing()
	{
		ImageAssert.Equal(ImageAssert.NewImage(10, 10), Fill(20, 20, 30, 20, 20, 30));
	}

	[Theory]
	[InlineData(5, 5, 5, 5, 5, 5)] //vienas taškas
	[InlineData(1, 1, 4, 4, 8, 8)] //įstriža linija
	[InlineData(1, 5, 8, 5, 4, 5)] //horizontali linija
	[InlineData(2, 2, 2, 2, 7, 5)] //dvi vienodos viršūnės
	public void Fill_without_area_draws_nothing(int x1, int y1, int x2, int y2, int x3, int y3)
	{
		ImageAssert.Equal(ImageAssert.NewImage(10, 10), Fill(x1, y1, x2, y2, x3, y3));
	}

	[Fact]
	public void Corner_order_does_not_change_the_fill()
	{
		Image expected = Fill(0, 0, 9, 4, 3, 9);

		ImageAssert.Equal(expected, Fill(3, 9, 9, 4, 0, 0)); //atvirkštine tvarka
		ImageAssert.Equal(expected, Fill(9, 4, 3, 9, 0, 0)); //pradedant nuo kitos viršūnės
	}
}
