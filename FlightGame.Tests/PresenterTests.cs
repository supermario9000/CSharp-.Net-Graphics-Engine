using FlightGame;

namespace FlightGame.Tests;

public class FramePresenterTests
{
	[Fact]
	public void ColorChannelsGoToTheRightPlaces()
	{
		//Windows int: 0xAARRGGBB
		Assert.Equal(unchecked((int)0xFFFF0000), FramePresenter.ToWindowsColor(new Pixel(255, 0, 0, 255)));
		Assert.Equal(unchecked((int)0xFF00FF00), FramePresenter.ToWindowsColor(new Pixel(0, 255, 0, 255)));
		Assert.Equal(unchecked((int)0xFF0000FF), FramePresenter.ToWindowsColor(new Pixel(0, 0, 255, 255)));
		Assert.Equal(unchecked((int)0xFF123456), FramePresenter.ToWindowsColor(new Pixel(0x12, 0x34, 0x56, 0)));
	}

	[Fact]
	public void ConvertKeepsRowsAndColumnsInPlace()
	{
		Image img = new Image(3, 2);
		img.SetPixel(0, 0, new Pixel(1, 0, 0, 255)); //viršutinis kairys
		img.SetPixel(2, 0, new Pixel(2, 0, 0, 255)); //viršutinis dešinys
		img.SetPixel(0, 1, new Pixel(3, 0, 0, 255)); //apatinis kairys
		int[] converted = new int[6];
		FramePresenter.Convert(img, converted);

		Assert.Equal(1, (converted[0] >> 16) & 0xFF);
		Assert.Equal(2, (converted[2] >> 16) & 0xFF);
		Assert.Equal(3, (converted[3] >> 16) & 0xFF);
	}

	[Fact]
	public void ConvertRejectsWrongSize()
	{
		Assert.Throws<ArgumentException>(() => FramePresenter.Convert(new Image(3, 2), new int[5]));
	}

	[Fact]
	public void UploadedFrameHasCorrectColorsAndOrientation()
	{
		//visas kelias iki Windows Bitmap: spalvos neapkeistos, vaizdas neapverstas
		Image img = new Image(4, 3);
		img.Clear(new Pixel(0, 0, 0, 255));
		img.SetPixel(0, 0, new Pixel(255, 0, 0, 255));
		img.SetPixel(3, 2, new Pixel(0, 0, 255, 255));
		img.SetPixel(1, 2, new Pixel(10, 20, 30, 255));

		using FramePresenter presenter = new FramePresenter(4, 3);
		presenter.Upload(img);

		Assert.Equal(Color.FromArgb(255, 0, 0), presenter.ShownColor(0, 0));
		Assert.Equal(Color.FromArgb(0, 0, 255), presenter.ShownColor(3, 2));
		Assert.Equal(Color.FromArgb(10, 20, 30), presenter.ShownColor(1, 2));
		Assert.Equal(Color.FromArgb(0, 0, 0), presenter.ShownColor(2, 1));
	}

	[Fact]
	public void UploadRejectsWrongImageSize()
	{
		using FramePresenter presenter = new FramePresenter(4, 3);
		Assert.Throws<ArgumentException>(() => presenter.Upload(new Image(3, 4)));
	}

	[Fact]
	public void SameShapeFillsTheWholeWindow()
	{
		Assert.Equal(new Rectangle(0, 0, 960, 540), FramePresenter.FitInside(480, 270, 960, 540));
	}

	[Fact]
	public void WideWindowGetsBarsOnTheSides()
	{
		Rectangle r = FramePresenter.FitInside(480, 270, 1200, 540);
		Assert.Equal(new Rectangle(120, 0, 960, 540), r);
	}

	[Fact]
	public void TallWindowGetsBarsAboveAndBelow()
	{
		Rectangle r = FramePresenter.FitInside(480, 270, 480, 470);
		Assert.Equal(new Rectangle(0, 100, 480, 270), r);
	}

	[Fact]
	public void ProportionsAreKept()
	{
		Rectangle r = FramePresenter.FitInside(480, 270, 1013, 777);
		Assert.Equal(16.0 / 9, (double)r.Width / r.Height, 2);
	}

	[Fact]
	public void MinimizedWindowGetsNothing()
	{
		Assert.True(FramePresenter.FitInside(480, 270, 0, 0).IsEmpty);
	}

	[Fact]
	public void SizeMustBePositive()
	{
		Assert.Throws<ArgumentException>(() => new FramePresenter(0, 10));
	}
}
