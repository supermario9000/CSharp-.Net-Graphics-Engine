using Xunit.Sdk;

//spalvos, kurias naudoja testai
public static class Colors
{
	public static readonly Pixel Black = new Pixel(0, 0, 0, 255);
	public static readonly Pixel White = new Pixel(255, 255, 255, 255);
	public static readonly Pixel Red = new Pixel(255, 0, 0, 255);
	public static readonly Pixel Green = new Pixel(0, 255, 0, 255);
	public static readonly Pixel Blue = new Pixel(0, 0, 255, 255);
}

//pagalbiniai metodai nuotraukoms lyginti
public static class ImageAssert
{
	//sukuria juodą nuotrauką
	public static Image NewImage(int width, int height)
	{
		Image img = new Image(width, height);
		img.Clear();
		return img;
	}

	//lygina nuotrauką su "piešiniu" iš teksto: '.' - juoda, 'R' - raudona. Viena eilutė tekste = viena pikselių eilė
	public static void Looks(Image actual, params string[] rows)
	{
		Image expected = NewImage(rows[0].Length, rows.Length);
		for (int y = 0; y < rows.Length; y++)
		{
			for (int x = 0; x < rows[y].Length; x++)
			{
				if (rows[y][x] == 'R')
				{
					expected.SetPixel(x, y, Colors.Red);
				}
			}
		}
		Equal(expected, actual);
	}

	//lygina dvi nuotraukas. tolerance - kiek gali skirtis vienas spalvos kanalas (0 = turi sutapti tiksliai)
	public static void Equal(Image expected, Image actual, int tolerance = 0)
	{
		if (expected.width != actual.width || expected.height != actual.height)
		{
			throw new XunitException($"Expected size {expected.width}x{expected.height}, but got {actual.width}x{actual.height}");
		}

		int wrong = 0;
		string details = "";
		for (int y = 0; y < expected.height; y++)
		{
			for (int x = 0; x < expected.width; x++)
			{
				Pixel e = expected.GetPixel(x, y);
				Pixel a = actual.GetPixel(x, y);
				bool same = Math.Abs(e.R - a.R) <= tolerance
					&& Math.Abs(e.G - a.G) <= tolerance
					&& Math.Abs(e.B - a.B) <= tolerance
					&& Math.Abs(e.A - a.A) <= tolerance;

				if (!same)
				{
					wrong++;
					if (wrong <= 5) //parodome tik pirmus 5, kad pranešimas nebūtų per ilgas
					{
						details += $"\n  ({x}, {y}): expected {Text(e)}, but got {Text(a)}";
					}
				}
			}
		}

		if (wrong > 0)
		{
			throw new XunitException($"{wrong} wrong pixels. First ones:{details}");
		}
	}

	//lygina su nuotrauka iš References aplanko.
	//kiekvienas kanalas gali skirtis per 1, nes double apvalinimas skirtinguose kompiuteriuose gali truputį skirtis
	public static void MatchesReference(Image actual, string name)
	{
		string actualPath = Path.Combine(AppContext.BaseDirectory, name + ".actual.ppm");
		string referencePath = Path.Combine(AppContext.BaseDirectory, "References", name + ".ppm");

		//išsaugome gautą nuotrauką, kad nepavykus testui būtų galima ją atsidaryti
		File.WriteAllText(actualPath, ToPpm(actual));

		if (!File.Exists(referencePath))
		{
			throw new XunitException($"No reference image {referencePath}. The actual image is {actualPath}");
		}

		try
		{
			Equal(ReadPpm(referencePath), actual, 1);
		}
		catch (XunitException e)
		{
			throw new XunitException($"{e.Message}\nReference image: {referencePath}\nActual image: {actualPath}");
		}
	}

	//nuotrauka kaip ppm tekstas. Eilutės visada baigiasi \n, kad testai veiktų vienodai ir Windows, ir Linux
	public static string ToPpm(Image img)
	{
		StringWriter writer = new StringWriter();
		writer.NewLine = "\n";
		img.WritePpm(writer);
		return writer.ToString();
	}

	private static Image ReadPpm(string path)
	{
		string[] parts = File.ReadAllText(path).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
		int width = int.Parse(parts[1]);
		int height = int.Parse(parts[2]);
		Image img = new Image(width, height);
		int i = 4; //praleidžiame P3, plotį, aukštį ir 255
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				img.SetPixel(x, y, new Pixel(byte.Parse(parts[i]), byte.Parse(parts[i + 1]), byte.Parse(parts[i + 2]), 255));
				i += 3;
			}
		}
		return img;
	}

	private static string Text(Pixel p)
	{
		return $"({p.R}, {p.G}, {p.B}, {p.A})";
	}
}
