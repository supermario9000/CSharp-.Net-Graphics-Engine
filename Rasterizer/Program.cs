using System;
using System.Diagnostics;
using System.Numerics;
using System.Reflection.Metadata;
using System.Threading;
using System.Globalization;
//struct/class darau public dėl paprastumo dirbti
//visi jų kintamieji nustatyti public, nes kitaip jie būtų default - private
public class Image
{
	public int width;
	public int height;
	private Pixel[] ekranas; //perdarau i vienmati masyva, kad uzimtu maziau atminties ir nebutu error'ų išeinant už ribų
	//ekranas privatus todėl, kad jam skaityti ar rašyti sukūriau specialius metodus, kuriuos ir noriu, kad naudotų programa.

	//konstruktorius
	public Image(int width, int height)
	{
		if (width <= 0 || height <= 0)
		{
			//naudoju paprastą throw, nes try catch metodai yra aukstesnio lygmens funkcijoms
			throw new ArgumentException("Width and height must be positive");
		}

		this.width = width;
		this.height = height;
		ekranas = new Pixel[height * width]; //apkeičiu koordinates, kad būtų lengviau dirbti. Toliau visur masyve naudoju [y,x]
	}

	public void SetPixel(int x, int y, Pixel color)
	{
		//jei prasoma uz ribu:
		if (x < 0 || x >= width || y < 0 || y >= height)
		{
			throw new ArgumentException("The pixel's coordinates must be inside the image's bounds");
		}

		ekranas[y * width + x] = color; //taip iš esmės padaromas 2d masyvas iš 1d
	}

	public Pixel GetPixel(int x, int y)
	{
		if (x < 0 || x >= width || y < 0 || y >= height)
		{
			throw new ArgumentException("The pixel's coordinates must be inside the image's bounds");
		}
		return ekranas[y * width + x]; // grąžinama kopija, nes Pixel yra struct
	}

	//visi pikseliai iš karto, tik skaitymui (eilutė po eilutės, kaip ekranas[y*width+x]).
	//reikalinga langui: kas kadrą kviesti GetPixel kiekvienam pikseliui būtų per lėta.
	//ReadOnlySpan - "langas" į tą patį masyvą be kopijavimo, per kurį nieko negalima pakeisti
	public ReadOnlySpan<Pixel> Pixels()
	{
		return ekranas;
	}

	public void Clear(Pixel color) //visą ekraną nudažome viena spalva
	{
		Array.Fill(ekranas,color); //ši funkcija būtų 2 ciklai, jei būtų 2d masyvas.
	}
	//default parametrai Clear funkcijai:
	public void Clear()
	{
		Clear(new Pixel(0,0,0,255)); // negalima įrašyti į pagrindinę funkciją, nes yra žodelis "new", kuris yra ne konstanta.
	}

	//surašo nuotrauką ppm formatu. Rašo į bet kokį TextWriter (failą arba tekstą atmintyje), todėl testams nereikia kurti failų
	public void WritePpm(TextWriter writer)
	{
		//ppm formatas:
		//P3 (arba P6) - headeris, kuris nustato, kokiu formatu rašomi duomenys (ascii/binary)
		//x y - nuotraukos dimensijos (width height)
		//255 - maksimalus spalvos intensyvumas
		//x0y0  x1y0  ...  xny0 - pikseliu spalvu matrica / ekranas
		//x0y1  x1y1  ...  xny1 - du tarpai tarp pikselių.
		//....  ....  ...  ....
		//x0yn  x1yn  ...  xnyn
		
		//Tačiau ppm nepalaiko rgb(A) alpha skaičiaus, todėl jis čia nenaudojamas.

		writer.WriteLine("P3");
		writer.WriteLine(width + " " + height);
		writer.WriteLine("255");

		//surašome pačią pikselių matricą
		for(int y = 0; y < height; y++)
		{
			for(int x = 0; x < width; x++)
			{
				Pixel p = GetPixel(x,y);
				writer.Write(p.R + " " + p.G + " " + p.B + "  "); // gale du tarpai, taip atskiriami pikseliai ppm faile
			}
			writer.WriteLine();
		}
	}

	//Žemiau pateikiami metodai skirti figūroms braižyti:
	public void DrawLine(int x0, int y0, int x1, int y1, Pixel color) // Bresenhamo 2-3.5 x greitesnis algoritmas, o skirtumas tik 1%, todel sitas nenaudojamas
	{
		//algoritmo idėja: 
		//1. pagal pitagorą apsiskaičiuojame, kokio ilgio turi gautis tiesė (vektorius)
		//2. dedame žingsnį pagal liniją nuo x0, link x1 (kuriame pikselyje linija tuo metu)
		//žingsnis dedamas pagal padalinimą (padalinami dx, dy. Maksimumas - žingsnių skaičius. Todėl mažesnis d(x ar y) turės mažesnius žingsnius)
		//tuomet apvaliname į žemesnę pusę kas žingsnį kiekvieną x ir y.
		//3. kartojame kol baigiasi žingsniai.
		//Pasidarome Pitagoro teoremą (nes apimtų ir vienos ašies ir dviejų ašių tieses)
		int dx = x1 - x0;
		int dy = y1 - y0;
		int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));

		for (int i = 0; i <= steps; i++)
		{
			double t; // apskaičiuojame, kiek toli nuėjome mūsų linijoje
			if(steps == 0)
			{
				t = 0; //padedamas taškas/ vieno taško linija
			}
			else
			{
				t = (double)i / steps; //nuo 0 iki 1. Steps - dx ir dy trupmeninė dalis. Pvz jei dx=7, steps bus 1/7
			}

			int x = (int)Math.Round(x0 + dx * t); //naudojama round, kad būtų piešiama nuo pikselio "centro"
			int y = (int)Math.Round(y0 + dy * t); //t.y. pikselis yra -0.5<x ar y<0.5

			if (x >= 0 && x < width && y >= 0 && y < height)
			{
				ekranas[y * width + x] = color;
			}
		}
	}

	public void DrawLineBresenham(int ax, int ay, int bx, int by, Pixel color)//is tinyrenderer pamokos.
	{
		bool steep = Math.Abs(ax - bx) < Math.Abs(ay - by);
		if (steep) //status linija: sukeičiame x ir y, kad visada eitume per ilgesnę ašį
		{
			(ax, ay) = (ay, ax);
			(bx, by) = (by, bx);
		}
		if (ax > bx) //visada piešiame iš kairės į dešinę
		{
			(ax, bx) = (bx, ax);
			(ay, by) = (by, ay);
		}

		int dx = bx - ax;
		int dy = Math.Abs(by - ay);
		int yStep;
		if (by > ay)
		{
			yStep = 1;
		}
		else
		{
			yStep = -1;
		}

		int y = ay;
		int ierror = 0;
		for (int x = ax; x <= bx; x++)
		{
			//tikros koordinatės: jei linija stati, x ir y sukeičiame atgal
			int px;
			int py;
			if (steep)
			{
				px = y;
				py = x;
			}
			else
			{
				px = x;
				py = y;
			}

			if (px >= 0 && px < width && py >= 0 && py < height)
			{
				ekranas[py * width + px] = color;
			}

			ierror += 2 * dy;
			if (ierror > dx) //paklaida viršijo pusę pikselio - pereiname į kitą eilutę
			{
				y += yStep;
				ierror -= 2 * dx;
			}
		}
	} 

	public void DrawTriangle(int x1, int y1, int x2, int y2, int x3, int y3, Pixel color)
	{
		DrawLineBresenham(x1,y1,x2,y2,color);
		DrawLineBresenham(x2,y2,x3,y3,color);
		DrawLineBresenham(x3,y3,x1,y1,color);
	}

	public void FillTriangle(int x1, int y1, int x2, int y2, int x3, int y3, Pixel color)
	{
		// no area: all three points are on one line, so there is nothing to fill
		if (Edge(x1, y1, x2, y2, x3, y3) == 0)
		{
			return;
		}
	
		// 1. bounding box: the smallest rectangle around the triangle
		int minX = Math.Min(x1, Math.Min(x2, x3));
		int maxX = Math.Max(x1, Math.Max(x2, x3));
		int minY = Math.Min(y1, Math.Min(y2, y3));
		int maxY = Math.Max(y1, Math.Max(y2, y3));
	
		// 2. cut off the parts outside the image
		minX = Math.Max(minX, 0);
		maxX = Math.Min(maxX, width - 1);
		minY = Math.Max(minY, 0);
		maxY = Math.Min(maxY, height - 1);
	
		// 3. check every pixel in the box
		for (int y = minY; y <= maxY; y++)
		{
			for (int x = minX; x <= maxX; x++)
			{
				int e1 = Edge(x1, y1, x2, y2, x, y);
				int e2 = Edge(x2, y2, x3, y3, x, y);
				int e3 = Edge(x3, y3, x1, y1, x, y);
	
				// 4. inside = on the same side of all three edges (0 = exactly on an edge)
				bool allPositive = e1 >= 0 && e2 >= 0 && e3 >= 0;
				bool allNegative = e1 <= 0 && e2 <= 0 && e3 <= 0;
	
				// 5. draw
				if (allPositive || allNegative)
				{
					ekranas[y * width + x] = color;
				}
			}
		}
	}
	
	//trikampis su skirtinga spalva kiekvienoje viršūnėje; viduje spalvos tolygiai susilieja
	public void FillTriangle(int x1, int y1, int x2, int y2, int x3, int y3, Pixel c1, Pixel c2, Pixel c3)
	{
		int area = Edge(x1, y1, x2, y2, x3, y3); //dvigubas trikampio plotas (su ženklu)
		if (area == 0)
		{
			return;
		}

		int minX = Math.Max(Math.Min(x1, Math.Min(x2, x3)), 0);
		int maxX = Math.Min(Math.Max(x1, Math.Max(x2, x3)), width - 1);
		int minY = Math.Max(Math.Min(y1, Math.Min(y2, y3)), 0);
		int maxY = Math.Min(Math.Max(y1, Math.Max(y2, y3)), height - 1);

		for (int y = minY; y <= maxY; y++)
		{
			for (int x = minX; x <= maxX; x++)
			{
				//baricentrinės koordinatės: kiek pikseliui įtakos turi kiekviena viršūnė. Kartu sudaro 1.
				//svoris skaičiuojamas pagal kraštinę, esančią PRIEŠAIS viršūnę
				double w1 = (double)Edge(x2, y2, x3, y3, x, y) / area;
				double w2 = (double)Edge(x3, y3, x1, y1, x, y) / area;
				double w3 = (double)Edge(x1, y1, x2, y2, x, y) / area;

				//dalinant iš area ženklai susiprastina, todėl viduje svoriai visada >= 0, nesvarbu, kokia viršūnių tvarka
				if (w1 >= 0 && w2 >= 0 && w3 >= 0)
				{
					byte r = Blend(w1, w2, w3, c1.R, c2.R, c3.R);
					byte g = Blend(w1, w2, w3, c1.G, c2.G, c3.G);
					byte b = Blend(w1, w2, w3, c1.B, c2.B, c3.B);
					byte a = Blend(w1, w2, w3, c1.A, c2.A, c3.A);
					ekranas[y * width + x] = new Pixel(r, g, b, a);
				}
			}
		}
	}

	//trikampis su gyliu kiekvienoje viršūnėje (z1, z2, z3). Pikselis piešiamas tik jei jis arčiau už tai, kas jau nupiešta.
	//vienodas gylis: pikselis NEperpiešiamas, todėl laimi pirmas nupieštas trikampis
	public void FillTriangle(float x1, float y1, float z1, float x2, float y2, float z2, float x3, float y3, float z3, Pixel color, DepthBuffer depth)
	{
		ScreenVertex a = new ScreenVertex(x1, y1, z1, 1, 0, 0);
		ScreenVertex b = new ScreenVertex(x2, y2, z2, 1, 0, 0);
		ScreenVertex c = new ScreenVertex(x3, y3, z3, 1, 0, 0);
		FillTriangle(a, b, c, color, null, 1, true, depth);
	}

	//pilna versija: gylis, tekstūra ir šviesumas.
	//gylis ir tekstūros koordinatės susilieja tais pačiais svoriais kaip spalvos ankstesniame metode.
	//koordinatės su trupmenomis: 3D taškai beveik niekada nepataiko tiksliai į pikselio centrą, o suapvalinus
	//daug pikselių centrų atsidurtų tiksliai ant dviejų sienų bendros briaunos, kur abiejų gylis vienodas.
	//texture - jei null, piešiama spalva color. brightness - iš kiek padauginama spalva (šviesa)
	public void FillTriangle(ScreenVertex a, ScreenVertex b, ScreenVertex c, Pixel color, Texture? texture, float brightness, bool perspectiveCorrect, DepthBuffer depth)
	{
		if (depth.width != width || depth.height != height)
		{
			throw new ArgumentException("The depth buffer must be the same size as the image");
		}

		float area = Edge(a.X, a.Y, b.X, b.Y, c.X, c.Y);
		if (area == 0)
		{
			return;
		}

		//tik pikseliai, kurių centras gali būti trikampyje
		int minX = Math.Max((int)MathF.Ceiling(MathF.Min(a.X, MathF.Min(b.X, c.X))), 0);
		int maxX = Math.Min((int)MathF.Floor(MathF.Max(a.X, MathF.Max(b.X, c.X))), width - 1);
		int minY = Math.Max((int)MathF.Ceiling(MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), 0);
		int maxY = Math.Min((int)MathF.Floor(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))), height - 1);

		for (int y = minY; y <= maxY; y++)
		{
			for (int x = minX; x <= maxX; x++)
			{
				float w1 = Edge(b.X, b.Y, c.X, c.Y, x, y) / area;
				float w2 = Edge(c.X, c.Y, a.X, a.Y, x, y) / area;
				float w3 = Edge(a.X, a.Y, b.X, b.Y, x, y) / area;

				if (w1 >= 0 && w2 >= 0 && w3 >= 0)
				{
					float z = w1 * a.Z + w2 * b.Z + w3 * c.Z;
					if (z < depth.Get(x, y)) //arčiau už viską, kas čia jau nupiešta
					{
						Pixel p = color;
						if (texture != null)
						{
							(float u, float v) = TextureCoordinates(a, b, c, w1, w2, w3, perspectiveCorrect);
							p = texture.Sample(u, v);
						}
						depth.Set(x, y, z);
						ekranas[y * width + x] = DirectionalLight.Shade(p, brightness);
					}
				}
			}
		}
	}

	//ekrane tolygiai maišyti galima tik tai, kas 3D erdvėje buvo padalinta iš w (atstumo).
	//todėl maišome u/w, v/w ir 1/w, o tada padaliname: (u/w) / (1/w) = u.
	//be to tolimoji trikampio pusė gautų per daug tekstūros, o artimoji - per mažai, ir tekstūra "lūžtų" per įstrižainę
	private static (float u, float v) TextureCoordinates(ScreenVertex a, ScreenVertex b, ScreenVertex c, float w1, float w2, float w3, bool perspectiveCorrect)
	{
		if (!perspectiveCorrect)
		{
			return (w1 * a.U + w2 * b.U + w3 * c.U, w1 * a.V + w2 * b.V + w3 * c.V);
		}

		float invW = w1 * a.InvW + w2 * b.InvW + w3 * c.InvW;
		float uOverW = w1 * a.U * a.InvW + w2 * b.U * b.InvW + w3 * c.U * c.InvW;
		float vOverW = w1 * a.V * a.InvW + w2 * b.V * b.InvW + w3 * c.V * c.InvW;
		return (uOverW / invW, vOverW / invW);
	}

	//sumaišo vieną spalvos kanalą. Skaičiuojama su double, į byte verčiama tik pabaigoje:
	//suapvalinama iki artimiausio sveikojo skaičiaus ir apribojama iki 0-255
	private static byte Blend(double w1, double w2, double w3, byte v1, byte v2, byte v3)
	{
		double value = Math.Round(w1 * v1 + w2 * v2 + w3 * v3);
		return (byte)Math.Clamp(value, 0, 255);
	}

	// which side of the line A->B point P is on: positive = one side, negative = the other, 0 = on the line
	private static int Edge(int ax, int ay, int bx, int by, int px, int py)
	{
		return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
	}

	//tas pats su trupmeninėmis koordinatėmis
	private static float Edge(float ax, float ay, float bx, float by, float px, float py)
	{
		return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
	}
}	

public struct Pixel
{
	//koordinačių neapsirašau, nes jos ir taip bus pasiekiamos per ekranas[y*width+x]
	//spalvą darau byte kintamajame, nes jis užima mažai atminties ir iškart turi 0-255 apribojimus
	public byte R, G, B, A; //alpha gali buti nuo 0 iki 1, tačiau apsibrėžiu kaip byte, konvertuoti galiu vėliau
	public Pixel (byte r, byte g, byte b, byte a)
	{
		R = r;
		G = g;
		B = b;
		A = a;
	}

	public void SetColor(byte r, byte g, byte b, byte a)
	{
		R = r;
		G = g;
		B = b;
		A = a;
	}
}

public class Model
{
	private List<Vector3> verts = new List<Vector3>(); // array of vertices
	private List<int> facetVrt = new List<int>();      // per-triangle index in the above array
	private List<Vector2> uvs = new List<Vector2>();   // texture coordinates (vt lines)
	private List<int> facetTex = new List<int>();      // per-triangle index in uvs, -1 if the face has none

	public Model(string filename)
	{
		int lineNumber = 0;
		foreach (string line in File.ReadLines(filename))
		{
			lineNumber++;
			string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); // split on any whitespace
			if (parts.Length == 0)
			{
				continue; // empty line
			}

			if (parts[0] == "v") // vertex: v x y z
			{
				if (parts.Length < 4)
				{
					throw Error("A vertex needs 3 numbers", lineNumber, line);
				}

				float[] xyz = new float[3];
				for (int i = 0; i < 3; i++)
				{
					if (!float.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out xyz[i]) || !float.IsFinite(xyz[i]))
					{
						throw Error("Not a number: " + parts[i + 1], lineNumber, line);
					}
				}
				verts.Add(new Vector3(xyz[0], xyz[1], xyz[2]));
			}
			else if (parts[0] == "vt") // texture coordinate: vt u v
			{
				if (parts.Length < 3)
				{
					throw Error("A texture coordinate needs 2 numbers", lineNumber, line);
				}

				float[] uv = new float[2];
				for (int i = 0; i < 2; i++)
				{
					if (!float.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out uv[i]) || !float.IsFinite(uv[i]))
					{
						throw Error("Not a number: " + parts[i + 1], lineNumber, line);
					}
				}
				uvs.Add(new Vector2(uv[0], uv[1]));
			}
			else if (parts[0] == "f") // triangle: f 1/2/3 4/5/6 7/8/9 (vertex/texture/normal)
			{
				if (parts.Length != 4)
				{
					throw Error("Only triangles are supported", lineNumber, line);
				}

				for (int i = 1; i <= 3; i++)
				{
					string[] numbers = parts[i].Split('/');
					facetVrt.Add(ParseIndex(numbers[0], verts.Count, "vertex", lineNumber, line));

					if (numbers.Length >= 2 && numbers[1] != "") // "1//3" - texture coordinate skipped
					{
						facetTex.Add(ParseIndex(numbers[1], uvs.Count, "texture coordinate", lineNumber, line));
					}
					else
					{
						facetTex.Add(-1);
					}
				}
			}
		}

		if (NFaces() == 0)
		{
			throw new InvalidDataException("The file has no triangles: " + filename);
		}
	}

	// "3" -> 2, "-1" -> the last one. Checks that it exists
	private static int ParseIndex(string text, int count, string what, int lineNumber, string line)
	{
		int index;
		if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out index))
		{
			throw Error("Not a " + what + " number: " + text, lineNumber, line);
		}

		if (index < 0)
		{
			index = count + index; // negative counts from the end: -1 is the last one
		}
		else
		{
			index = index - 1; // .obj counts from 1, C# from 0
		}

		if (index < 0 || index >= count)
		{
			throw Error("There is no " + what + " " + text, lineNumber, line);
		}
		return index;
	}

	//modelis iš jau turimų viršūnių. faces - po 3 viršūnių numerius (nuo 0) kiekvienam trikampiui
	public Model(List<Vector3> verts, List<int> faces)
	{
		if (faces.Count % 3 != 0)
		{
			throw new ArgumentException("Every triangle needs 3 vertices");
		}
		foreach (int index in faces)
		{
			if (index < 0 || index >= verts.Count)
			{
				throw new ArgumentException("There is no vertex " + index);
			}
		}
		this.verts = new List<Vector3>(verts);   //kopijos, kad vėliau pakeitus sąrašus, modelis nepasikeistų
		this.facetVrt = new List<int>(faces);
		foreach (int index in faces)
		{
			facetTex.Add(-1); //tekstūros koordinačių nėra
		}
	}

	//tas pats su tekstūros koordinatėmis. uvFaces - kiekvienos trikampio viršūnės numeris uvs sąraše
	public Model(List<Vector3> verts, List<int> faces, List<Vector2> uvs, List<int> uvFaces) : this(verts, faces)
	{
		if (uvFaces.Count != faces.Count)
		{
			throw new ArgumentException("Every triangle corner needs a texture coordinate");
		}
		foreach (int index in uvFaces)
		{
			if (index < 0 || index >= uvs.Count)
			{
				throw new ArgumentException("There is no texture coordinate " + index);
			}
		}
		this.uvs = new List<Vector2>(uvs);
		this.facetTex = new List<int>(uvFaces);
	}

	//kubas nuo -1 iki 1 iš 12 trikampių (po 2 kiekvienai sienai).
	//žiūrint į sieną iš lauko, jos trikampių viršūnės eina prieš laikrodžio rodyklę.
	//kiekviena siena gauna visą tekstūrą: žiūrint iš lauko, apatinis kairys kampas (0,0), viršutinis dešinys (1,1)
	public static Model Cube()
	{
		List<Vector3> corners = new List<Vector3>
		{
			new Vector3(-1, -1, -1), //0
			new Vector3( 1, -1, -1), //1
			new Vector3( 1,  1, -1), //2
			new Vector3(-1,  1, -1), //3
			new Vector3(-1, -1,  1), //4
			new Vector3( 1, -1,  1), //5
			new Vector3( 1,  1,  1), //6
			new Vector3(-1,  1,  1)  //7
		};
		List<int> faces = new List<int>
		{
			4, 5, 6,  4, 6, 7, //priekis (z = 1)
			0, 3, 2,  0, 2, 1, //galas (z = -1)
			5, 1, 2,  5, 2, 6, //dešinė (x = 1)
			0, 4, 7,  0, 7, 3, //kairė (x = -1)
			7, 6, 2,  7, 2, 3, //viršus (y = 1)
			0, 1, 5,  0, 5, 4  //apačia (y = -1)
		};
		//kiekviena siena surašyta vienodai: apatinis kairys, apatinis dešinys, viršutinis dešinys, viršutinis kairys
		List<Vector2> uvs = new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
		List<int> uvFaces = new List<int>();
		for (int side = 0; side < 6; side++)
		{
			uvFaces.AddRange(new int[] { 0, 1, 2, 0, 2, 3 });
		}
		return new Model(corners, faces, uvs, uvFaces);
	}

	private static InvalidDataException Error(string problem, int lineNumber, string line)
	{
		return new InvalidDataException($"{problem} (line {lineNumber}: {line})");
	}

	public int NVerts() // number of vertices
	{
		return verts.Count;
	}

	public int NFaces() // number of triangles
	{
		return facetVrt.Count / 3;
	}

	public Vector3 Vert(int i) // 0 <= i < NVerts()
	{
		return verts[i];
	}

	public Vector3 Vert(int iface, int nthvert) // 0 <= iface < NFaces(), 0 <= nthvert < 3
	{
		return verts[facetVrt[iface * 3 + nthvert]];
	}

	// true, if every triangle corner has a texture coordinate
	public bool HasTextureCoordinates()
	{
		return facetTex.Count > 0 && !facetTex.Contains(-1);
	}

	public Vector2 Uv(int iface, int nthvert)
	{
		int index = facetTex[iface * 3 + nthvert];
		if (index < 0)
		{
			throw new InvalidOperationException("This triangle has no texture coordinates");
		}
		return uvs[index];
	}
}

public class Program // kaip int main() per c++, csharp neleidzia funkciju apsirasyti po klasiu deklaracija.
{
	const string OutputFolder = "Images";
	//be argumentų - visi eksperimentai. "demo" - demonstracija su index.html: dotnet run -c Release -- demo [kelias iki .obj]
	static void Main(string[] args)
	{
		if (args.Length > 0 && args[0] == "demo")
		{
			string modelPath = "C:/Users/Marijus/Downloads/diablo3_pose.obj";
			if (args.Length > 1)
			{
				modelPath = args[1];
			}
			Demo.Run("Demo", modelPath);
			return;
		}

		TrikampiuEksperimentai();
		SpalvuEksperimentai();
		KuboEksperimentai();
		GylioEksperimentai();
		SviesosEksperimentai();
		TeksturuEksperimentai();
		RenderObjFile("C:/Users/Marijus/Downloads/diablo3_pose.obj");
		PagrindiniaiEksperimentai(); //paskutinis, nes trunka apie minutę
	}

	static void Print (Image img)
	{
		for (int y = 0; y < img.height; y++)
		{
			Console.Write("\n");
			for(int x = 0; x < img.width; x++)
			{
				//teko naudoti .Equals, nes == neveikia
				if (img.GetPixel(x,y).Equals(new Pixel(0,0,0,255))) Console.Write("."); //juoda
				else if(img.GetPixel(x,y).Equals(new Pixel(255,0,0,255))) Console.Write("R");
				else if(img.GetPixel(x,y).Equals(new Pixel(0,255,0,255))) Console.Write("G");
				else if(img.GetPixel(x,y).Equals(new Pixel(0,0,255,255))) Console.Write("B");
				else if(img.GetPixel(x,y).Equals(new Pixel(255,255,255,255))) Console.Write("W");
				else Console.Write("#"); //bet kokia kita spalva
			}
		}
		Console.Write("\n");
	}

	static void PagrindiniaiEksperimentai()
	{
		//eksperimentas 8
		//tikslas - palyginti liniju brezimo algoritmus (DrawLine ir DrawLineBresenham)
		//tikrinami rodikliai: liniju testinumas, algoritmo veikimo laikas.
		//tyrimo budas - 256x256 nuotrauka uzpildysime 10mln, 20mln ir 30mln atsitiktiniu liniju.
		int[] lineCounts = { 10000000, 20000000, 30000000 };
		Image imgDL = new Image(256, 256);
		Image imgDLB = new Image(256, 256);
		Stopwatch stopWatch = new Stopwatch();

		for (int i = 0; i < lineCounts.Length; i++)
		{
			int seed = i; //tas pats seed abiem algoritmams - abu gauna lygiai tas pačias linijas ir spalvas
			Console.WriteLine($"Experiment 8.{i + 1}: {lineCounts[i]} lines");

			imgDL.Clear();
			stopWatch.Restart(); //Restart nunulina laiką; Start tęstų skaičiavimą nuo praeito karto
			DrawRandomLines(imgDL, lineCounts[i], seed, false);
			stopWatch.Stop();
			Console.WriteLine($"  DrawLine:          {stopWatch.Elapsed.TotalSeconds:F2} s");
			SaveImageAsPPM(imgDL, "8_dl_" + (i + 1));

			imgDLB.Clear();
			stopWatch.Restart();
			DrawRandomLines(imgDLB, lineCounts[i], seed, true);
			stopWatch.Stop();
			Console.WriteLine($"  DrawLineBresenham: {stopWatch.Elapsed.TotalSeconds:F2} s");
			SaveImageAsPPM(imgDLB, "8_dlb_" + (i + 1));

			Console.WriteLine($"  Different pixels:  {CountDifferentPixels(imgDL, imgDLB)} of {imgDL.width * imgDL.height}");
		}
	}

	//nupiešia count atsitiktinių linijų. Tas pats seed visada duoda tas pačias linijas.
	static void DrawRandomLines(Image img, int count, int seed, bool useBresenham)
	{
		Random random = new Random(seed);
		for (int j = 0; j < count; j++)
		{
			int x0 = random.Next(img.width);
			int y0 = random.Next(img.height);
			int x1 = random.Next(img.width);
			int y1 = random.Next(img.height);
			Pixel color = new Pixel((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 255);

			if (useBresenham)
			{
				img.DrawLineBresenham(x0, y0, x1, y1, color);
			}
			else
			{
				img.DrawLine(x0, y0, x1, y1, color);
			}
		}
	}

	//suskaičiuoja, kiek pikselių skiriasi tarp dviejų vienodo dydžio nuotraukų
	static int CountDifferentPixels(Image a, Image b)
	{
		int different = 0;
		for (int y = 0; y < a.height; y++)
		{
			for (int x = 0; x < a.width; x++)
			{
				if (!a.GetPixel(x, y).Equals(b.GetPixel(x, y)))
				{
					different++;
				}
			}
		}
		return different;
	}

	//eksperimentas 9 - užpildyti trikampiai
	//9.1-9.4 - nuotraukos, kurias tikriname akimis; 9.5 - maži atvejai, kuriuos tikriname pagal tikslius pikselius
	static void TrikampiuEksperimentai()
	{
		Pixel red = new Pixel(255, 0, 0, 255);
		Pixel green = new Pixel(0, 255, 0, 255);
		Pixel blue = new Pixel(0, 0, 255, 255);
		Pixel white = new Pixel(255, 255, 255, 255);
		Image img = new Image(256, 256);

		//9.1 - vienas trikampis centre
		img.Clear();
		img.FillTriangle(128, 40, 50, 200, 206, 200, red);
		SaveImageAsPPM(img, "9_1_centras");

		//9.2 - trikampiai, liečiantys visus keturis kraštus
		img.Clear();
		img.FillTriangle(128, 0, 98, 50, 158, 50, red);         //viršus
		img.FillTriangle(255, 128, 205, 98, 205, 158, green);   //dešinė
		img.FillTriangle(128, 255, 98, 205, 158, 205, blue);    //apačia
		img.FillTriangle(0, 128, 50, 98, 50, 158, white);       //kairė
		SaveImageAsPPM(img, "9_2_krastai");

		//9.3 - persidengiantys skirtingų spalvų trikampiai (vėliau nupieštas turi būti viršuje)
		img.Clear();
		img.FillTriangle(100, 30, 30, 170, 170, 170, red);
		img.FillTriangle(150, 60, 80, 200, 220, 200, green);
		img.FillTriangle(60, 90, 230, 110, 120, 240, blue);
		SaveImageAsPPM(img, "9_3_persidengiantys");

		//9.4 - labai skirtingų formų trikampiai
		img.Clear();
		img.FillTriangle(128, -60, -100, 300, 356, 300, blue);  //didesnis už nuotrauką, piešiamas pirmas, kad neuždengtų kitų
		img.FillTriangle(20, 20, 24, 230, 28, 20, red);         //siauras
		img.FillTriangle(50, 230, 245, 225, 245, 235, green);   //platus
		img.FillTriangle(128, 128, 130, 128, 128, 130, white);  //labai mažas
		SaveImageAsPPM(img, "9_4_formos");

		//9.5 - maži atvejai 10x10 nuotraukoje
		TestTriangle("9.5a horizontal, vertical and diagonal side (must be 36 pixels)", 1, 1, 1, 8, 8, 8);
		TestTriangle("9.5b single point, no area (must be 0 pixels)", 5, 5, 5, 5, 5, 5);
		TestTriangle("9.5c all points on one line, no area (must be 0 pixels)", 1, 1, 4, 4, 8, 8);
		TestTriangle("9.5d partly outside the image", 5, 2, 14, 5, 5, 8);
		TestTriangle("9.5e completely outside (must be 0 pixels)", 20, 20, 30, 20, 20, 30);
		TestTriangle("9.5f larger than the image (must be 100 pixels)", -20, -20, 40, -20, -20, 40);
		TestTriangle("9.5g touching each image edge", 0, 0, 9, 4, 3, 9);

		//9.6 - kontūro ir užpildymo palyginimas
		//taisyklė: kontūras apvalina iki artimiausio pikselio, o užpildymas ima tik pikselius, kurių centras yra trikampio viduje arba ant kraštinės.
		//todėl kontūras gali išlįsti už užpildymo per dalį pikselio - tai ne klaida.
		//W - piešia abu, R - tik užpildymas, B - tik kontūras
		Image small = new Image(10, 10);
		CompareOutlineAndFill("9.6a horizontal, vertical and diagonal side", small, 1, 1, 1, 8, 8, 8);
		Print(small);
		CompareOutlineAndFill("9.6b partly outside the image", small, 5, 2, 14, 5, 5, 8);
		Print(small);
		CompareOutlineAndFill("9.6c uneven sides", small, 0, 0, 9, 4, 3, 9);
		Print(small);
		CompareOutlineAndFill("9.6d large triangle (see the image)", img, 40, 30, 230, 90, 90, 220);
		SaveImageAsPPM(img, "9_6_konturas_ir_uzpildymas");
	}

	//nupiešia trikampį 10x10 nuotraukoje, suskaičiuoja jo pikselius ir patikrina, ar viršūnių tvarka nekeičia rezultato
	static void TestTriangle(string name, int x1, int y1, int x2, int y2, int x3, int y3)
	{
		Pixel red = new Pixel(255, 0, 0, 255);
		Image empty = new Image(10, 10);
		Image normal = new Image(10, 10);
		Image reversed = new Image(10, 10);
		empty.Clear();
		normal.Clear();
		reversed.Clear();

		normal.FillTriangle(x1, y1, x2, y2, x3, y3, red);
		reversed.FillTriangle(x3, y3, x2, y2, x1, y1, red); //ta pati figūra, viršūnės atvirkštine tvarka

		Console.Write("\nExperiment " + name);
		Print(normal);
		Console.WriteLine($"Pixels drawn: {CountDifferentPixels(empty, normal)}, different when reversed: {CountDifferentPixels(normal, reversed)} (must be 0)");
	}

	//nupiešia į img trikampio kontūrą ir užpildymą skirtingomis spalvomis ir suskaičiuoja, kur jie sutampa
	static void CompareOutlineAndFill(string name, Image img, int x1, int y1, int x2, int y2, int x3, int y3)
	{
		Pixel black = new Pixel(0, 0, 0, 255);
		Pixel white = new Pixel(255, 255, 255, 255);
		Pixel red = new Pixel(255, 0, 0, 255);
		Pixel blue = new Pixel(0, 0, 255, 255);

		Image outline = new Image(img.width, img.height);
		Image fill = new Image(img.width, img.height);
		outline.Clear();
		fill.Clear();
		outline.DrawTriangle(x1, y1, x2, y2, x3, y3, white);
		fill.FillTriangle(x1, y1, x2, y2, x3, y3, white);

		int both = 0;
		int onlyFill = 0;
		int onlyOutline = 0;
		img.Clear();
		for (int y = 0; y < img.height; y++)
		{
			for (int x = 0; x < img.width; x++)
			{
				bool inOutline = !outline.GetPixel(x, y).Equals(black);
				bool inFill = !fill.GetPixel(x, y).Equals(black);

				if (inOutline && inFill)
				{
					img.SetPixel(x, y, white);
					both++;
				}
				else if (inFill)
				{
					img.SetPixel(x, y, red);
					onlyFill++;
				}
				else if (inOutline)
				{
					img.SetPixel(x, y, blue);
					onlyOutline++;
				}
			}
		}

		Console.WriteLine($"\nExperiment {name}: both (W) {both}, only fill (R) {onlyFill}, only outline (B) {onlyOutline}");
	}

	//eksperimentas 10 - spalvų interpoliacija trikampyje
	static void SpalvuEksperimentai()
	{
		Pixel black = new Pixel(0, 0, 0, 255);
		Pixel white = new Pixel(255, 255, 255, 255);
		Pixel red = new Pixel(255, 0, 0, 255);
		Pixel green = new Pixel(0, 255, 0, 255);
		Pixel blue = new Pixel(0, 0, 255, 255);

		//10.1 - raudona, žalia ir mėlyna viršūnės
		Console.WriteLine("\nExperiment 10.1: red, green and blue corners");
		Image img = new Image(256, 256);
		img.Clear();
		img.FillTriangle(128, 28, 28, 208, 228, 208, red, green, blue);
		SaveImageAsPPM(img, "10_1_spalvos");
		CheckPixel("corner 1", img, 128, 28, red);
		CheckPixel("corner 2", img, 28, 208, green);
		CheckPixel("corner 3", img, 228, 208, blue);
		CheckPixel("center", img, 128, 148, new Pixel(85, 85, 85, 255)); //po trečdalį kiekvienos spalvos: 255 / 3 = 85
		CheckPixel("outside", img, 10, 10, black);

		//10.2 - jei svorių suma visada 1, trys baltos viršūnės turi duoti visiškai baltą trikampį
		Image solid = new Image(256, 256);
		Image blended = new Image(256, 256);
		solid.Clear();
		blended.Clear();
		solid.FillTriangle(13, 7, 240, 95, 71, 233, white);
		blended.FillTriangle(13, 7, 240, 95, 71, 233, white, white, white);
		Console.WriteLine($"Experiment 10.2: weights add up to 1, different pixels: {CountDifferentPixels(solid, blended)} (must be 0)");

		//10.3 - viršūnės (kartu su jų spalvomis) atvirkštine tvarka
		Image normal = new Image(256, 256);
		Image reversed = new Image(256, 256);
		normal.Clear();
		reversed.Clear();
		Pixel cA = new Pixel(250, 120, 30, 255);
		Pixel cB = new Pixel(20, 200, 90, 255);
		Pixel cC = new Pixel(70, 10, 240, 255);
		normal.FillTriangle(13, 7, 240, 95, 71, 233, cA, cB, cC);
		reversed.FillTriangle(71, 233, 240, 95, 13, 7, cC, cB, cA);
		Console.WriteLine($"Experiment 10.3: reversed corners, different pixels: {CountDifferentPixels(normal, reversed)} (must be 0)");

		//10.4 - labai mažas trikampis: 3 pikseliai, kiekvienas yra viršūnė
		Console.WriteLine("Experiment 10.4: tiny triangle");
		Image tiny = new Image(10, 10);
		tiny.Clear();
		tiny.FillTriangle(4, 4, 5, 4, 4, 5, red, green, blue);
		CheckPixel("corner 1", tiny, 4, 4, red);
		CheckPixel("corner 2", tiny, 5, 4, green);
		CheckPixel("corner 3", tiny, 4, 5, blue);
		CheckPixel("outside", tiny, 5, 5, black);
	}

	//patikrina, ar pikselio spalva tokia, kokios tikimės
	static void CheckPixel(string name, Image img, int x, int y, Pixel expected)
	{
		Pixel p = img.GetPixel(x, y);
		string result;
		if (p.Equals(expected))
		{
			result = "OK";
		}
		else
		{
			result = $"WRONG, expected ({expected.R}, {expected.G}, {expected.B})";
		}
		Console.WriteLine($"  {name} ({x}, {y}): ({p.R}, {p.G}, {p.B}) {result}");
	}

	static void PamirstiEksperimentai()
	{
		Console.WriteLine("Experiments 1-4 starting...");
		//eksperimentas 1 - pabandyti pagrindines funkcijas
		Console.WriteLine("Experiment 1:");
		Image img1 = new Image(16,16);
		img1.Clear(new Pixel(0,0,0,255));
		//spausdiname turima nuotrauka:
		Print(img1);
		SaveImageAsPPM(img1,"1_eksperimentas");
		
		//eksperimentas 2 - nustatome kampinių pikselių spalvas
		Console.WriteLine("Experiment 2:");
		img1.SetPixel(0,0,new Pixel(255,0,0,255));
		img1.SetPixel(15,0,new Pixel(0,255,0,255));
		img1.SetPixel(0,15,new Pixel(0,0,255,255));
		img1.SetPixel(15,15,new Pixel(255,255,255,255));
		Print(img1);
		SaveImageAsPPM(img1,"2_eksperimentas");

		//eksperimentas 3 - užpildome viduriuką atsitiktine tvarka
		Console.WriteLine("Experiment 3:");
		//eksperimentui susikūriu papildomą masyvą 3 bandymui
		Pixel[] RandomColorSet = {new Pixel (255,0,0,255), new Pixel (0,255,0,255), new Pixel (0,0,255,255), new Pixel (255,255,255,255), new Pixel (123,123,123,255)};
		Random r = new Random();//generuojame random indeksą, kurį naudosime 3 eksperimente
		for(int y = 1; y < img1.height - 1; y++)
		{
			for(int x = 1; x < img1.width - 1; x++)
			{
				//užpildome nuotraukos vidurį atsitiktiniais pikseliais
				img1.SetPixel(x,y,RandomColorSet[r.Next(0,5)]); //naudoju 0-4, nes negrąžina išorinės ribos. T.y. dabar 0<=r<5
			}
		}
		Print(img1);
		SaveImageAsPPM(img1,"3_eksperimentas");

		//eksperimentas 4 - išvalome nuotrauką. (tikriname, ar Clear metodo default parametrai veikia)
		Console.WriteLine("Experiment 4:");
		img1.Clear();
		Print(img1);
		SaveImageAsPPM(img1,"4_eksperimentas");
		Console.WriteLine("Experiments 1-4 finished.");

		//eksperimentai 5-8 - formu braižymas
		//eksperimentas 5 - tikslas: išbandyti, ar veikia linijos nubrėžimas.
		//eksperimentą dalinu į 3 dalis skirtingoms linijoms brėžti.
		//5.a - įstrižos linijos, kai x0<x1 ir y0<y1 brėžimas
		Console.WriteLine("Experiment 5a:");
		img1.DrawLine(1,1,15,13,new Pixel(255,0,0,0)); // nupiešiame liniją
		Print(img1);
		SaveImageAsPPM(img1,"5_eksperimentas_a");
		//5.b - tiesios linijos brėžimas, kai x0>x1, o y0=y1
		Console.WriteLine("Experiment 5b:");
		img1.DrawLine(15,13,1,13,new Pixel(255,0,0,0)); // nupiešiame liniją
		Print(img1);
		SaveImageAsPPM(img1,"5_eksperimentas_b");
		//5.c - brėžimas, kai x0<x1 ir y0>y1
		Console.WriteLine("Experiment 5c:");
		img1.DrawLine(1,13,15,1,new Pixel(255,0,0,0)); // nupiešiame liniją
		Print(img1);
		SaveImageAsPPM(img1,"5_eksperimentas_c");
		//veikia puikiai

		//eksperimentas 6 - kvadrato nubraižymas iš linijų | pagal šį eksperimentą bus daroma kvadrato brėžimo funkcija
		//tikslas - turint 2 taškus nubrėžti keturkampį
		Console.WriteLine("Experiment 5:");
		img1.Clear();
		int testx0 = 0;//virsutinis kairinis
		int testy0 = 0;
		int testx1 = 15;//apatinis dešininis
		int testy1 = 15;
		//taskai 
		//piešiame keturkampį
		//1 cikas x0<x1 y1=y0; 2 ciklas x0=x1 y0<y1; 3 ciklas x0>x1 y0=y1; 4 ciklas x1=x0 y0>y1
		img1.DrawLine(testx0,testy0,testx1,testy0,new Pixel(255,0,0,255));
		img1.DrawLine(testx1,testy0,testx1,testy1,new Pixel(255,0,0,255));
		img1.DrawLine(testx0,testy1,testx1,testy1,new Pixel(255,0,0,255));
		img1.DrawLine(testx0,testy0,testx0,testy1,new Pixel(255,0,0,255));
		Print(img1);
		SaveImageAsPPM(img1, "6_eksperimentas");

		
		//eksperimentas 7 - apskritimo nubrėžimas
		//tikslas - turint centro tašką ir spindulį, nubrėžti apskritimą naudojant DrawLine metodą.
		img1.Clear();
	}
	static void SaveImageAsPPM(Image img, string fileName)
	{
		string path = Path.Combine(OutputFolder, fileName + ".ppm");
		try
		{
			Directory.CreateDirectory(OutputFolder); //metodas automatiškai patikrina, ar egzistuoja aplankas, praleidžia jei taip.
			using StreamWriter writer = new StreamWriter(path);
			img.WritePpm(writer);
		}
		catch(IOException e)
		{
			Console.WriteLine($"Could not save `{path}`: {e.Message}");
		}
		catch(UnauthorizedAccessException e)
		{
			Console.WriteLine($"No permission to write `{path}`: {e.Message}");
		}
	}

	//eksperimentas 11 - 3D kubas iš skirtingų kameros vietų
	static void KuboEksperimentai()
	{
		Vector3 center = Vector3.Zero;
		DrawCubeImage("11_1_priekis", new Camera(new Vector3(0, 0, 5), center));
		DrawCubeImage("11_2_kampas", new Camera(new Vector3(4, 3, 5), center));
		DrawCubeImage("11_3_is_virsaus", new Camera(new Vector3(0, 5, 0), center));
		DrawCubeImage("11_4_toliau", new Camera(new Vector3(8, 6, 10), center));          //2 kartus toliau negu 11_2
		DrawCubeImage("11_5_platus_kampas", new Camera(new Vector3(4, 3, 5), center, 100)); //ta pati vieta kaip 11_2
		DrawCubeImage("11_6_viduje", new Camera(center, new Vector3(0.3f, 0.2f, -1), 100)); //dalis kubo yra už kameros

		//11.7 - trys vienodi kubai: kuo toliau, tuo mažesni. Pasukti, kad matytųsi ir world matrica
		Image img = new Image(256, 256);
		img.Clear();
		Camera camera = new Camera(new Vector3(0, 2, 6), new Vector3(0, 0, -4));
		Matrix4x4 rotate = VectorMath.RotationY(0.6f);
		Wireframe.DrawCube(img, VectorMath.Multiply(rotate, VectorMath.Translation(-2, 0, 0)), camera, new Pixel(255, 0, 0, 255));
		Wireframe.DrawCube(img, VectorMath.Multiply(rotate, VectorMath.Translation(0, 0, -6)), camera, new Pixel(0, 255, 0, 255));
		Wireframe.DrawCube(img, VectorMath.Multiply(rotate, VectorMath.Translation(4, 0, -12)), camera, new Pixel(0, 0, 255, 255));
		SaveImageAsPPM(img, "11_7_trys_kubai");
	}

	static void DrawCubeImage(string fileName, Camera camera)
	{
		Image img = new Image(256, 256);
		img.Clear();
		Wireframe.DrawCube(img, Matrix4x4.Identity, camera, new Pixel(255, 255, 255, 255));
		SaveImageAsPPM(img, fileName);
	}

	//eksperimentas 12 - modelis iš .obj failo
	static void RenderObjFile(string filePath)
	{
		try
		{
			Model model = new Model(filePath);
			Console.WriteLine($"Experiment 12: {model.NVerts()} vertices, {model.NFaces()} triangles");

			Matrix4x4 world = FitToUnitSize(model);
			Pixel white = new Pixel(255, 255, 255, 255);

			Image img = new Image(800, 800);
			img.Clear();
			Wireframe.DrawModel(img, model, world, new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero), white);
			SaveImageAsPPM(img, "12_1_modelis_priekis");

			img.Clear();
			Wireframe.DrawModel(img, model, world, new Camera(new Vector3(1.4f, 0.8f, 1.5f), Vector3.Zero), white);
			SaveImageAsPPM(img, "12_2_modelis_kampas");

			//12.3-12.4 - užpildyti trikampiai. Kiekvienas trikampis atsitiktinės spalvos, kad matytųsi, kurie uždengia kuriuos
			Pixel[] colors = RandomColors(model.NFaces(), 1);
			DepthBuffer depth = new DepthBuffer(img.width, img.height);
			img.Clear();
			Solid.DrawModel(img, depth, model, world, new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero), colors);
			SaveImageAsPPM(img, "12_3_modelis_uzpildytas");

			img.Clear();
			depth.Clear();
			Solid.DrawModel(img, depth, model, world, new Camera(new Vector3(1.4f, 0.8f, 1.5f), Vector3.Zero), colors);
			SaveImageAsPPM(img, "12_4_modelis_uzpildytas_kampas");

			//12.5-12.6 - apšviestas modelis, nusisukę trikampiai atmetami
			DirectionalLight light = new DirectionalLight(new Vector3(1, 1, 2));
			Pixel grey = new Pixel(220, 220, 220, 255);
			Camera front = new Camera(new Vector3(0, 0, 2.2f), Vector3.Zero);
			Stopwatch stopWatch = new Stopwatch();

			img.Clear();
			depth.Clear();
			stopWatch.Restart();
			Solid.DrawModel(img, depth, model, world, front, grey, light, cullBackFaces: false);
			stopWatch.Stop();
			Console.WriteLine($"Experiment 12.5: without culling {model.NFaces()} triangles drawn, {stopWatch.Elapsed.TotalMilliseconds:F0} ms");
			Image withoutCulling = new Image(img.width, img.height);
			withoutCulling.Clear();
			Solid.DrawModel(withoutCulling, new DepthBuffer(img.width, img.height), model, world, front, grey, light, cullBackFaces: false);

			img.Clear();
			depth.Clear();
			stopWatch.Restart();
			int drawn = Solid.DrawModel(img, depth, model, world, front, grey, light, cullBackFaces: true);
			stopWatch.Stop();
			Console.WriteLine($"  with culling {drawn} triangles drawn, {stopWatch.Elapsed.TotalMilliseconds:F0} ms");
			//jei .obj faile viršūnės surašytos prieš laikrodžio rodyklę, atmetami tik nematomi trikampiai ir vaizdas beveik nepasikeičia
			Console.WriteLine($"  different pixels with and without culling: {CountDifferentPixels(withoutCulling, img)}");
			SaveImageAsPPM(img, "12_5_modelis_apsviestas");

			img.Clear();
			depth.Clear();
			Solid.DrawModel(img, depth, model, world, new Camera(new Vector3(1.4f, 0.8f, 1.5f), Vector3.Zero), grey, light, cullBackFaces: true);
			SaveImageAsPPM(img, "12_6_modelis_apsviestas_kampas");

			//12.7 - modelis su tekstūra. Ieškoma failo šalia .obj: diablo3_pose.obj -> diablo3_pose_diffuse.tga
			string texturePath = Path.Combine(Path.GetDirectoryName(filePath) ?? "", Path.GetFileNameWithoutExtension(filePath) + "_diffuse.tga");
			if (File.Exists(texturePath))
			{
				Texture texture = Texture.Load(texturePath);
				Pixel textureWhite = new Pixel(255, 255, 255, 255);
				img.Clear();
				depth.Clear();
				Solid.DrawModel(img, depth, model, world, front, textureWhite, light, cullBackFaces: true, texture: texture);
				SaveImageAsPPM(img, "12_7_modelis_su_tekstura");

				img.Clear();
				depth.Clear();
				Solid.DrawModel(img, depth, model, world, new Camera(new Vector3(1.4f, 0.8f, 1.5f), Vector3.Zero), textureWhite, light, cullBackFaces: true, texture: texture);
				SaveImageAsPPM(img, "12_8_modelis_su_tekstura_kampas");
			}
			else
			{
				Console.WriteLine($"Experiment 12.7 skipped: no texture `{texturePath}`");
			}
		}
		catch (IOException e) //pvz. failo nėra
		{
			Console.WriteLine($"Could not read `{filePath}`: {e.Message}");
		}
		catch (UnauthorizedAccessException e)
		{
			Console.WriteLine($"No permission to read `{filePath}`: {e.Message}");
		}
		catch (InvalidDataException e) //failas yra, bet jo turinys blogas
		{
			Console.WriteLine($"Bad model `{filePath}`: {e.Message}");
		}
	}

	//eksperimentas 13 - užpildytas 3D kubas ir gylio buferis
	static void GylioEksperimentai()
	{
		Model cube = Model.Cube();
		Pixel[] faceColors = CubeColors();
		Image img = new Image(256, 256);
		DepthBuffer depth = new DepthBuffer(256, 256);

		//13.1 - kubas iš kampo: matomos 3 sienos
		img.Clear();
		Solid.DrawModel(img, depth, cube, Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero), faceColors);
		SaveImageAsPPM(img, "13_1_kubas");

		//13.2 - du vienas per kitą einantys trikampiai: kiekvienas matomas ten, kur jis arčiau
		List<Vector3> corners = new List<Vector3>
		{
			new Vector3(-2, -1, -1), new Vector3(2, -1, 1), new Vector3(0, 1.5f, 0), //raudonas: kairė toli, dešinė arti
			new Vector3(-2, 1, 1), new Vector3(2, 1, -1), new Vector3(0, -1.5f, 0)   //žalias: atvirkščiai
		};
		Model crossing = new Model(corners, new List<int> { 0, 1, 2, 3, 4, 5 });
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, crossing, Matrix4x4.Identity, new Camera(new Vector3(0, 0, 5), Vector3.Zero),
			new Pixel[] { new Pixel(255, 0, 0, 255), new Pixel(0, 255, 0, 255) });
		SaveImageAsPPM(img, "13_2_kertantys_trikampiai");

		//13.3 - sukamas kubas. Tikriname, ar atvirkščia trikampių tvarka duoda tą patį vaizdą.
		//kartais (~4% kadrų) skiriasi 1 pikselis kubo kontūre: ten, kur matoma ir nematoma siena susiliečia,
		//abiejų gylis vienodas, todėl laimi pirma nupiešta. Tai išspręs 10 etapo nematomų sienų atmetimas (back-face culling)
		Model reversedCube = Reversed(cube);
		Pixel[] reversedColors = (Pixel[])faceColors.Clone();
		Array.Reverse(reversedColors);
		Image reversedImg = new Image(256, 256);
		DepthBuffer reversedDepth = new DepthBuffer(256, 256);
		Camera camera = new Camera(new Vector3(0, 1.5f, 5), Vector3.Zero);
		for (int frame = 0; frame < 4; frame++)
		{
			Matrix4x4 world = VectorMath.Multiply(VectorMath.RotationX(0.4f * frame), VectorMath.RotationY(0.7f * frame));

			img.Clear();
			depth.Clear(); //be šito liktų praeito kadro gyliai ir naujas kubas būtų piešiamas tik ten, kur jis arčiau už seną
			Solid.DrawModel(img, depth, cube, world, camera, faceColors);
			SaveImageAsPPM(img, "13_3_sukamas_kubas_" + (frame + 1));

			reversedImg.Clear();
			reversedDepth.Clear();
			Solid.DrawModel(reversedImg, reversedDepth, reversedCube, world, camera, reversedColors);
			Console.WriteLine($"Experiment 13.3 frame {frame + 1}: different pixels when drawn in reverse order: {CountDifferentPixels(img, reversedImg)} (0, sometimes 1 on the outline)");
		}
	}

	//eksperimentas 14 - šviesa ir nusisukusių trikampių atmetimas (back-face culling)
	static void SviesosEksperimentai()
	{
		Model cube = Model.Cube();
		Pixel white = new Pixel(255, 255, 255, 255);
		Camera camera = new Camera(new Vector3(4, 3, 5), Vector3.Zero);
		Image img = new Image(256, 256);
		DepthBuffer depth = new DepthBuffer(256, 256);

		//14.1 - baltas kubas, šviesa iš viršaus, dešinės ir priekio. Visos 3 matomos sienos skirtingo šviesumo
		img.Clear();
		int drawn = Solid.DrawModel(img, depth, cube, Matrix4x4.Identity, camera, white, new DirectionalLight(new Vector3(1, 2, 3)), cullBackFaces: true);
		Console.WriteLine($"\nExperiment 14.1: {drawn} of {cube.NFaces()} triangles drawn (must be 6: 3 sides)");
		CheckBrightness("front (z)", img, 120, 150);
		CheckBrightness("right (x)", img, 165, 130);
		CheckBrightness("top (y)", img, 120, 95);
		SaveImageAsPPM(img, "14_1_apsviestas_kubas");

		//14.2 - ta pati scena, šviesa iš skirtingų pusių: šviesiausia ta siena, į kurią šviesa krenta tiesiai
		Vector3[] lights = { Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY, -Vector3.One };
		string[] names = { "priekis", "desine", "virsus", "is_galo" };
		for (int i = 0; i < lights.Length; i++)
		{
			img.Clear();
			depth.Clear();
			Solid.DrawModel(img, depth, cube, Matrix4x4.Identity, camera, white, new DirectionalLight(lights[i]), cullBackFaces: true);
			SaveImageAsPPM(img, "14_2_sviesa_" + names[i]);
		}

		//14.3 - viršūnės atvirkštine tvarka (pagal laikrodžio rodyklę): atmetamos priekinės sienos, matomos galinės (vidus)
		List<Vector3> corners = new List<Vector3>();
		List<int> faces = new List<int>();
		for (int i = 0; i < cube.NFaces(); i++)
		{
			for (int j = 2; j >= 0; j--)
			{
				corners.Add(cube.Vert(i, j));
				faces.Add(corners.Count - 1);
			}
		}
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, new Model(corners, faces), Matrix4x4.Identity, camera, CubeColors(), null, cullBackFaces: true);
		SaveImageAsPPM(img, "14_3_atvirkscia_tvarka");

		//14.4 - sukamas kubas su atmetimu: 13.3 vieno pikselio skirtumų nebelieka
		Model reversedCube = Reversed(cube);
		Pixel[] colors = CubeColors();
		Pixel[] reversedColors = (Pixel[])colors.Clone();
		Array.Reverse(reversedColors);
		Image reversedImg = new Image(256, 256);
		int framesWithDifferences = 0;
		for (int frame = 0; frame < 1000; frame++)
		{
			Matrix4x4 world = VectorMath.Multiply(VectorMath.RotationX(frame * 0.0137f), VectorMath.RotationY(frame * 0.0291f));
			Camera spinCamera = new Camera(new Vector3(0, 1.5f, 5), Vector3.Zero);

			img.Clear();
			Solid.DrawModel(img, new DepthBuffer(256, 256), cube, world, spinCamera, colors, null, cullBackFaces: true);
			reversedImg.Clear();
			Solid.DrawModel(reversedImg, new DepthBuffer(256, 256), reversedCube, world, spinCamera, reversedColors, null, cullBackFaces: true);
			if (CountDifferentPixels(img, reversedImg) > 0)
			{
				framesWithDifferences++;
			}
		}
		Console.WriteLine($"Experiment 14.4: 1000 frames, frames that change in reverse order: {framesWithDifferences} (must be 0)");
	}

	//eksperimentas 15 - tekstūros
	static void TeksturuEksperimentai()
	{
		Pixel white = new Pixel(255, 255, 255, 255);
		Pixel red = new Pixel(220, 40, 40, 255);
		Texture board = Texture.Checkerboard(8, 16, white, red);
		Image img = new Image(256, 256);
		DepthBuffer depth = new DepthBuffer(256, 256);

		//15.1 - kvadratas tiesiai prieš kamerą: lenta turi būti lygiai 8x8 tiesių langelių
		img.Clear();
		Solid.DrawModel(img, depth, Square(1, 0, 1), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 3), Vector3.Zero), white, texture: board);
		SaveImageAsPPM(img, "15_1_lenta");

		//15.2-15.3 - grindys, nueinančios į tolį. Be perspektyvos pataisymo langeliai "lūžta" per kvadrato įstrižainę
		Matrix4x4 floor = VectorMath.Multiply(VectorMath.Multiply(VectorMath.RotationX(-MathF.PI / 2), VectorMath.Scaling(3, 1, 6)), VectorMath.Translation(0, -1, -4));
		Camera camera = new Camera(new Vector3(0, 0.5f, 3), new Vector3(0, -0.5f, -2));
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, Square(1, 0, 1), floor, camera, white, texture: board, perspectiveCorrect: true);
		SaveImageAsPPM(img, "15_2_grindys");
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, Square(1, 0, 1), floor, camera, white, texture: board, perspectiveCorrect: false);
		SaveImageAsPPM(img, "15_3_grindys_be_perspektyvos");

		//15.4 - apšviestas kubas su lenta ant kiekvienos sienos
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero), white,
			new DirectionalLight(new Vector3(1, 2, 3)), cullBackFaces: true, texture: board);
		SaveImageAsPPM(img, "15_4_kubas_su_tekstura");

		//15.5-15.6 - koordinatės nuo -1 iki 2: Repeat kartoja lentą 3x3 kartus, Clamp ištempia kraštų pikselius
		Texture small = Texture.Checkerboard(2, 8, white, red, WrapMode.Repeat);
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, Square(1, -1, 2), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 3), Vector3.Zero), white, texture: small);
		SaveImageAsPPM(img, "15_5_kartojimas");
		small.Wrap = WrapMode.Clamp;
		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, Square(1, -1, 2), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 3), Vector3.Zero), white, texture: small);
		SaveImageAsPPM(img, "15_6_prilipimas");
	}

	//kvadratas nuo -size iki size, plokštumoje z = 0, atsuktas į +z.
	//tekstūros koordinatės nuo uvMin (apatinis kairys kampas) iki uvMax (viršutinis dešinys)
	public static Model Square(float size, float uvMin, float uvMax)
	{
		List<Vector3> corners = new List<Vector3>
		{
			new Vector3(-size, -size, 0), new Vector3(size, -size, 0), new Vector3(size, size, 0), new Vector3(-size, size, 0)
		};
		List<Vector2> uvs = new List<Vector2>
		{
			new Vector2(uvMin, uvMin), new Vector2(uvMax, uvMin), new Vector2(uvMax, uvMax), new Vector2(uvMin, uvMax)
		};
		List<int> faces = new List<int> { 0, 1, 2, 0, 2, 3 };
		return new Model(corners, faces, uvs, faces);
	}

	//parodo pikselio šviesumą (0-255). Kubas baltas, todėl visi trys kanalai vienodi
	static void CheckBrightness(string name, Image img, int x, int y)
	{
		Console.WriteLine($"  {name} ({x}, {y}): {img.GetPixel(x, y).R}");
	}

	//po vieną spalvą kiekvienai kubo sienai (2 trikampiai iš eilės - ta pati spalva)
	public static Pixel[] CubeColors()
	{
		Pixel[] faces =
		{
			new Pixel(255, 0, 0, 255),   //priekis
			new Pixel(0, 255, 255, 255), //galas
			new Pixel(0, 255, 0, 255),   //dešinė
			new Pixel(255, 0, 255, 255), //kairė
			new Pixel(0, 0, 255, 255),   //viršus
			new Pixel(255, 255, 0, 255)  //apačia
		};
		Pixel[] colors = new Pixel[12];
		for (int i = 0; i < 12; i++)
		{
			colors[i] = faces[i / 2];
		}
		return colors;
	}

	//tas pats modelis, tik trikampiai atvirkštine tvarka
	static Model Reversed(Model model)
	{
		List<Vector3> corners = new List<Vector3>();
		List<int> faces = new List<int>();
		for (int i = model.NFaces() - 1; i >= 0; i--)
		{
			for (int j = 0; j < 3; j++)
			{
				corners.Add(model.Vert(i, j));
				faces.Add(corners.Count - 1);
			}
		}
		return new Model(corners, faces);
	}

	public static Pixel[] RandomColors(int count, int seed)
	{
		Random random = new Random(seed);
		Pixel[] colors = new Pixel[count];
		for (int i = 0; i < count; i++)
		{
			colors[i] = new Pixel((byte)random.Next(40, 256), (byte)random.Next(40, 256), (byte)random.Next(40, 256), 255);
		}
		return colors;
	}

	//world matrica, kuri bet kokio dydžio modelį perkelia į (0,0,0) ir sumažina / padidina taip, kad jis tilptų į spindulio 1 rutulį
	public static Matrix4x4 FitToUnitSize(Model model)
	{
		Vector3 min = model.Vert(0);
		Vector3 max = model.Vert(0);
		for (int i = 1; i < model.NVerts(); i++)
		{
			min = Vector3.Min(min, model.Vert(i));
			max = Vector3.Max(max, model.Vert(i));
		}

		Vector3 center = (min + max) / 2;
		float radius = VectorMath.Length(max - min) / 2;
		float scale = 1;
		if (radius > 0)
		{
			scale = 1 / radius;
		}
		return VectorMath.Multiply(VectorMath.Translation(-center.X, -center.Y, -center.Z), VectorMath.Scaling(scale, scale, scale));
	}

}