using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace FlightGame;

//pateikimo sluoksnis: branduolio Image -> Windows Bitmap -> lango ekranas.
//branduolys piešia į savo Pixel masyvą ir apie langus nieko nežino; ši klasė vienintelė moka abi puses
public sealed class FramePresenter : IDisposable
{
	private readonly Bitmap bitmap; //GDI+ paveikslėlis, kurį Windows moka nupiešti lange
	private readonly int[] buffer;  //tarpinis masyvas: po vieną int kiekvienam pikseliui, jau Windows spalvų tvarka
	public readonly int Width;
	public readonly int Height;

	public FramePresenter(int width, int height)
	{
		if (width <= 0 || height <= 0)
		{
			throw new ArgumentException("Width and height must be positive");
		}
		Width = width;
		Height = height;
		//Format32bppRgb: 4 baitai pikseliui, ketvirtas (alpha) ignoruojamas - permatomumo lange nereikia
		bitmap = new Bitmap(width, height, PixelFormat.Format32bppRgb);
		buffer = new int[width * height];
	}

	//mūsų Pixel saugo baitus R, G, B, A. Windows 32 bitų pikselis atmintyje yra B, G, R, A.
	//kompiuteris (x86/x64) int'ą saugo "little-endian" - mažiausias baitas pirmas, todėl int 0xAARRGGBB
	//atmintyje atsiduria kaip BB GG RR AA - būtent tokia tvarka, kurios reikia Windows
	public static int ToWindowsColor(Pixel p)
	{
		return (255 << 24) | (p.R << 16) | (p.G << 8) | p.B;
	}

	//visas paveikslėlis -> Windows spalvos. Abu masyvai eina eilutėmis iš viršaus į apačią,
	//todėl paveikslėlio apversti nereikia: (0,0) abiem atvejais yra viršutinis kairys kampas
	public static void Convert(Image image, int[] destination)
	{
		ReadOnlySpan<Pixel> pixels = image.Pixels();
		if (destination.Length != pixels.Length)
		{
			throw new ArgumentException("The destination must have one value for every pixel");
		}
		for (int i = 0; i < pixels.Length; i++)
		{
			destination[i] = ToWindowsColor(pixels[i]);
		}
	}

	//įkelia naują kadrą į Bitmap
	public void Upload(Image image)
	{
		if (image.width != Width || image.height != Height)
		{
			throw new ArgumentException("The image size does not match the window's frame size");
		}
		Convert(image, buffer);

		//LockBits "užrakina" Bitmap ir duoda tiesioginį adresą (Scan0) į jo pikselius atmintyje.
		//kol užrakinta, Windows jo nepiešia, o mes galime rašyti tiesiai, be lėto SetPixel
		Rectangle all = new Rectangle(0, 0, Width, Height);
		BitmapData data = bitmap.LockBits(all, ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
		try
		{
			//Stride - kiek baitų užima viena eilutė. Gali būti daugiau nei Width * 4 (eilutės lygiuojamos),
			//todėl kopijuojama po eilutę, o ne visas masyvas vienu kartu
			for (int y = 0; y < Height; y++)
			{
				Marshal.Copy(buffer, y * Width, data.Scan0 + y * data.Stride, Width);
			}
		}
		finally
		{
			bitmap.UnlockBits(data); //būtina atrakinti net įvykus klaidai, kitaip Bitmap liktų nebenaudojamas
		}
	}

	//kokią spalvą Windows mato įkeltame kadre. Lėta (GetPixel), skirta tik testams:
	//patikrina, kad spalvos neapkeistos ir paveikslėlis neapverstas visame kelyje iki Bitmap
	public Color ShownColor(int x, int y)
	{
		Color c = bitmap.GetPixel(x, y);
		return Color.FromArgb(c.R, c.G, c.B);
	}

	//kur lange piešti kadrą: kuo didesnis, bet su tomis pačiomis proporcijomis.
	//likusi vieta (juostos šonuose arba viršuje ir apačioje) lieka juoda - kaip filmas per televizorių
	public static Rectangle FitInside(int sourceWidth, int sourceHeight, int targetWidth, int targetHeight)
	{
		if (targetWidth <= 0 || targetHeight <= 0)
		{
			return Rectangle.Empty;
		}
		float scale = Math.Min((float)targetWidth / sourceWidth, (float)targetHeight / sourceHeight);
		int width = (int)MathF.Round(sourceWidth * scale);
		int height = (int)MathF.Round(sourceHeight * scale);
		return new Rectangle((targetWidth - width) / 2, (targetHeight - height) / 2, width, height);
	}

	//nupiešia paskutinį kadrą lange
	public void Draw(Graphics g, Size clientSize)
	{
		g.Clear(Color.Black);
		Rectangle target = FitInside(Width, Height, clientSize.Width, clientSize.Height);
		if (target.IsEmpty)
		{
			return; //langas sumažintas
		}

		//NearestNeighbor: padidinant kiekvienas pikselis tampa aiškiu kvadratėliu, o ne sulieta dėme.
		//PixelOffsetMode.Half: be jo GDI+ pastumia vaizdą puse pikselio ir krašte atsiranda pusė eilutės
		g.InterpolationMode = InterpolationMode.NearestNeighbor;
		g.PixelOffsetMode = PixelOffsetMode.Half;
		g.CompositingMode = CompositingMode.SourceCopy; //nemaišyti su fonu - greičiau
		g.DrawImage(bitmap, target);
	}

	public void Dispose()
	{
		//Bitmap laiko Windows (ne .NET) atmintį, todėl ją reikia atlaisvinti patiems, nelaukiant šiukšlių surinkėjo
		bitmap.Dispose();
	}
}
