using Xunit.Sdk;

//tikriname pačius testų įrankius: jei jie nepastebėtų klaidų, visi kiti testai būtų beverčiai
public class ImageAssertTests
{
	[Fact]
	public void Failed_comparison_reports_coordinates_and_colors()
	{
		Image expected = ImageAssert.NewImage(4, 4);
		Image actual = ImageAssert.NewImage(4, 4);
		actual.SetPixel(2, 3, Colors.Red);

		XunitException e = Assert.Throws<XunitException>(() => ImageAssert.Equal(expected, actual));

		Assert.Contains("1 wrong pixels", e.Message);
		Assert.Contains("(2, 3): expected (0, 0, 0, 255), but got (255, 0, 0, 255)", e.Message);
	}

	[Fact]
	public void Different_sizes_are_not_equal()
	{
		Assert.Throws<XunitException>(() => ImageAssert.Equal(ImageAssert.NewImage(4, 4), ImageAssert.NewImage(4, 5)));
	}

	[Fact]
	public void Tolerance_allows_only_small_differences()
	{
		Image expected = ImageAssert.NewImage(1, 1);
		Image actual = ImageAssert.NewImage(1, 1);

		actual.SetPixel(0, 0, new Pixel(1, 1, 1, 255));
		ImageAssert.Equal(expected, actual, 1);

		actual.SetPixel(0, 0, new Pixel(2, 0, 0, 255));
		Assert.Throws<XunitException>(() => ImageAssert.Equal(expected, actual, 1));
	}
}
