using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace FlightGame;

//žaidimo dalys demonstraciniam puslapiui. Branduolio Demo sukuria savo dalis, o šios prisideda po jų.
//visi vaizdai piešiami tuo pačiu kodu kaip žaidime, tik be lango
public static class GameDemo
{
	private const float Dt = (float)Game.StepSeconds;

	//grafiko spalvos: patikrinta kategorinė paletė (mėlyna, oranžinė, žalsvai mėlyna), atskiriama ir neskiriantiems spalvų
	private static readonly Pixel[] SeriesColors =
	{
		new Pixel(0x25, 0x7d, 0xe0, 255),
		new Pixel(0xf4, 0x72, 0x30, 255),
		new Pixel(0x00, 0xb8, 0x94, 255)
	};
	private static readonly string[] SeriesHex = { "#257de0", "#f47230", "#00b894" };

	//skaičiai puslapyje lietuviškai: dešimtainis kablelis, ne taškas (3,8 ms)
	private static readonly CultureInfo Lithuanian = CultureInfo.GetCultureInfo("lt-LT");

	public static void Run(string folder, string modelPath)
	{
		Demo.Run(folder, modelPath, () =>
		{
			Demo.Step("8. Langas ir ciklas", Window);
			Demo.Step("9. Sala", Island);
			Demo.Step("10. Lėktuvas", PlaneAndPhysics);
			Demo.Step("11. Skrydis", Flight);
		});
	}

	//---------- 8. langas ----------

	private static void Window()
	{
		Game game = new Game();
		int frames = 60;
		Stopwatch watch = Stopwatch.StartNew();
		for (int i = 0; i < frames; i++)
		{
			game.Update(Dt, new Input());
			game.Render();
		}
		watch.Stop();
		double milliseconds = watch.Elapsed.TotalMilliseconds / frames;

		Demo.Section section = new Demo.Section("8. Langas ir žaidimo ciklas",
			"WinForms langas, Windows žinučių eilė, fiksuoto žingsnio žaidimo ciklas, klaviatūra",
			"Piešimo branduolys apie langus nieko nežino: jis piešia į savo Image. Žaidimas pridėtas kaip atskiras projektas, o branduolys liko nepakeistas (pridėtas tik greitas pikselių skaitymas ir kameros „viršaus“ kryptis).\n" +
			"Windows programa gyvena žinučių cikle: sistema į eilę deda žinutes („paspaustas klavišas“, „perpiešk langą“), o programa jas apdoroja po vieną. Žaidimas piešia tada, kai eilė tuščia (Application.Idle + PeekMessage), todėl nei langas nestabdo žaidimo, nei žaidimas lango.\n" +
			"Logika skaičiuojama fiksuotais 1/60 s žingsniais, nepriklausomai nuo kadrų skaičiaus per sekundę: lėtas kompiuteris per kadrą padaro kelis žingsnius, greitas – kartais nė vieno. Todėl lėktuvas visur skrenda vienodai.\n" +
			"Kadras (480×270) perrašomas į Windows Bitmap per LockBits (spalvų tvarka R,G,B → B,G,R) ir padidinamas lange neprarandant proporcijų. " +
			$"Šio puslapio kūrimo metu vienas kadras su reljefu ir lėktuvu nupieštas vidutiniškai per {milliseconds.ToString("F1", Lithuanian)} ms – apie {(1000 / milliseconds).ToString("F0", Lithuanian)} kadrų per sekundę vienu procesoriaus branduoliu.");
		section.Pictures.Add(Demo.Save(game.Frame(), "8_zaidimas", $"Žaidimo kadras: {game.TrianglesDrawn()} trikampių, vaizdas iš už lėktuvo"));
		Demo.Add(section);
	}

	//---------- 9. sala ----------

	private static void Island()
	{
		Demo.Section section = new Demo.Section("9. Sugeneruota sala",
			"Triukšmas (value noise), aukščių žemėlapis, reljefo tinklelis, spalvos pagal aukštį ir statumą",
			"Paprastas atsitiktinumas duotų dygliuotą reljefą, todėl naudojamas tolygus triukšmas: atsitiktiniai skaičiai tik tinklelio taškuose, o tarp jų – tolygus perėjimas (kreivė 3t² − 2t³). " +
			"Sudėjus 5 sluoksnius, kurių kiekvienas 2 kartus smulkesnis ir žemesnis, gaunami kalnai su kalvomis ir nelygumais. " +
			"Aukštis pakeliamas kvadratu (lygesnės žemumos, statesni kalnai) ir mažinamas link kraštų, todėl pasaulio pakraštys visada jūra. " +
			"Ta pati sėkla visada duoda tą pačią salą.\n" +
			"Aukščių tinklelis 65×65 virsta 8192 trikampiais. Spalva parenkama pagal aukštį ir statumą: smėlis prie vandens, uolos ant stačių šlaitų, sniegas tik ant aukštų ir ne per stačių viršūnių. " +
			"Funkcija HeightAt grąžina tikslų aukštį ant nupiešto trikampio – pagal ją nustatoma, ar lėktuvas atsitrenkė.");

		ValueNoise noise = new ValueNoise(7);
		int size = 256;
		Image layer = new Image(size, size);
		Image layers = new Image(size, size);
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				layer.SetPixel(x, y, Gray(noise.Value(x / 32f, y / 32f)));
				layers.SetPixel(x, y, Gray(noise.Fractal(x / 64f, y / 64f, Terrain.Octaves)));
			}
		}
		section.Pictures.Add(Demo.Save(layer, "9_triuksmas_1", "Vienas triukšmo sluoksnis: tolygios dėmės"));
		section.Pictures.Add(Demo.Save(layers, "9_triuksmas_5", "Penki sluoksniai kartu: smulkių detalių atsiranda"));

		World world = new World(7);
		Terrain terrain = world.Terrain;
		Image heights = new Image(size, size);
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				float worldX = terrain.Start() + (x + 0.5f) / size * terrain.Size();
				float worldZ = terrain.Start() + (y + 0.5f) / size * terrain.Size();
				float h = terrain.HeightAt(worldX, worldZ);
				if (h <= Terrain.SeaLevel)
				{
					heights.SetPixel(x, y, new Pixel(20, 40, 80, 255)); //jūra
				}
				else
				{
					heights.SetPixel(x, y, Gray(0.25f + 0.75f * h / terrain.MaxHeight));
				}
			}
		}
		section.Pictures.Add(Demo.Save(heights, "9_auksciai", "Salos aukščiai (šviesiau – aukščiau): kraštai nuleisti po vandeniu"));

		Image map = new Image(400, 400);
		DepthBuffer depth = new DepthBuffer(400, 400);
		map.Clear(Game.Sky);
		Camera above = new Camera(new Vector3(0, 800, 0), Vector3.Zero, 45);
		above.Up = -Vector3.UnitZ; //šiaurė (-z) viršuje, kaip žemėlapyje
		above.Far = 2000;
		world.Draw(map, depth, above);
		section.Pictures.Add(Demo.Save(map, "9_zemelapis", "Sala iš viršaus: nupiešta tuo pačiu 3D branduoliu"));

		Image view = new Image(Game.Width, Game.Height);
		DepthBuffer viewDepth = new DepthBuffer(Game.Width, Game.Height);
		view.Clear(Game.Sky);
		Camera side = new Camera(new Vector3(0, 260, 480), new Vector3(0, 0, -40), 60);
		side.Far = 2000;
		int drawn = world.Draw(view, viewDepth, side);
		section.Pictures.Add(Demo.Save(view, "9_sala", $"Sala iš šono: nupiešta {drawn} trikampių, šlaitai į saulę šviesesni"));
		Demo.Add(section);
	}

	private static Pixel Gray(float t)
	{
		byte v = (byte)Math.Clamp(MathF.Round(t * 255), 0, 255);
		return new Pixel(v, v, v, 255);
	}

	//---------- 10. lėktuvas ir fizika ----------

	private static void PlaneAndPhysics()
	{
		Demo.Section section = new Demo.Section("10. Lėktuvas ir skrydžio fizika",
			"Kvaternionai, jėgos ir keliamoji jėga, „stall“, sekanti kamera, susidūrimai",
			"Kas 1/60 s: vairai suka lėktuvą aplink jo paties ašis; pasviręs lėktuvas suka (g · tan(posvyris) / greitis); veikia sunkis, trauka, pasipriešinimas (∝ v²) ir keliamoji jėga; oras pasuka judėjimą ten, kur rodo nosis (keičiama tik kryptis, ne greitis); nosis pamažu atsisuka į judėjimo kryptį kaip vėtrungė.\n" +
			"Keliamoji jėga paleidus vairalazdę lygi g · (v / 30 m/s)²: greičiau skrendant lėktuvas pats kyla, lėčiau – nuleidžia nosį. Sparnai daugiau nei g · (v / 17 m/s)² sukurti negali – lėčiau nei 17 m/s jie nebeišlaiko lėktuvo („stall“).\n" +
			"Pasisukimas saugomas kvaternionu, o ne trimis kampais: su kampais, nosį pakėlus statmenai, du sukimai sutampa ir vienas pasimeta („gimbal lock“).\n" +
			"Fizikos klaidos rastos simuliuojant prieš rašant testus: pirmoje versijoje posūkis didindavo greitį (energija iš niekur), o visa trauka lėktuvą apversdavo kilpa. Grafike – pataisytos fizikos elgesys.\n" +
			"Kamera „vejasi“ lėktuvą (1 − e^(−k·dt), todėl nepriklauso nuo kadrų dažnio) ir nenusileidžia po žeme. Susidūrimas tikrinamas nosyje, abiejų sparnų galuose ir pilve.");

		//lėktuvas iš arti
		PlaneModel model = new PlaneModel();
		Image close = new Image(400, 300);
		close.Clear(Game.Sky);
		Camera camera = new Camera(new Vector3(-9, 4.5f, -9), new Vector3(0, 0, 0.3f), 50);
		model.Draw(close, new DepthBuffer(400, 300), Matrix4x4.Identity, camera, new DirectionalLight(new Vector3(0.5f, 0.8f, 0.3f), 0.35f), 0.4f);
		section.Pictures.Add(Demo.Save(close, "10_lektuvas", $"Lėktuvas iš {model.PartCount()} ištemptų kubų ({model.TriangleCount()} trikampiai)"));

		section.Pictures.Add(Demo.Save(AltitudeChart(out string table), "10_grafikas",
			"Aukščio pokytis per 30 s, rankos nuo vairalazdės. Horizontaliai – laikas (tinklelis kas 5 s), vertikaliai – aukštis (tinklelis kas 50 m, tamsesnė linija – pradinis aukštis)"));

		section.ExtraHtml = "<div class=\"legend\">" +
			$"<span style=\"--c:{SeriesHex[0]}\">1 s patraukta vairalazdė, tada paleista</span>" +
			$"<span style=\"--c:{SeriesHex[1]}\">pradžia per lėtai (8 m/s, „stall“)</span>" +
			$"<span style=\"--c:{SeriesHex[2]}\">visa trauka</span></div>\n" +
			"<p class=\"note\">Visais trim atvejais lėktuvas pats grįžta į ramų skrydį: po manevro nurimsta, po „stall“ nuleidžia nosį ir įgauna greitį, su visa trauka kyla pastoviu kampu, o ne verčiasi kilpa.</p>\n" +
			table;
		Demo.Add(section);
	}

	//trys scenarijai, piešiami savo Bresenhamo linijomis. table - tie patys skaičiai HTML lentelėje
	private static Image AltitudeChart(out string table)
	{
		float seconds = 30;
		int samples = (int)MathF.Round(seconds / Dt); //ne (int): 30 / (1/60f) slankiuoju kableliu = 1799.9999, o reikia 1800
		float[][] series = new float[3][];
		for (int s = 0; s < 3; s++)
		{
			series[s] = new float[samples + 1];
			float speed = Plane.CruiseSpeed;
			if (s == 1)
			{
				speed = 8;
			}
			Plane plane = new Plane(new Vector3(0, 500, 0), new Vector3(0, 0, -speed), Plane.LevelThrottle());
			for (int i = 0; i <= samples; i++)
			{
				series[s][i] = plane.Position.Y - 500;
				PlaneControls controls = new PlaneControls();
				if (s == 0 && i < 60)
				{
					controls.Pitch = 1;
				}
				if (s == 2)
				{
					controls.Throttle = 1;
				}
				plane.Step(Dt, controls);
			}
		}

		//vertikali skalė: nuo mažiausio iki didžiausio aukščio, suapvalinta iki 50 m
		float min = 0;
		float max = 0;
		foreach (float[] values in series)
		{
			foreach (float v in values)
			{
				min = MathF.Min(min, v);
				max = MathF.Max(max, v);
			}
		}
		min = MathF.Floor(min / 50) * 50;
		max = MathF.Ceiling(max / 50) * 50;

		int width = 720;
		int height = 320;
		int margin = 14;
		Image img = new Image(width, height);
		img.Clear(new Pixel(255, 255, 255, 255));
		Pixel grid = new Pixel(0xe6, 0xe6, 0xe6, 255);
		Pixel zero = new Pixel(0x9a, 0x9a, 0x9a, 255);

		int X(float t)
		{
			return margin + (int)MathF.Round(t / seconds * (width - 2 * margin - 1));
		}
		int Y(float h)
		{
			return height - margin - 1 - (int)MathF.Round((h - min) / (max - min) * (height - 2 * margin - 1));
		}

		for (float t = 0; t <= seconds; t += 5)
		{
			img.DrawLineBresenham(X(t), Y(min), X(t), Y(max), grid);
		}
		for (float h = min; h <= max; h += 50)
		{
			Pixel color = grid;
			if (h == 0)
			{
				color = zero;
			}
			img.DrawLineBresenham(X(0), Y(h), X(seconds), Y(h), color);
		}

		for (int s = 0; s < 3; s++)
		{
			for (int i = 1; i <= samples; i++)
			{
				int x0 = X((i - 1) * Dt);
				int y0 = Y(series[s][i - 1]);
				int x1 = X(i * Dt);
				int y1 = Y(series[s][i]);
				img.DrawLineBresenham(x0, y0, x1, y1, SeriesColors[s]);
				img.DrawLineBresenham(x0, Math.Min(y0 + 1, height - 1), x1, Math.Min(y1 + 1, height - 1), SeriesColors[s]); //2 pikselių storio linija
			}
		}

		StringBuilder html = new StringBuilder();
		html.Append("<details><summary>Rodyti grafiko skaičius lentelėje</summary>\n<table>\n<tr><th class=\"num\">Laikas, s</th><th class=\"num\">Patraukta ir paleista, m</th><th class=\"num\">Per lėtai, m</th><th class=\"num\">Visa trauka, m</th></tr>\n");
		for (int t = 0; t <= (int)seconds; t += 5)
		{
			int i = (int)MathF.Round(t / Dt);
			html.Append($"<tr><td class=\"num\">{t}</td>");
			for (int s = 0; s < 3; s++)
			{
				html.Append($"<td class=\"num\">{series[s][i].ToString("+0;−0;0", Lithuanian)}</td>");
			}
			html.Append("</tr>\n");
		}
		html.Append("</table>\n</details>\n");
		table = html.ToString();
		return img;
	}

	//---------- 11. skrydis ----------

	//įrašytas skrydis: tie patys žingsniai, kaip žaidžiant, tik klavišus "spaudžia" scenarijus
	private static void Flight()
	{
		Game game = new Game();
		Input input = new Input();
		Demo.Section section = new Demo.Section("11. Skrydis", "Įrašytas skrydis žaidime: kilimas, posūkis, vaizdas iš kabinos", "");

		float seconds = 14;
		int stepsPerFrame = 6; //kadras kas 0.1 s
		int steps = (int)MathF.Round(seconds / Dt);
		Stopwatch render = new Stopwatch();
		int frames = 0;
		bool cockpitSaved = false;
		bool bankSaved = false;
		for (int i = 0; i <= steps; i++)
		{
			float t = i * Dt;
			//scenarijus: trauka kilimui, posūkis į dešinę virš sąsiaurio tarp salų (jo viduryje - vaizdas iš kabinos), išsilyginimas
			Set(input, GameKey.ThrottleUp, t < 3);
			Set(input, GameKey.RollRight, t >= 2.5f && t < 2.75f);
			Set(input, GameKey.PitchUp, t >= 2.75f && t < 8 && i % 20 == 0); //truputį traukiama (5%), kad posūkyje neprarastų aukščio
			Set(input, GameKey.RollLeft, t >= 8 && t < 8.25f);
			Set(input, GameKey.ThrottleDown, t >= 8 && t < 9.3f);
			Set(input, GameKey.SwitchCamera, (t >= 5.5f && t < 5.55f) || (t >= 9 && t < 9.05f));
			game.Update(Dt, input);
			input.EndStep();

			if (i % stepsPerFrame == 0)
			{
				render.Start();
				game.Render();
				render.Stop();
				string name = $"11_kadras_{frames:D3}.png";
				Png.Save(game.Frame(), Path.Combine(Demo.Folder(), name));
				section.AnimationFrames.Add(name);
				frames++;

				if (!bankSaved && t >= 4.5f)
				{
					section.Pictures.Add(Demo.Save(game.Frame(), "11_posukis", "Posūkis: pasviręs lėktuvas suka į dešinę virš sąsiaurio"));
					bankSaved = true;
				}
				if (!cockpitSaved && t >= 6.5f)
				{
					section.Pictures.Add(Demo.Save(game.Frame(), "11_kabina", "Vaizdas iš kabinos: horizontas pasvyra kartu su lėktuvu"));
					cockpitSaved = true;
				}
			}
		}

		section.FrameMilliseconds = 100;
		string result = "lėktuvas skrenda toliau";
		if (game.State() == GameState.Crashed)
		{
			result = "lėktuvas atsitrenkė";
		}
		section.Text = $"{seconds} s skrydis, įrašytas žaidimo kodu: tie patys fiksuoti 1/60 s žingsniai ir ta pati fizika, tik klavišus „spaudžia“ scenarijus (visa trauka, posūkis į dešinę virš sąsiaurio tarp salų, jo metu vaizdas iš kabinos, išsilyginimas). " +
			$"{frames} kadrai po 0,1 s; vienas kadras nupieštas vidutiniškai per {(render.Elapsed.TotalMilliseconds / frames).ToString("F1", Lithuanian)} ms. Pabaigoje {result}. " +
			"Žaidžiant tą patį galima daryti klaviatūra (valdymas – puslapio apačioje).";
		Demo.Add(section);
	}

	private static void Set(Input input, GameKey key, bool down)
	{
		if (down && !input.IsDown(key))
		{
			input.Press(key);
		}
		if (!down && input.IsDown(key))
		{
			input.Release(key);
		}
	}
}
