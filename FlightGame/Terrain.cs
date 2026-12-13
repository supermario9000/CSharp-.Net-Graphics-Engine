using System.Numerics;

namespace FlightGame;

//sugeneruota sala: aukščių tinklelis (height map) iš triukšmo, paverstas trikampiais ir nuspalvintas pagal aukštį ir statumą.
//pasaulio centras (0,0,0), jūros lygis y = 0. Salos kraštai nusileidžia po vandeniu, todėl pasaulio pakraštys - jūra
public class Terrain
{
	public const float SeaLevel = 0;
	public const float FeatureSize = 150; //didžiausių kalnų dydis pasaulio vienetais
	public const int Octaves = 5;

	//spalvos
	public static readonly Pixel Water = new Pixel(40, 95, 170, 255);
	public static readonly Pixel Sand = new Pixel(215, 200, 140, 255);
	public static readonly Pixel Grass = new Pixel(85, 145, 60, 255);
	public static readonly Pixel Meadow = new Pixel(120, 165, 70, 255);
	public static readonly Pixel Rock = new Pixel(125, 115, 105, 255);
	public static readonly Pixel Snow = new Pixel(240, 240, 245, 255);

	public readonly int Seed;
	public readonly int Cells;        //tinklelis Cells x Cells langelių
	public readonly float CellSize;
	public readonly float MaxHeight;

	private readonly float[] heights; //paviršiaus aukštis kiekvienoje tinklelio viršūnėje (vanduo - SeaLevel)
	private readonly float[] ground;  //tikrasis žemės aukštis, po vandeniu - neigiamas. Reikia spalvoms
	private readonly Model mesh;
	private readonly Pixel[] colors;

	public Terrain(int seed, int cells = 64, float cellSize = 10, float maxHeight = 80)
	{
		if (cells < 1 || !(cellSize > 0) || !(maxHeight > 0))
		{
			throw new ArgumentException("The terrain needs at least one cell and a positive cell size and height");
		}
		Seed = seed;
		Cells = cells;
		CellSize = cellSize;
		MaxHeight = maxHeight;

		ValueNoise noise = new ValueNoise(seed);
		int perRow = cells + 1;
		heights = new float[perRow * perRow];
		ground = new float[perRow * perRow];
		for (int row = 0; row <= cells; row++)
		{
			for (int column = 0; column <= cells; column++)
			{
				float x = Start() + column * cellSize;
				float z = Start() + row * cellSize;
				float h = GroundHeight(noise, x, z);
				ground[row * perRow + column] = h;
				heights[row * perRow + column] = MathF.Max(h, SeaLevel); //vandens paviršius plokščias
			}
		}

		mesh = BuildMesh();
		colors = BuildColors(noise);
	}

	//pasaulio dydis ir kraštas: tinklelis eina nuo Start() iki Start() + Size() abiem kryptimis (x ir z)
	public float Size()
	{
		return Cells * CellSize;
	}

	public float Start()
	{
		return -Size() / 2;
	}

	public Model Mesh()
	{
		return mesh;
	}

	//po spalvą kiekvienam trikampiui
	public Pixel[] Colors()
	{
		return colors;
	}

	//aukštis tinklelio viršūnėje
	public float VertexHeight(int column, int row)
	{
		if (column < 0 || column > Cells || row < 0 || row > Cells)
		{
			throw new ArgumentException("There is no such terrain vertex");
		}
		return heights[row * (Cells + 1) + column];
	}

	//paviršiaus aukštis bet kuriame taške - tiksliai ant to trikampio, kuris ten nupieštas.
	//už salos ribų - jūra. Lėktuvui: jei jo aukštis mažesnis už HeightAt - jis atsitrenkė
	public float HeightAt(float x, float z)
	{
		float gx = (x - Start()) / CellSize; //koordinatė langeliais
		float gz = (z - Start()) / CellSize;
		if (!(gx >= 0 && gz >= 0 && gx < Cells && gz < Cells))
		{
			return SeaLevel;
		}

		int column = (int)gx;
		int row = (int)gz;
		float fx = gx - column; //vieta langelio viduje, 0..1
		float fz = gz - row;

		float a = VertexHeight(column, row);         //mažiausi x ir z
		float b = VertexHeight(column + 1, row);     //+x
		float c = VertexHeight(column + 1, row + 1); //+x, +z
		float d = VertexHeight(column, row + 1);     //+z

		//langelis perkirstas įstrižaine iš a į c. Kiekvienas trikampis - plokštuma,
		//todėl aukštis keičiasi tiesiškai: pradedama nuo a ir pridedami pokyčiai x ir z kryptimis
		if (fz >= fx)
		{
			return a + fx * (c - d) + fz * (d - a); //trikampis a, d, c
		}
		return a + fx * (b - a) + fz * (c - b);     //trikampis a, c, b
	}

	//žemės aukštis iš triukšmo. Dvi priemonės, kad atrodytų kaip sala:
	//1) kvadratas: žemumos tampa lygesnės, o kalnai - statesni (0.3² = 0.09, bet 0.9² = 0.81)
	//2) "falloff": tolstant nuo centro aukštis mažinamas iki nulio, todėl kraštuose lieka tik jūra
	private float GroundHeight(ValueNoise noise, float x, float z)
	{
		float n = noise.Fractal(x / FeatureSize, z / FeatureSize, Octaves);
		//sudėtas triukšmas dažniausiai būna 0.3..0.7 (sluoksniai vidutiniškai "susividurkina"), todėl ištempiamas į 0..1
		float hills = Math.Clamp((n - 0.25f) / 0.45f, 0, 1);
		hills *= hills;

		float distance = MathF.Sqrt(x * x + z * z) / (Size() / 2); //0 centre, 1 krašto viduryje
		float falloff = 1 - SmoothStep(0.7f, 1, distance);

		float seaDepth = 0.15f * MaxHeight;
		return hills * falloff * (MaxHeight + seaDepth) - seaDepth;
	}

	//0 iki edge0, 1 nuo edge1, tarp jų - tolygi kreivė
	private static float SmoothStep(float edge0, float edge1, float x)
	{
		float t = Math.Clamp((x - edge0) / (edge1 - edge0), 0, 1);
		return ValueNoise.Smooth(t);
	}

	//kiekvienas langelis - 2 trikampiai, viršūnės prieš laikrodžio rodyklę žiūrint iš viršaus (normalės į viršų)
	private Model BuildMesh()
	{
		List<Vector3> verts = new List<Vector3>();
		for (int row = 0; row <= Cells; row++)
		{
			for (int column = 0; column <= Cells; column++)
			{
				verts.Add(new Vector3(Start() + column * CellSize, VertexHeight(column, row), Start() + row * CellSize));
			}
		}

		List<int> faces = new List<int>();
		int perRow = Cells + 1;
		for (int row = 0; row < Cells; row++)
		{
			for (int column = 0; column < Cells; column++)
			{
				int a = row * perRow + column;
				int b = a + 1;
				int c = a + perRow + 1;
				int d = a + perRow;
				faces.AddRange(new int[] { a, d, c });
				faces.AddRange(new int[] { a, c, b });
			}
		}
		return new Model(verts, faces);
	}

	private Pixel[] BuildColors(ValueNoise noise)
	{
		Pixel[] result = new Pixel[mesh.NFaces()];
		int perRow = Cells + 1;
		for (int i = 0; i < mesh.NFaces(); i++)
		{
			Vector3 a = mesh.Vert(i, 0);
			Vector3 b = mesh.Vert(i, 1);
			Vector3 c = mesh.Vert(i, 2);

			//ar visas trikampis po vandeniu: tikrinamas tikrasis žemės aukštis, nes paviršiaus aukštis ten lygus SeaLevel
			bool underwater = true;
			for (int j = 0; j < 3; j++)
			{
				Vector3 corner = mesh.Vert(i, j);
				int column = (int)MathF.Round((corner.X - Start()) / CellSize);
				int row = (int)MathF.Round((corner.Z - Start()) / CellSize);
				if (ground[row * perRow + column] >= SeaLevel)
				{
					underwater = false;
				}
			}
			if (underwater)
			{
				result[i] = Water; //vanduo be atspalvių - lygus paviršius
				continue;
			}

			float height = (a.Y + b.Y + c.Y) / 3;
			float steepness = VectorMath.TriangleNormal(a, b, c).Y; //1 - lygu, 0 - vertikali siena
			Vector3 middle = (a + b + c) / 3;
			Pixel color = Choose(height, steepness, noise.Value(middle.X / 40, middle.Z / 40));

			//kiekvienas trikampis truputį šviesesnis ar tamsesnis - paviršius neatrodo kaip nudažytas vienu teptuku
			float variation = 0.92f + 0.16f * noise.Lattice(i, 7919);
			result[i] = DirectionalLight.Shade(color, variation);
		}
		return result;
	}

	//spalva pagal aukštį ir statumą. patches - lėtai kintantis triukšmas 0..1, kad pievos būtų lopais
	public Pixel Choose(float height, float steepness, float patches)
	{
		if (height < SeaLevel + 2.5f)
		{
			return Sand; //pakrantė
		}
		if (height > 0.8f * MaxHeight && steepness > 0.55f)
		{
			return Snow; //sniegas laikosi tik ant viršūnių ir ne per stačių šlaitų
		}
		if (steepness < 0.65f || height > 0.6f * MaxHeight)
		{
			return Rock; //statūs šlaitai ir aukštikalnės
		}
		if (patches > 0.55f)
		{
			return Meadow;
		}
		return Grass;
	}
}
