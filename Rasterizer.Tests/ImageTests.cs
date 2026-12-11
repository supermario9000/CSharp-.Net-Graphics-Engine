public class ImageTests
{
	[Theory]
	[InlineData(1, 1)]
	[InlineData(3, 7)]
	[InlineData(7, 3)]
	public void New_image_has_requested_size(int width, int height)
	{
		Image img = new Image(width, height);

		Assert.Equal(width, img.width);
		Assert.Equal(height, img.height);
	}

	[Theory]
	[InlineData(0, 5)]
	[InlineData(5, 0)]
	[InlineData(-1, 5)]
	[InlineData(5, -1)]
	public void Invalid_size_is_rejected(int width, int height)
	{
		Assert.Throws<ArgumentException>(() => new Image(width, height));
	}

	[Fact]
	public void New_image_is_transparent_black()
	{
		Assert.Equal(new Pixel(0, 0, 0, 0), new Image(3, 7).GetPixel(2, 6));
	}

	[Fact]
	public void Every_pixel_has_its_own_place()
	{
		//kiekvienam pikseliui duodame skirtingą spalvą. Jei indeksas skaičiuojamas blogai, pikseliai perrašytų vienas kitą
		Image img = new Image(3, 7);
		for (int y = 0; y < 7; y++)
		{
			for (int x = 0; x < 3; x++)
			{
				img.SetPixel(x, y, new Pixel((byte)x, (byte)y, 0, 255));
			}
		}

		for (int y = 0; y < 7; y++)
		{
			for (int x = 0; x < 3; x++)
			{
				Assert.Equal(new Pixel((byte)x, (byte)y, 0, 255), img.GetPixel(x, y));
			}
		}
	}

	[Theory]
	[InlineData(-1, 0)]
	[InlineData(0, -1)]
	[InlineData(3, 0)]
	[InlineData(0, 7)]
	public void Coordinates_outside_are_rejected(int x, int y)
	{
		Image img = new Image(3, 7);

		Assert.Throws<ArgumentException>(() => img.SetPixel(x, y, Colors.Red));
		Assert.Throws<ArgumentException>(() => img.GetPixel(x, y));
	}

	[Fact]
	public void Clear_changes_every_pixel()
	{
		Image img = new Image(3, 7);

		img.Clear(Colors.Green);

		for (int y = 0; y < 7; y++)
		{
			for (int x = 0; x < 3; x++)
			{
				Assert.Equal(Colors.Green, img.GetPixel(x, y));
			}
		}
	}

	[Fact]
	public void Clear_without_color_is_opaque_black()
	{
		Image img = new Image(1, 1);

		img.Clear();

		Assert.Equal(Colors.Black, img.GetPixel(0, 0));
	}
}
