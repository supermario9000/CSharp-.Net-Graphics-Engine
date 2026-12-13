using System.IO.Compression;

public class PngTests
{
	[Fact]
	public void Starts_with_the_png_signature_and_size()
	{
		byte[] png = Write(ImageAssert.NewImage(300, 7));

		Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, png.Take(8).ToArray());
		Assert.Equal("IHDR", System.Text.Encoding.ASCII.GetString(png, 12, 4));
		Assert.Equal(300, ReadBigEndian(png, 16)); //plotis
		Assert.Equal(7, ReadBigEndian(png, 20));   //aukštis
	}

	[Fact]
	public void Ends_with_the_standard_end_chunk()
	{
		byte[] png = Write(ImageAssert.NewImage(2, 2));

		//IEND gabalas visada vienodas: ilgis 0, "IEND", CRC AE 42 60 82
		Assert.Equal(new byte[] { 0, 0, 0, 0, 73, 69, 78, 68, 0xAE, 0x42, 0x60, 0x82 }, png.Skip(png.Length - 12).ToArray());
	}

	[Fact]
	public void Pixels_are_stored_row_by_row_from_the_top()
	{
		Image img = new Image(2, 2);
		img.SetPixel(0, 0, Colors.Red);
		img.SetPixel(1, 0, Colors.Green);
		img.SetPixel(0, 1, Colors.Blue);
		img.SetPixel(1, 1, new Pixel(10, 20, 30, 40));

		byte[] raw = Decompress(Write(img));

		//kiekviena eilutė: filtro baitas 0, tada R G B (alpha nerašoma)
		Assert.Equal(new byte[] { 0, 255, 0, 0, 0, 255, 0, 0, 0, 0, 255, 10, 20, 30 }, raw);
	}

	private static byte[] Write(Image img)
	{
		MemoryStream stream = new MemoryStream();
		Png.Write(img, stream);
		return stream.ToArray();
	}

	//suranda IDAT gabalą ir jį išskleidžia
	private static byte[] Decompress(byte[] png)
	{
		int position = 8;
		while (position < png.Length)
		{
			int length = ReadBigEndian(png, position);
			string type = System.Text.Encoding.ASCII.GetString(png, position + 4, 4);
			if (type == "IDAT")
			{
				using ZLibStream zlib = new ZLibStream(new MemoryStream(png, position + 8, length), CompressionMode.Decompress);
				MemoryStream result = new MemoryStream();
				zlib.CopyTo(result);
				return result.ToArray();
			}
			position += 12 + length;
		}
		throw new Xunit.Sdk.XunitException("No IDAT chunk");
	}

	private static int ReadBigEndian(byte[] data, int offset)
	{
		return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
	}
}
