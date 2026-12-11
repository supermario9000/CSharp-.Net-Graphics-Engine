public class PpmTests
{
	[Fact]
	public void Header_has_format_size_and_maximum_value()
	{
		string[] lines = ImageAssert.ToPpm(ImageAssert.NewImage(3, 7)).Split('\n');

		Assert.Equal("P3", lines[0]);
		Assert.Equal("3 7", lines[1]); //pirma plotis, tada aukštis
		Assert.Equal("255", lines[2]);
	}

	[Fact]
	public void Pixels_are_written_row_by_row_from_the_top()
	{
		Image img = new Image(2, 2);
		img.SetPixel(0, 0, Colors.Red);
		img.SetPixel(1, 0, Colors.Green);
		img.SetPixel(0, 1, Colors.Blue);
		img.SetPixel(1, 1, Colors.White);

		Assert.Equal(
			"P3\n2 2\n255\n" +
			"255 0 0  0 255 0  \n" +
			"0 0 255  255 255 255  \n",
			ImageAssert.ToPpm(img));
	}

	[Fact]
	public void Alpha_is_not_written()
	{
		Image img = new Image(1, 1);
		img.SetPixel(0, 0, new Pixel(10, 20, 30, 40));

		Assert.Equal("P3\n1 1\n255\n10 20 30  \n", ImageAssert.ToPpm(img));
	}

	[Fact]
	public void Same_drawing_gives_the_same_file()
	{
		Assert.Equal(DrawEverything(), DrawEverything());
	}

	private static string DrawEverything()
	{
		Image img = ImageAssert.NewImage(64, 64);
		img.FillTriangle(3, 2, 60, 23, 17, 58, Colors.Red, Colors.Green, Colors.Blue);
		img.DrawTriangle(3, 2, 60, 23, 17, 58, Colors.White);
		img.DrawLine(0, 63, 63, 10, Colors.Green);
		return ImageAssert.ToPpm(img);
	}
}
