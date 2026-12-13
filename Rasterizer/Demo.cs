using System.Diagnostics;
using System.Net;
using System.Numerics;
using System.Text;

//demonstracija: per kelias sekundes sukuria pagrindinius paveikslėlius (PNG) ir index.html puslapį su paaiškinimais.
//paleidimas iš Rasterizer aplanko: dotnet run -c Release -- demo [kelias iki .obj]
public static class Demo
{
	//vienas paveikslėlis puslapyje
	private class Picture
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
	private class Section
	{
		public string Title;
		public string Text;
		public List<Picture> Pictures = new List<Picture>();
		public List<string> AnimationFrames = new List<string>();

		public Section(string title, string text)
		{
			Title = title;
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

	public static void Run(string outputFolder, string modelPath)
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

		string page = Path.Combine(folder, "index.html");
		File.WriteAllText(page, Html(), new UTF8Encoding(false));
		total.Stop();
		Console.WriteLine($"\nBaigta per {total.Elapsed.TotalSeconds:F1} s. Atidarykite {Path.GetFullPath(page)}");
	}

	private static void Step(string name, Action action)
	{
		Stopwatch watch = Stopwatch.StartNew();
		action();
		watch.Stop();
		Console.WriteLine($"{name,-22} {watch.Elapsed.TotalMilliseconds,7:F0} ms");
	}

	private static Picture Save(Image img, string name, string caption)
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

	//---------- dalys ----------

	private static void Lines()
	{
		Section section = new Section("1. Linijos",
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

		Section section = new Section("7. Sukamas modelis", "");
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

	//---------- puslapis ----------

	private static string Html()
	{
		StringBuilder html = new StringBuilder();
		html.Append(@"<!DOCTYPE html>
<html lang=""lt"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<title>Programinis rasterizatorius C# kalba</title>
<style>
  body { font-family: system-ui, sans-serif; max-width: 1100px; margin: 0 auto; padding: 32px 20px 64px; background: #f6f6f4; color: #1d1d1b; line-height: 1.55; }
  h1 { font-size: 30px; margin-bottom: 4px; }
  .lead { font-size: 17px; color: #444; max-width: 780px; }
  h2 { font-size: 22px; margin: 48px 0 6px; border-top: 1px solid #ddd; padding-top: 28px; }
  .text { max-width: 780px; color: #333; }
  .pictures { display: flex; flex-wrap: wrap; gap: 20px; margin-top: 16px; }
  figure { margin: 0; flex: 1 1 300px; max-width: 520px; }
  figure img { width: 100%; display: block; border-radius: 6px; image-rendering: pixelated; background: #000; }
  figcaption { font-size: 14px; color: #555; margin-top: 6px; }
  .pipeline { font-family: ui-monospace, monospace; background: #fff; border: 1px solid #ddd; border-radius: 6px; padding: 10px 14px; display: inline-block; margin-top: 8px; }
  code { font-family: ui-monospace, monospace; background: #e9e9e6; padding: 1px 5px; border-radius: 4px; }
  #animation { max-width: 500px; width: 100%; border-radius: 6px; background: #000; display: block; }
  button { margin-top: 8px; font-size: 14px; padding: 6px 14px; border-radius: 6px; border: 1px solid #bbb; background: #fff; cursor: pointer; }
  footer { margin-top: 56px; border-top: 1px solid #ddd; padding-top: 20px; font-size: 14px; color: #555; }
</style>
</head>
<body>
<h1>Programinis rasterizatorius C# kalba</h1>
<p class=""lead"">Visi vaizdai sukurti be grafinės plokštės ir be grafikos bibliotekų: kiekvieno pikselio spalvą apskaičiuoja pati programa.
Projektas eina nuo vieno pikselio iki apšviesto 3D modelio su tekstūra.</p>
<div class=""pipeline"">.obj modelis → matricos → nukirpimas → rasterizavimas → gylio buferis → šviesa ir tekstūra → paveikslėlis</div>
");

		foreach (Section section in sections)
		{
			html.Append($"\n<h2>{Encode(section.Title)}</h2>\n<p class=\"text\">{Encode(section.Text)}</p>\n");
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
				html.Append($"<img id=\"animation\" src=\"{section.AnimationFrames[0]}\" alt=\"Sukamas modelis\">\n");
				html.Append("<button id=\"toggle\">Sustabdyti</button>\n");
				html.Append("<script>\n  const frames = [");
				html.Append(string.Join(", ", section.AnimationFrames.Select(f => "\"" + f + "\"")));
				html.Append(@"];
  frames.forEach(f => { const i = new Image(); i.src = f; });
  let index = 0;
  let running = true;
  const img = document.getElementById(""animation"");
  setInterval(() => { if (running) { index = (index + 1) % frames.length; img.src = frames[index]; } }, 80);
  document.getElementById(""toggle"").onclick = (e) => { running = !running; e.target.textContent = running ? ""Sustabdyti"" : ""Tęsti""; };
</script>
");
			}
		}

		html.Append(@"
<footer>
<p><b>Kaip paleisti.</b> Iš <code>Rasterizer</code> aplanko: <code>dotnet run -c Release -- demo</code> (neprivaloma: kelias iki .obj failo; tekstūra ieškoma šalia jo, pavadinimu <code>&lt;modelis&gt;_diffuse.tga</code>). Šis puslapis ir visi paveikslėliai sukuriami iš naujo kiekvieną kartą.</p>
<p><b>Testai.</b> Iš projekto šaknies: <code>dotnet test</code>. Automatiniai testai tikrina pikselių ribas, linijas, trikampius, matricas, kamerą, nukirpimą, gylio buferį, šviesą, tekstūras ir failų skaitymą.</p>
<p><b>Priemonės.</b> C#, .NET 9; iš <code>System.Numerics</code> naudojami tik vektorių tipai ir kameros bei perspektyvos matricos. Linijos, trikampiai, nukirpimas, gylio buferis, šviesa, tekstūros, TGA skaitymas ir PNG rašymas parašyti savarankiškai. Modelis – iš TinyRenderer pamokų.</p>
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
