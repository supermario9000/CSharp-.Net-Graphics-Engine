//ką daryti su tekstūros koordinatėmis už 0-1 ribų
public enum WrapMode
{
	Clamp,  //prilimpa prie krašto: 1.3 -> 1, -0.2 -> 0
	Repeat  //kartojasi kaip plytelės: 1.3 -> 0.3, -0.2 -> 0.8
}

//paveikslėlis, kuris "klijuojamas" ant trikampių.
//koordinatės (u, v) kaip .obj failuose: u - į dešinę, v - AUKŠTYN. (0, 0) - apatinis kairys kampas, (1, 1) - viršutinis dešinys.
//kiekvienas tekstūros pikselis užima vienodą dalį: kai plotis 4, u nuo 0 iki 0.25 - pikselis 0, nuo 0.25 iki 0.5 - pikselis 1 ir t.t.
//todėl u = 1 jau būtų už paskutinio pikselio: su Clamp imamas paskutinis, su Repeat - pirmas (1 tas pats kaip 0)
public class Texture
{
	private Image image;
	public WrapMode Wrap;

	public Texture(Image image, WrapMode wrap = WrapMode.Clamp)
	{
		this.image = image;
		Wrap = wrap;
	}

	public int Width()
	{
		return image.width;
	}

	public int Height()
	{
		return image.height;
	}

	//artimiausias tekstūros pikselis (nearest neighbor) - be jokio spalvų maišymo
	public Pixel Sample(float u, float v)
	{
		int x = TexelIndex(u, image.width);
		int row = TexelIndex(v, image.height); //skaičiuojant nuo apačios
		return image.GetPixel(x, image.height - 1 - row); //nuotraukoje eilutės skaičiuojamos nuo viršaus
	}

	private int TexelIndex(float t, int size)
	{
		if (!float.IsFinite(t))
		{
			t = 0; //NaN ar begalybė - nėra prasmingos vietos, imame kraštą, kad nenulūžtų
		}

		if (Wrap == WrapMode.Repeat)
		{
			t = t - MathF.Floor(t); //lieka tik trupmeninė dalis, 0 <= t < 1. Veikia ir neigiamiems: -0.2 -> 0.8
		}
		else
		{
			t = Math.Clamp(t, 0, 1);
		}

		//dėl float apvalinimo t * size kartais gali tapti lygiai size, todėl dar apribojame
		return Math.Clamp((int)MathF.Floor(t * size), 0, size - 1);
	}

	//šachmatų lenta: squares x squares langelių, kiekvienas squareSize x squareSize pikselių.
	//apatinis kairys langelis - spalvos a
	public static Texture Checkerboard(int squares, int squareSize, Pixel a, Pixel b, WrapMode wrap = WrapMode.Clamp)
	{
		int size = squares * squareSize;
		Image img = new Image(size, size);
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				int column = x / squareSize;
				int rowFromBottom = (size - 1 - y) / squareSize;
				if ((column + rowFromBottom) % 2 == 0)
				{
					img.SetPixel(x, y, a);
				}
				else
				{
					img.SetPixel(x, y, b);
				}
			}
		}
		return new Texture(img, wrap);
	}

	//---------- skaitymas iš failo ----------

	private const long MaxPixels = 64L * 1024 * 1024; //apsauga nuo sugadinto failo, kuris "prašo" milžiniškos nuotraukos

	public static Texture Load(string path, WrapMode wrap = WrapMode.Clamp)
	{
		if (!File.Exists(path))
		{
			throw new FileNotFoundException("Texture file not found: " + path, path);
		}

		string extension = Path.GetExtension(path).ToLowerInvariant();
		Image img;
		if (extension == ".tga")
		{
			img = ReadTga(File.ReadAllBytes(path), path);
		}
		else if (extension == ".ppm")
		{
			img = ReadPpm(File.ReadAllText(path), path);
		}
		else
		{
			throw new InvalidDataException("Unsupported texture format (only .tga and .ppm): " + path);
		}
		return new Texture(img, wrap);
	}

	//tikrina dydį PRIEŠ kuriant Image
	private static void CheckSize(int width, int height, string path)
	{
		if (width <= 0 || height <= 0)
		{
			throw new InvalidDataException($"Texture size must be positive, but is {width}x{height}: {path}");
		}
		if ((long)width * height > MaxPixels)
		{
			throw new InvalidDataException($"Texture is too large ({width}x{height}): {path}");
		}
	}

	//TGA formatas: 18 baitų antraštė, tada pikseliai (B, G, R, [A]).
	//palaikoma: spalvota (2) ir pilka (3), abi gali būti suspaustos RLE (10 ir 11).
	//RLE: prieš kiekvieną grupę baitas - jei viršutinis bitas 1, kitas pikselis kartojamas n kartų, jei 0 - toliau eina n skirtingų pikselių
	private static Image ReadTga(byte[] data, string path)
	{
		if (data.Length < 18)
		{
			throw new InvalidDataException("TGA file is too short: " + path);
		}

		int idLength = data[0];
		int colorMapType = data[1];
		int imageType = data[2];
		int width = data[12] | (data[13] << 8); //mažesnis baitas pirmas (little endian)
		int height = data[14] | (data[15] << 8);
		int bitsPerPixel = data[16];
		bool topToBottom = (data[17] & 0x20) != 0; //dažniausiai TGA eilutės surašytos nuo apačios

		bool color = imageType == 2 || imageType == 10;
		bool grey = imageType == 3 || imageType == 11;
		bool compressed = imageType == 10 || imageType == 11;
		if (colorMapType != 0 || !(color || grey))
		{
			throw new InvalidDataException($"Unsupported TGA type {imageType}: {path}");
		}
		if ((color && bitsPerPixel != 24 && bitsPerPixel != 32) || (grey && bitsPerPixel != 8))
		{
			throw new InvalidDataException($"Unsupported TGA pixel size {bitsPerPixel} bits: {path}");
		}
		if ((data[17] & 0x10) != 0)
		{
			throw new InvalidDataException("TGA files stored right to left are not supported: " + path);
		}
		CheckSize(width, height, path);

		int bytesPerPixel = bitsPerPixel / 8;
		Image img = new Image(width, height);
		int pixelCount = width * height;
		int position = 18 + idLength;
		int done = 0;

		while (done < pixelCount)
		{
			int count = 1;
			bool repeat = false;
			if (compressed)
			{
				CheckAvailable(data, position, 1, path);
				int header = data[position];
				position++;
				count = (header & 0x7F) + 1;
				repeat = (header & 0x80) != 0;
				if (done + count > pixelCount)
				{
					throw new InvalidDataException("TGA file has more pixels than its size: " + path);
				}
			}

			for (int i = 0; i < count; i++)
			{
				CheckAvailable(data, position, bytesPerPixel, path);
				Pixel p = ReadTgaPixel(data, position, bytesPerPixel);
				if (!repeat || i == count - 1)
				{
					position += bytesPerPixel; //kartojant tas pats pikselis skaitomas vėl, kol baigiasi grupė
				}

				int x = done % width;
				int row = done / width;
				int y;
				if (topToBottom)
				{
					y = row;
				}
				else
				{
					y = height - 1 - row;
				}
				img.SetPixel(x, y, p);
				done++;
			}
		}
		return img;
	}

	private static Pixel ReadTgaPixel(byte[] data, int position, int bytesPerPixel)
	{
		if (bytesPerPixel == 1)
		{
			return new Pixel(data[position], data[position], data[position], 255);
		}
		byte alpha = 255;
		if (bytesPerPixel == 4)
		{
			alpha = data[position + 3];
		}
		return new Pixel(data[position + 2], data[position + 1], data[position], alpha); //faile tvarka B, G, R
	}

	private static void CheckAvailable(byte[] data, int position, int needed, string path)
	{
		if (position + needed > data.Length)
		{
			throw new InvalidDataException("TGA file ends too early: " + path);
		}
	}

	//tekstinis PPM (P3) - toks, kokį rašo Image.WritePpm
	private static Image ReadPpm(string text, string path)
	{
		string[] parts = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length < 4 || parts[0] != "P3")
		{
			throw new InvalidDataException("Only text PPM files (P3) are supported: " + path);
		}

		int width;
		int height;
		if (!int.TryParse(parts[1], out width) || !int.TryParse(parts[2], out height))
		{
			throw new InvalidDataException("PPM size is not a number: " + path);
		}
		CheckSize(width, height, path);
		if (parts[3] != "255")
		{
			throw new InvalidDataException("Only PPM files with maximum value 255 are supported: " + path);
		}
		if (parts.Length < 4 + (long)width * height * 3)
		{
			throw new InvalidDataException("PPM file ends too early: " + path);
		}

		Image img = new Image(width, height);
		int i = 4;
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				byte r;
				byte g;
				byte b;
				if (!byte.TryParse(parts[i], out r) || !byte.TryParse(parts[i + 1], out g) || !byte.TryParse(parts[i + 2], out b))
				{
					throw new InvalidDataException($"Bad PPM color at pixel ({x}, {y}): {path}");
				}
				img.SetPixel(x, y, new Pixel(r, g, b, 255));
				i += 3;
			}
		}
		return img;
	}
}
