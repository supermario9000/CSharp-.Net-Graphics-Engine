public class ColorTests
{
	private static Image RedGreenBlue()
	{
		Image img = ImageAssert.NewImage(64, 64);
		img.FillTriangle(32, 7, 7, 52, 57, 52, Colors.Red, Colors.Green, Colors.Blue);
		return img;
	}

	[Fact]
	public void Each_corner_has_its_own_color()
	{
		Image img = RedGreenBlue();

		Assert.Equal(Colors.Red, img.GetPixel(32, 7));
		Assert.Equal(Colors.Green, img.GetPixel(7, 52));
		Assert.Equal(Colors.Blue, img.GetPixel(57, 52));
	}

	[Fact]
	public void Center_is_an_even_mix()
	{
		//centras = viršūnių vidurkis: x = (32+7+57)/3 = 32, y = (7+52+52)/3 = 37. Spalva: 255/3 = 85
		Assert.Equal(new Pixel(85, 85, 85, 255), RedGreenBlue().GetPixel(32, 37));
	}

	[Fact]
	public void Middle_of_a_side_mixes_only_its_two_corners()
	{
		//tarp žalios ir mėlynos: 255/2 = 127.5, suapvalinama iki 128. Raudonos neturi būti
		Assert.Equal(new Pixel(0, 128, 128, 255), RedGreenBlue().GetPixel(32, 52));
	}

	[Fact]
	public void Outside_is_not_changed()
	{
		Image img = RedGreenBlue();

		Assert.Equal(Colors.Black, img.GetPixel(0, 0));
		Assert.Equal(Colors.Black, img.GetPixel(32, 6));
		Assert.Equal(Colors.Black, img.GetPixel(32, 53));
	}

	[Fact]
	public void Same_color_in_all_corners_equals_a_solid_fill()
	{
		//jei svorių suma nebūtų 1, spalva pasikeistų
		Image solid = ImageAssert.NewImage(64, 64);
		Image blended = ImageAssert.NewImage(64, 64);

		solid.FillTriangle(3, 2, 60, 23, 17, 58, Colors.White);
		blended.FillTriangle(3, 2, 60, 23, 17, 58, Colors.White, Colors.White, Colors.White);

		ImageAssert.Equal(solid, blended);
	}

	[Fact]
	public void Reversed_corners_give_the_same_colors()
	{
		Pixel a = new Pixel(250, 120, 30, 255);
		Pixel b = new Pixel(20, 200, 90, 255);
		Pixel c = new Pixel(70, 10, 240, 255);
		Image normal = ImageAssert.NewImage(64, 64);
		Image reversed = ImageAssert.NewImage(64, 64);

		normal.FillTriangle(3, 2, 60, 23, 17, 58, a, b, c);
		reversed.FillTriangle(17, 58, 60, 23, 3, 2, c, b, a);

		ImageAssert.Equal(normal, reversed);
	}

	[Fact]
	public void Tiny_triangle_has_three_colored_pixels()
	{
		Image img = ImageAssert.NewImage(10, 10);
		Image expected = ImageAssert.NewImage(10, 10);
		expected.SetPixel(4, 4, Colors.Red);
		expected.SetPixel(5, 4, Colors.Green);
		expected.SetPixel(4, 5, Colors.Blue);

		img.FillTriangle(4, 4, 5, 4, 4, 5, Colors.Red, Colors.Green, Colors.Blue);

		ImageAssert.Equal(expected, img);
	}

	[Fact]
	public void Triangle_without_area_draws_nothing()
	{
		Image img = ImageAssert.NewImage(10, 10);

		img.FillTriangle(1, 1, 4, 4, 8, 8, Colors.Red, Colors.Green, Colors.Blue);

		ImageAssert.Equal(ImageAssert.NewImage(10, 10), img);
	}

	[Fact]
	public void Gradient_matches_the_reference_image()
	{
		ImageAssert.MatchesReference(RedGreenBlue(), "gradient");
	}
}
