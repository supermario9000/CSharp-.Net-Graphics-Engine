using System.Numerics;

namespace FlightGame;

//bandomoji scena langui išbandyti: languota žemė, besisukančių kubų žiedas ir bokštas viduryje.
//vėliau ją pakeis sugeneruotas reljefas
public class TestScene
{
	public const int Tiles = 20;          //žemė - Tiles x Tiles langelių
	public const float TileSize = 6;
	public const int CubeCount = 10;
	public const float RingRadius = 25;

	private readonly Model ground;
	private readonly Pixel[] groundColors;
	private readonly Model cube;
	private readonly Texture crate;
	private readonly Pixel[] cubeColors;
	private readonly DirectionalLight light;

	public TestScene()
	{
		ground = Ground(Tiles, TileSize);
		groundColors = GroundColors(Tiles);
		cube = Model.Cube();
		crate = Texture.Checkerboard(4, 8, new Pixel(230, 180, 60, 255), new Pixel(150, 80, 30, 255));
		//spalvos kartojasi kas trikampį, o kiekviena siena - 2 trikampiai. Todėl kiekviena spalva po du kartus:
		//sienos pakaitomis raudonos ir mėlynos, o ne perskeltos įstrižai
		Pixel red = new Pixel(200, 60, 60, 255);
		Pixel blue = new Pixel(60, 120, 220, 255);
		cubeColors = new Pixel[] { red, red, blue, blue };
		light = new DirectionalLight(new Vector3(0.4f, 1, 0.3f), 0.3f);
	}

	//time - sekundės nuo žaidimo pradžios, kubams sukti. Grąžina, kiek trikampių nupiešta
	public int Draw(Image img, DepthBuffer depth, Camera camera, float time)
	{
		int drawn = Solid.DrawModel(img, depth, ground, Matrix4x4.Identity, camera, groundColors, light, cullBackFaces: true);

		for (int i = 0; i < CubeCount; i++)
		{
			float angle = i * 2 * MathF.PI / CubeCount;
			float bob = MathF.Sin(time * 2 + i); //kubai lėtai kyla ir leidžiasi, kiekvienas savo ritmu
			Vector3 position = new Vector3(MathF.Cos(angle) * RingRadius, 4 + bob, MathF.Sin(angle) * RingRadius);

			//eilutinių vektorių tvarka: pirma mastelis, tada sukimas, tada perkėlimas į vietą
			Matrix4x4 world = VectorMath.Scaling(2, 2, 2) * VectorMath.RotationY(time + i) * VectorMath.Translation(position.X, position.Y, position.Z);

			if (i % 2 == 0)
			{
				drawn += Solid.DrawModel(img, depth, cube, world, camera, cubeColors, light, cullBackFaces: true, texture: crate);
			}
			else
			{
				drawn += Solid.DrawModel(img, depth, cube, world, camera, cubeColors, light, cullBackFaces: true);
			}
		}

		//bokštas: kubas, ištemptas aukštyn. Gerai matosi perspektyva ir kaip artimi daiktai uždengia tolimus
		Matrix4x4 tower = VectorMath.Scaling(3, 10, 3) * VectorMath.Translation(0, 10, 0);
		drawn += Solid.DrawModel(img, depth, cube, tower, camera, new Pixel(200, 200, 210, 255), light, cullBackFaces: true);
		return drawn;
	}

	//plokščia žemė y = 0, centre (0,0,0). Kiekvienas langelis - 2 trikampiai,
	//viršūnės eina prieš laikrodžio rodyklę žiūrint iš viršaus, todėl normalės rodo aukštyn
	public static Model Ground(int tiles, float tileSize)
	{
		if (tiles <= 0 || !(tileSize > 0))
		{
			throw new ArgumentException("The ground needs at least one tile of positive size");
		}

		List<Vector3> verts = new List<Vector3>();
		float start = -tiles * tileSize / 2;
		for (int row = 0; row <= tiles; row++)
		{
			for (int column = 0; column <= tiles; column++)
			{
				verts.Add(new Vector3(start + column * tileSize, 0, start + row * tileSize));
			}
		}

		List<int> faces = new List<int>();
		int perRow = tiles + 1;
		for (int row = 0; row < tiles; row++)
		{
			for (int column = 0; column < tiles; column++)
			{
				int a = row * perRow + column; //mažiausi x ir z
				int b = a + 1;                 //+x
				int c = a + perRow + 1;        //+x, +z
				int d = a + perRow;            //+z
				faces.AddRange(new int[] { a, d, c });
				faces.AddRange(new int[] { a, c, b });
			}
		}
		return new Model(verts, faces);
	}

	//po spalvą kiekvienam trikampiui: abu langelio trikampiai tos pačios spalvos, langeliai - šachmatų tvarka
	public static Pixel[] GroundColors(int tiles)
	{
		Pixel light = new Pixel(110, 170, 80, 255);
		Pixel dark = new Pixel(80, 140, 60, 255);
		Pixel[] colors = new Pixel[tiles * tiles * 2];
		for (int row = 0; row < tiles; row++)
		{
			for (int column = 0; column < tiles; column++)
			{
				Pixel color = dark;
				if ((row + column) % 2 == 0)
				{
					color = light;
				}
				int tile = row * tiles + column;
				colors[tile * 2] = color;
				colors[tile * 2 + 1] = color;
			}
		}
		return colors;
	}
}
