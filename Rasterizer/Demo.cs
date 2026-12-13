using System.Diagnostics;
using System.Net;
using System.Numerics;
using System.Text;

//demonstracija: per kelias sekundes sukuria pagrindinius paveikslėlius (PNG) ir index.html puslapį su paaiškinimais.
//tik branduolys: dotnet run --project Rasterizer -c Release -- demo [kelias iki .obj]
//su žaidimu (pilna versija): dotnet run --project FlightGame -c Release -- demo [kelias iki .obj]
//žaidimas prideda savo dalis per parametrą more - branduolys apie žaidimą nieko nežino
public static class Demo
{
	public const string DefaultModelPath = "C:/Users/Marijus/Downloads/diablo3_pose.obj";

	//vienas paveikslėlis puslapyje
	public class Picture
	{
		public string File;
		public string Caption;

		public Picture(string file, string caption)
		{
			File = file;
			Caption = caption;
		}
	}

	//viena puslapio dalis: antraštė, paaiškinimas ir paveikslėliai
	public class Section
	{
		public string Title;
		public string Summary; //viena eilutė kūrimo eigos lentelei puslapio viršuje
		public string Text;
		public List<Picture> Pictures = new List<Picture>();
		public List<string> AnimationFrames = new List<string>();
		public int FrameMilliseconds = 80;
		public string ExtraHtml = ""; //papildomas HTML po paveikslėliais (legenda, lentelė). Jį kuria programa, ne vartotojas

		public Section(string title, string summary, string text)
		{
			Title = title;
			Summary = summary;
			Text = text;
		}
	}

	private static readonly Pixel Black = new Pixel(0, 0, 0, 255);
	private static readonly Pixel White = new Pixel(255, 255, 255, 255);
	private static readonly Pixel Red = new Pixel(255, 0, 0, 255);
	private static readonly Pixel Green = new Pixel(0, 255, 0, 255);
	private static readonly Pixel Blue = new Pixel(0, 0, 255, 255);

	private static string folder = "Demo";
	private static List<Section> sections = new List<Section>();

	//more - papildomi žingsniai (pvz., žaidimo dalys), įvykdomi po branduolio dalių
	public static void Run(string outputFolder, string modelPath, Action? more = null)
	{
		folder = outputFolder;
		sections.Clear();
		Directory.CreateDirectory(folder);
		Stopwatch total = Stopwatch.StartNew();
		Console.WriteLine("Programinio rasterizatoriaus demonstracija\n");

		//modelis neprivalomas: jei jo nėra, rodoma viskas kita
		Model? model = null;
		Texture? texture = null;
		try
		{
			model = new Model(modelPath);
			Console.WriteLine($"Modelis: {modelPath} ({model.NVerts()} viršūnių, {model.NFaces()} trikampių)");
			string texturePath = Path.Combine(Path.GetDirectoryName(modelPath) ?? "", Path.GetFileNameWithoutExtension(modelPath) + "_diffuse.tga");
			if (File.Exists(texturePath))
			{
				texture = Texture.Load(texturePath);
				Console.WriteLine($"Tekstūra: {texturePath} ({texture.Width()}x{texture.Height()})");
			}
			else
			{
				Console.WriteLine($"Tekstūra nerasta ({texturePath}), modelis bus rodomas be jos");
			}
		}
		catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
		{
			Console.WriteLine($"Modelio nepavyko įkelti ({e.Message}), modelio paveikslėliai praleidžiami");
			model = null;
		}
		Console.WriteLine();

		Step("1. Linijos", Lines);
		Step("2. Trikampiai", Triangles);
		Step("3. 3D karkasas", () => Wireframes(model));
		Step("4. Gylio buferis", () => DepthBuffers(model));
		Step("5. Šviesa", () => Lighting(model));
		Step("6. Tekstūros", () => Textures(model, texture));
		if (model != null)
		{
			Step("7. Sukamas modelis", () => Turntable(model, texture));
		}
		if (more != null)
		{
			more();
		}
		Step("Kūrimo eiga", History);

		string page = Path.Combine(folder, "index.html");
		File.WriteAllText(page, Html(), new UTF8Encoding(false));
		total.Stop();
		Console.WriteLine($"\nBaigta per {total.Elapsed.TotalSeconds:F1} s. Atidarykite {Path.GetFullPath(page)}");
	}

	public static void Step(string name, Action action)
	{
		Stopwatch watch = Stopwatch.StartNew();
		action();
		watch.Stop();
		Console.WriteLine($"{name,-22} {watch.Elapsed.TotalMilliseconds,7:F0} ms");
	}

	public static Picture Save(Image img, string name, string caption)
	{
		Png.Save(img, Path.Combine(folder, name + ".png"));
		return new Picture(name + ".png", caption);
	}

	private static Image NewImage(int width, int height)
	{
		Image img = new Image(width, height);
		img.Clear(Black);
		return img;
	}

	public static void Add(Section section)
	{
		sections.Add(section);
	}

	public static string Folder()
	{
		return folder;
	}

	//---------- dalys ----------

	private static void Lines()
	{
		Section section = new Section("1. Linijos",
			"Bresenhamo linijos, palygintos su paprastu algoritmu",
			"Bresenhamo algoritmas: linija brėžiama naudojant tik sveikųjų skaičių sudėtį ir palyginimą, be dalybos ir be slankiojo kablelio. " +
			"Eksperimentas su 30 mln. atsitiktinių linijų parodė, kad jis 2–3,5 karto greitesnis už paprastą algoritmą, o rezultatas skiriasi mažiau nei 1 % pikselių.");

		Image img = NewImage(400, 400);
		int count = 72;
		for (int i = 0; i < count; i++)
		{
			double angle = 2 * Math.PI * i / count;
			int x = 200 + (int)Math.Round(190 * Math.Cos(angle));
			int y = 200 + (int)Math.Round(190 * Math.Sin(angle));
			img.DrawLineBresenham(200, 200, x, y, Rainbow((double)i / count));
		}
		section.Pictures.Add(Save(img, "1_linijos", "Linijos visomis kryptimis iš centro"));
		sections.Add(section);
	}

	private static void Triangles()
	{
		Section section = new Section("2. Trikampiai",
			"Trikampių užpildymas, baricentrinės koordinatės, spalvų interpoliacija",
			"Trikampis užpildomas tikrinant kiekvieną pikselį jį gaubiančiame stačiakampyje: pikselis yra viduje, jei jis toje pačioje visų trijų kraštinių pusėje (kraštinių funkcijos). " +
			"Tos pačios funkcijos duoda baricentrines koordinates – kiek kiekviena viršūnė „veikia“ pikselį. Jomis tolygiai sumaišomos viršūnių spalvos.");

		Image img = NewImage(400, 400);
		img.FillTriangle(160, 40, 40, 270, 280, 270, Red);
		img.FillTriangle(240, 90, 120, 330, 360, 330, Green);
		img.FillTriangle(90, 140, 370, 170, 190, 380, Blue);
		section.Pictures.Add(Save(img, "2_trikampiai", "Persidengiantys trikampiai: vėliau nupieštas uždengia ankstesnį"));

		img.Clear(Black);
		img.FillTriangle(200, 40, 30, 360, 370, 360, Red, Green, Blue);
		section.Pictures.Add(Save(img, "2_spalvos", "Spalvų interpoliacija: raudona, žalia ir mėlyna viršūnės"));
		sections.Add(section);
	}

	private static void Wireframes(Model? model)
	{
		Section section = new Section("3. 3D karkasas",
			"Vektoriai, matricos, kamera, perspektyva, linijų nukirpimas, .obj modeliai",
			"Kiekvienas 3D taškas keliauja: modelis → pasaulis → kamera → projekcija → dalyba iš w → pikselis. " +
			"Visi žingsniai sujungiami į vieną 4×4 matricą. Po projekcijos w lygus atstumui iki kameros, todėl padalinus iš jo tolimesni objektai tampa mažesni. " +
			"Linijos, išeinančios už kameros matymo lauko ar už jos, nukerpamos dar prieš dalybą iš w.");

		Image img = NewImage(400, 400);
		Wireframe.DrawCube(img, Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero), White);
		section.Pictures.Add(Save(img, "3_kubas", "Kubas iš kampo"));

		img.Clear(Black);
		Camera camera = new Camera(new Vector3(0, 2, 6), new Vector3(0, 0, -4));
		Matrix4x4 rotate = VectorMath.RotationY(0.6f);
		Wireframe.DrawCube(img, VectorMath.Multiply(rotate, VectorMath.Translation(-2, 0, 0)), camera, Red);
		Wireframe.DrawCube(img, VectorMath.Multiply(rotate, VectorMath.Translation(0, 0, -6)), camera, Green);
		Wireframe.DrawCube(img, VectorMath.Multiply(rotate, VectorMath.Translation(4, 0, -12)), camera, Blue);
		section.Pictures.Add(Save(img, "3_perspektyva", "Perspektyva: trys vienodi kubai, kuo toliau – tuo mažesni"));

		if (model != null)
		{
			img = NewImage(600, 600);
			Wireframe.DrawModel(img, model, Program.FitToUnitSize(model), new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero), White);
			section.Pictures.Add(Save(img, "3_modelis", $"Modelis iš .obj failo: {model.NFaces()} trikampių"));
		}
		sections.Add(section);
	}

	private static void DepthBuffers(Model? model)
	{
		Section section = new Section("4. Gylio buferis",
			"Užpildyti 3D trikampiai, gylio buferis, trikampių nukirpimas",
			"Kiekvienam pikseliui saugomas atstumas iki arčiausio jau nupiešto taško. Naujas pikselis piešiamas tik tada, kai jis arčiau. " +
			"Todėl trikampių piešimo tvarka nebesvarbi – tai patikrinta piešiant tuos pačius trikampius atvirkštine tvarka. " +
			"Trikampiai, kurie dalinai yra už kameros, nukerpami ir vėl suskaidomi į trikampius.");

		Image img = NewImage(400, 400);
		DepthBuffer depth = new DepthBuffer(400, 400);
		Solid.DrawModel(img, depth, Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero), Program.CubeColors());
		section.Pictures.Add(Save(img, "4_kubas", "Kiekviena siena kitos spalvos: matomos tik artimiausios"));

		List<Vector3> corners = new List<Vector3>
		{
			new Vector3(-2, -1, -1), new Vector3(2, -1, 1), new Vector3(0, 1.5f, 0),
			new Vector3(-2, 1, 1), new Vector3(2, 1, -1), new Vector3(0, -1.5f, 0)
		};
		img.Clear(Black);
		depth.Clear();
		Solid.DrawModel(img, depth, new Model(corners, new List<int> { 0, 1, 2, 3, 4, 5 }), Matrix4x4.Identity,
			new Camera(new Vector3(0, 0, 5), Vector3.Zero), new Pixel[] { Red, Green });
		section.Pictures.Add(Save(img, "4_kertantys", "Vienas per kitą einantys trikampiai: kiekvienas matomas ten, kur jis arčiau"));

		if (model != null)
		{
			img = NewImage(600, 600);
			Solid.DrawModel(img, new DepthBuffer(600, 600), model, Program.FitToUnitSize(model), new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero),
				Program.RandomColors(model.NFaces(), 1));
			section.Pictures.Add(Save(img, "4_modelis", "Kiekvienas modelio trikampis atsitiktinės spalvos"));
		}
		sections.Add(section);
	}

	private static void Lighting(Model? model)
	{
		Section section = new Section("5. Šviesa",
			"Normalės, Lamberto šviesa, nusisukusių trikampių atmetimas",
			"Kiekvieno trikampio normalė gaunama dviejų kraštinių vektorine sandauga. " +
			"Šviesumas = aplinkos šviesa + (1 − aplinkos šviesa) · max(0, normalė · kryptis į šviesą) (Lamberto dėsnis). " +
			"Nuo kameros nusisukę trikampiai praleidžiami (back-face culling): uždarame objekte jų vis tiek nesimato, o darbo sumažėja beveik perpus.");

		DirectionalLight light = new DirectionalLight(new Vector3(1, 2, 3));
		Image img = NewImage(400, 400);
		Solid.DrawModel(img, new DepthBuffer(400, 400), Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero),
			White, light, cullBackFaces: true);
		section.Pictures.Add(Save(img, "5_kubas", "Šviesa iš viršaus, dešinės ir priekio: kiekviena siena skirtingo šviesumo"));

		if (model != null)
		{
			img = NewImage(600, 600);
			int drawn = Solid.DrawModel(img, new DepthBuffer(600, 600), model, Program.FitToUnitSize(model), new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero),
				new Pixel(220, 220, 220, 255), new DirectionalLight(new Vector3(1, 1, 2)), cullBackFaces: true);
			section.Pictures.Add(Save(img, "5_modelis", $"Apšviestas modelis: nupiešti {drawn} iš {model.NFaces()} trikampių, kiti atmesti"));
		}
		sections.Add(section);
	}

	private static void Textures(Model? model, Texture? texture)
	{
		Section section = new Section("6. Tekstūros",
			"UV koordinatės, perspektyvos pataisymas, TGA failai",
			"Kiekviena viršūnė turi tekstūros koordinates (u, v), kurios nurodo, kuri paveikslėlio vieta prie jos „prisegta“. " +
			"Ekrane tolygiai maišyti galima tik u/w, v/w ir 1/w, todėl kiekviename pikselyje padalinama atgal. " +
			"Be šio pataisymo tolimoji trikampio dalis gauna per daug tekstūros ir ji „lūžta“ per trikampio įstrižainę.");

		Texture board = Texture.Checkerboard(8, 16, White, new Pixel(220, 40, 40, 255));
		Matrix4x4 floor = VectorMath.Multiply(VectorMath.Multiply(VectorMath.RotationX(-MathF.PI / 2), VectorMath.Scaling(3, 1, 6)), VectorMath.Translation(0, -1, -4));
		Camera camera = new Camera(new Vector3(0, 0.5f, 3), new Vector3(0, -0.5f, -2));

		Image img = NewImage(400, 400);
		Solid.DrawModel(img, new DepthBuffer(400, 400), Program.Square(1, 0, 1), floor, camera, White, texture: board, perspectiveCorrect: true);
		section.Pictures.Add(Save(img, "6_grindys", "Su perspektyvos pataisymu: langeliai tiesūs"));

		img.Clear(Black);
		Solid.DrawModel(img, new DepthBuffer(400, 400), Program.Square(1, 0, 1), floor, camera, White, texture: board, perspectiveCorrect: false);
		section.Pictures.Add(Save(img, "6_grindys_be_pataisymo", "Be pataisymo: langeliai lūžta per įstrižainę"));

		img.Clear(Black);
		Solid.DrawModel(img, new DepthBuffer(400, 400), Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero), White,
			new DirectionalLight(new Vector3(1, 2, 3)), cullBackFaces: true, texture: board);
		section.Pictures.Add(Save(img, "6_kubas", "Apšviestas kubas su tekstūra"));

		if (model != null && texture != null)
		{
			img = NewImage(600, 600);
			Solid.DrawModel(img, new DepthBuffer(600, 600), model, Program.FitToUnitSize(model), new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero), White,
				new DirectionalLight(new Vector3(1, 1, 2)), cullBackFaces: true, texture: texture);
			section.Pictures.Add(Save(img, "6_modelis", "Modelis su tekstūra ir šviesa"));
		}
		sections.Add(section);
	}

	private static void Turntable(Model model, Texture? texture)
	{
		int frames = 36;
		Matrix4x4 fit = Program.FitToUnitSize(model);
		Camera camera = new Camera(new Vector3(0, 0.3f, 2.2f), Vector3.Zero);
		DirectionalLight light = new DirectionalLight(new Vector3(1, 1, 2));
		Image img = NewImage(500, 500);
		DepthBuffer depth = new DepthBuffer(500, 500);
		Pixel color = new Pixel(220, 220, 220, 255);
		Stopwatch render = new Stopwatch();

		Section section = new Section("7. Sukamas modelis", "Visas branduolys kartu: animacija, PNG įrašymas", "");
		for (int i = 0; i < frames; i++)
		{
			Matrix4x4 world = VectorMath.Multiply(fit, VectorMath.RotationY(2 * MathF.PI * i / frames));
			render.Start();
			img.Clear(Black);
			depth.Clear();
			Solid.DrawModel(img, depth, model, world, camera, color, light, cullBackFaces: true, texture: texture);
			render.Stop();

			string name = $"7_kadras_{i:D2}.png";
			Png.Save(img, Path.Combine(folder, name));
			section.AnimationFrames.Add(name);
		}

		double perFrame = render.Elapsed.TotalMilliseconds / frames;
		section.Text = $"{frames} kadrai, modelis kiekviename pasuktas {360 / frames}°. Šviesa nejuda, todėl sukantis keičiasi sienų šviesumas. " +
			$"Vienas 500×500 kadras sugeneruojamas vidutiniškai per {perFrame:F1} ms (be PNG įrašymo) – vienu procesoriaus branduoliu, be grafinės plokštės.";
		sections.Add(section);
	}

	//vaivorykštės spalva: t nuo 0 iki 1
	private static Pixel Rainbow(double t)
	{
		double r = 0.5 + 0.5 * Math.Cos(2 * Math.PI * t);
		double g = 0.5 + 0.5 * Math.Cos(2 * Math.PI * (t - 1.0 / 3));
		double b = 0.5 + 0.5 * Math.Cos(2 * Math.PI * (t - 2.0 / 3));
		return new Pixel((byte)Math.Round(255 * r), (byte)Math.Round(255 * g), (byte)Math.Round(255 * b), 255);
	}

	//---------- kūrimo eiga ----------

	//statistika iš pačių šaltinio failų ir git istorija. Skaičiuojama kaskart, todėl visada atitinka tikrą kodą
	private static void History()
	{
		Section section = new Section("Kūrimo eiga", "",
			"Projektas kurtas etapais pagal planą (plan.md): kiekvienas etapas – veikiantis rezultatas, automatiniai testai ir atskiras įrašas git istorijoje. " +
			"Skaičiai suskaičiuoti šio puslapio kūrimo metu iš pačių šaltinio failų (be sugeneruotų bin/obj aplankų).");
		string? root = FindRepositoryRoot();
		if (root == null)
		{
			section.Text += " Šaltinio failai nerasti, todėl statistika praleista.";
			sections.Add(section);
			return;
		}

		string[,] projects =
		{
			{ "Rasterizer", "Piešimo branduolys" },
			{ "Rasterizer.Tests", "Branduolio testai" },
			{ "FlightGame", "Žaidimas „Skrydis“" },
			{ "FlightGame.Tests", "Žaidimo testai" }
		};
		StringBuilder html = new StringBuilder();
		html.Append("<table>\n<tr><th>Projektas</th><th>Paskirtis</th><th class=\"num\">Failai</th><th class=\"num\">Eilutės</th><th class=\"num\">Testai</th></tr>\n");
		int totalFiles = 0;
		int totalLines = 0;
		int totalTests = 0;
		for (int i = 0; i < projects.GetLength(0); i++)
		{
			string directory = Path.Combine(root, projects[i, 0]);
			if (!Directory.Exists(directory))
			{
				continue;
			}
			(int files, int lines, int tests) = CountSource(directory);
			totalFiles += files;
			totalLines += lines;
			totalTests += tests;
			html.Append($"<tr><td><code>{Encode(projects[i, 0])}</code></td><td>{Encode(projects[i, 1])}</td><td class=\"num\">{files}</td><td class=\"num\">{lines}</td><td class=\"num\">{tests}</td></tr>\n");
		}
		html.Append($"<tr class=\"total\"><td>Iš viso</td><td></td><td class=\"num\">{totalFiles}</td><td class=\"num\">{totalLines}</td><td class=\"num\">{totalTests}</td></tr>\n</table>\n");
		html.Append("<p class=\"note\">Testai – automatiniai patikrinimai (<code>dotnet test</code>), kiekvienas atvejis skaičiuojamas atskirai.</p>\n");

		List<string[]> commits = GitLog(root);
		if (commits.Count > 0)
		{
			html.Append($"<h3>Pakeitimų istorija (git, {commits.Count} įrašai)</h3>\n<table>\n<tr><th>Data</th><th>Įrašas</th><th>Aprašymas</th></tr>\n");
			foreach (string[] commit in commits)
			{
				html.Append($"<tr><td class=\"date\">{Encode(commit[1])}</td><td><code>{Encode(commit[0])}</code></td><td>{Encode(commit[2])}</td></tr>\n");
			}
			html.Append("</table>\n");
		}
		section.ExtraHtml = html.ToString();
		sections.Add(section);
	}

	//ieškoma aplanko su Rasterizer.sln: pradedant nuo dabartinio aplanko ir einant aukštyn
	private static string? FindRepositoryRoot()
	{
		string[] starts = { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
		foreach (string start in starts)
		{
			DirectoryInfo? directory = new DirectoryInfo(start);
			while (directory != null)
			{
				if (File.Exists(Path.Combine(directory.FullName, "Rasterizer.sln")))
				{
					return directory.FullName;
				}
				directory = directory.Parent;
			}
		}
		return null;
	}

	//.cs failai, eilutės ir testų atvejai (kiekvienas [Fact] ir kiekvienas [InlineData] - atskiras testas)
	private static (int files, int lines, int tests) CountSource(string directory)
	{
		int files = 0;
		int lines = 0;
		int tests = 0;
		foreach (string file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
		{
			string relative = Path.GetRelativePath(directory, file);
			if (relative.StartsWith("bin" + Path.DirectorySeparatorChar) || relative.StartsWith("obj" + Path.DirectorySeparatorChar))
			{
				continue;
			}
			files++;
			foreach (string line in File.ReadLines(file))
			{
				lines++;
				string trimmed = line.Trim();
				if (trimmed.StartsWith("[Fact") || trimmed.StartsWith("[InlineData"))
				{
					tests++;
				}
			}
		}
		return (files, lines, tests);
	}

	//git istorija nuo seniausio įrašo: { trumpas kodas, data, aprašymas }. Jei git neįdiegtas - tuščias sąrašas
	private static List<string[]> GitLog(string root)
	{
		List<string[]> commits = new List<string[]>();
		try
		{
			ProcessStartInfo info = new ProcessStartInfo("git", "log --reverse --date=short --format=%h%x09%ad%x09%s");
			info.WorkingDirectory = root;
			info.RedirectStandardOutput = true;
			info.UseShellExecute = false;
			info.CreateNoWindow = true;
			info.StandardOutputEncoding = Encoding.UTF8;
			using Process? git = Process.Start(info);
			if (git == null)
			{
				return commits;
			}
			string output = git.StandardOutput.ReadToEnd();
			git.WaitForExit(5000);
			foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
			{
				string[] parts = line.TrimEnd('\r').Split('\t', 3);
				if (parts.Length == 3)
				{
					commits.Add(parts);
				}
			}
		}
		catch (System.ComponentModel.Win32Exception)
		{
			//git nerastas - istorija tiesiog nerodoma
		}
		return commits;
	}

	//---------- puslapis ----------

	private static string Html()
	{
		StringBuilder html = new StringBuilder();
		html.Append(@"<!DOCTYPE html>
<html lang=""lt"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<title>Programinis rasterizatorius ir skrydžio žaidimas C# kalba</title>
<style>
  body { font-family: system-ui, sans-serif; max-width: 1100px; margin: 0 auto; padding: 32px 20px 64px; background: #f6f6f4; color: #1d1d1b; line-height: 1.55; }
  h1 { font-size: 30px; margin-bottom: 4px; }
  .lead { font-size: 17px; color: #444; max-width: 780px; }
  h2 { font-size: 22px; margin: 48px 0 6px; border-top: 1px solid #ddd; padding-top: 28px; }
  h3 { font-size: 17px; margin: 28px 0 8px; }
  .text { max-width: 780px; color: #333; white-space: pre-line; }
  .pictures { display: flex; flex-wrap: wrap; gap: 20px; margin-top: 16px; }
  figure { margin: 0; flex: 1 1 300px; max-width: 520px; }
  figure img { width: 100%; display: block; border-radius: 6px; image-rendering: pixelated; background: #000; }
  figcaption { font-size: 14px; color: #555; margin-top: 6px; }
  .pipeline { font-family: ui-monospace, monospace; background: #fff; border: 1px solid #ddd; border-radius: 6px; padding: 10px 14px; display: inline-block; margin-top: 8px; }
  code { font-family: ui-monospace, monospace; background: #e9e9e6; padding: 1px 5px; border-radius: 4px; }
  table { border-collapse: collapse; margin-top: 12px; font-size: 14px; background: #fff; }
  th, td { text-align: left; padding: 5px 12px; border-bottom: 1px solid #e3e3e0; vertical-align: top; }
  th { font-weight: 600; color: #444; }
  td.num, th.num { text-align: right; font-variant-numeric: tabular-nums; }
  td.date { white-space: nowrap; color: #555; }
  tr.total td { font-weight: 600; border-top: 2px solid #ccc; }
  .note { font-size: 13px; color: #666; }
  .timeline td:first-child { white-space: nowrap; }
  .timeline a { color: #1d5fb4; text-decoration: none; }
  .legend { display: flex; gap: 18px; flex-wrap: wrap; font-size: 14px; color: #333; margin-top: 10px; }
  .legend span::before { content: """"; display: inline-block; width: 18px; height: 3px; border-radius: 2px; background: var(--c); vertical-align: middle; margin-right: 6px; }
  details { margin-top: 10px; font-size: 14px; }
  .animation { margin-top: 16px; max-width: 720px; width: 100%; border-radius: 6px; background: #000; display: block; image-rendering: pixelated; }
  button { margin-top: 8px; font-size: 14px; padding: 6px 14px; border-radius: 6px; border: 1px solid #bbb; background: #fff; cursor: pointer; }
  footer { margin-top: 56px; border-top: 1px solid #ddd; padding-top: 20px; font-size: 14px; color: #555; }
</style>
<script>
  //animacija iš atskirų PNG kadrų su mygtuku ""sustabdyti / tęsti""
  function animate(imageId, buttonId, frames, milliseconds) {
    frames.forEach(f => { const i = new Image(); i.src = f; });
    let index = 0;
    let running = true;
    const img = document.getElementById(imageId);
    setInterval(() => { if (running) { index = (index + 1) % frames.length; img.src = frames[index]; } }, milliseconds);
    document.getElementById(buttonId).onclick = (e) => {
      running = !running;
      if (running) { e.target.textContent = ""Sustabdyti""; } else { e.target.textContent = ""Tęsti""; }
    };
  }
</script>
</head>
<body>
<h1>Programinis rasterizatorius ir skrydžio žaidimas C# kalba</h1>
<p class=""lead"">Visi vaizdai sukurti be grafinės plokštės ir be grafikos bibliotekų: kiekvieno pikselio spalvą apskaičiuoja pati programa.
Projektas eina nuo vieno pikselio iki apšviesto 3D modelio su tekstūra, o ant šio piešimo branduolio pastatytas žaidimas – skrydis virš sugeneruotos salos.</p>
<div class=""pipeline"">modelis → matricos → nukirpimas → rasterizavimas → gylio buferis → šviesa ir tekstūra → paveikslėlis → langas</div>

<h2>Etapai</h2>
<table class=""timeline"">
<tr><th>Etapas</th><th>Kas padaryta</th></tr>
<tr><td>Pradžia</td><td>C# pagrindai, paveikslėlis atmintyje (vienmatis pikselių masyvas), įrašymas PPM formatu, pirmieji testai</td></tr>
");
		for (int i = 0; i < sections.Count; i++)
		{
			if (sections[i].Summary.Length > 0)
			{
				html.Append($"<tr><td><a href=\"#s{i}\">{Encode(sections[i].Title)}</a></td><td>{Encode(sections[i].Summary)}</td></tr>\n");
			}
		}
		html.Append("</table>\n");

		for (int i = 0; i < sections.Count; i++)
		{
			Section section = sections[i];
			html.Append($"\n<h2 id=\"s{i}\">{Encode(section.Title)}</h2>\n<p class=\"text\">{Encode(section.Text)}</p>\n");
			if (section.Pictures.Count > 0)
			{
				html.Append("<div class=\"pictures\">\n");
				foreach (Picture picture in section.Pictures)
				{
					html.Append($"  <figure><img src=\"{picture.File}\" alt=\"{Encode(picture.Caption)}\"><figcaption>{Encode(picture.Caption)}</figcaption></figure>\n");
				}
				html.Append("</div>\n");
			}
			if (section.AnimationFrames.Count > 0)
			{
				html.Append($"<img class=\"animation\" id=\"animation{i}\" src=\"{section.AnimationFrames[0]}\" alt=\"{Encode(section.Title)}\">\n");
				html.Append($"<button id=\"toggle{i}\">Sustabdyti</button>\n");
				html.Append($"<script>animate(\"animation{i}\", \"toggle{i}\", [");
				html.Append(string.Join(", ", section.AnimationFrames.Select(f => "\"" + f + "\"")));
				html.Append($"], {section.FrameMilliseconds});</script>\n");
			}
			html.Append(section.ExtraHtml);
		}

		html.Append(@"
<footer>
<p><b>Kaip paleisti.</b> Iš projekto šaknies. Žaidimas: <code>dotnet run --project FlightGame -c Release</code>. Šis puslapis: <code>dotnet run --project FlightGame -c Release -- demo</code> (tik branduolio dalys: <code>dotnet run --project Rasterizer -c Release -- demo</code>). Neprivalomas paskutinis argumentas – kelias iki .obj failo; tekstūra ieškoma šalia jo, pavadinimu <code>&lt;modelis&gt;_diffuse.tga</code>. Puslapis ir visi paveikslėliai sukuriami iš naujo kiekvieną kartą.</p>
<p><b>Valdymas žaidime.</b> ↓/↑ – nosis aukštyn/žemyn (kaip vairalazdė), ←/→ – posvyris, A/D – vairas, W/S – trauka, C – kamera, R – iš naujo, P – pauzė, Esc – išeiti.</p>
<p><b>Testai.</b> Iš projekto šaknies: <code>dotnet test</code>. Tikrinami pikseliai, linijos, trikampiai, matricos, kamera, nukirpimas, gylio buferis, šviesa, tekstūros, failai, žaidimo ciklas, klaviatūra, vaizdo perdavimas į langą, reljefas, skrydžio fizika, kamera ir žaidimo taisyklės.</p>
<p><b>Priemonės.</b> C#, .NET 9, WinForms (tik langui). Iš <code>System.Numerics</code> naudojami vektorių ir kvaternionų tipai bei kameros ir perspektyvos matricos. Linijos, trikampiai, nukirpimas, gylio buferis, šviesa, tekstūros, TGA skaitymas, PNG rašymas, triukšmas, reljefas ir skrydžio fizika parašyti savarankiškai. Modelis – iš TinyRenderer pamokų.</p>
</footer>
</body>
</html>
");
		return html.ToString();
	}

	private static string Encode(string text)
	{
		return WebUtility.HtmlEncode(text);
	}
}
