using System.Numerics;
using FlightGame;

namespace FlightGame.Tests;

public class ValueNoiseTests
{
	[Fact]
	public void SameSeedGivesSameNoise()
	{
		ValueNoise a = new ValueNoise(5);
		ValueNoise b = new ValueNoise(5);
		for (int i = 0; i < 100; i++)
		{
			Assert.Equal(a.Value(i * 0.37f, i * -1.21f), b.Value(i * 0.37f, i * -1.21f));
		}
	}

	[Fact]
	public void DifferentSeedsGiveDifferentNoise()
	{
		ValueNoise a = new ValueNoise(5);
		ValueNoise b = new ValueNoise(6);
		int different = 0;
		for (int i = 0; i < 100; i++)
		{
			if (a.Lattice(i, i * 3) != b.Lattice(i, i * 3))
			{
				different++;
			}
		}
		Assert.True(different > 95);
	}

	[Fact]
	public void ValuesStayBetweenZeroAndOne()
	{
		ValueNoise noise = new ValueNoise(1);
		Random random = new Random(2);
		for (int i = 0; i < 10000; i++)
		{
			float x = (float)(random.NextDouble() * 2000 - 1000);
			float z = (float)(random.NextDouble() * 2000 - 1000);
			float v = noise.Value(x, z);
			float f = noise.Fractal(x, z, 5);
			Assert.InRange(v, 0, 1);
			Assert.InRange(f, 0, 1);
		}
	}

	[Fact]
	public void LatticeValuesAreSpreadOut()
	{
		//hash turi duoti įvairias reikšmes, ne kelias tas pačias: vidurkis apie 0.5, naudojamas visas intervalas
		ValueNoise noise = new ValueNoise(3);
		float sum = 0;
		float min = 1;
		float max = 0;
		int count = 0;
		for (int x = -50; x < 50; x++)
		{
			for (int z = -50; z < 50; z++)
			{
				float v = noise.Lattice(x, z);
				sum += v;
				min = MathF.Min(min, v);
				max = MathF.Max(max, v);
				count++;
			}
		}
		Assert.InRange(sum / count, 0.47f, 0.53f);
		Assert.True(min < 0.01f);
		Assert.True(max > 0.99f);
	}

	[Fact]
	public void NoiseMatchesLatticeAtWholeNumbers()
	{
		ValueNoise noise = new ValueNoise(9);
		Assert.Equal(noise.Lattice(3, -4), noise.Value(3, -4), 6);
		Assert.Equal(noise.Lattice(-10, 7), noise.Value(-10, 7), 6);
	}

	[Fact]
	public void NoiseIsSmooth()
	{
		//mažas žingsnis - mažas pokytis. Tikrinama ir per tinklelio linijas (x = 1, 2, 3...)
		ValueNoise noise = new ValueNoise(4);
		for (float x = 0; x < 5; x += 0.01f)
		{
			float change = MathF.Abs(noise.Value(x + 0.001f, 0.5f) - noise.Value(x, 0.5f));
			Assert.True(change < 0.002f, "Jump at x = " + x);
		}
	}

	[Fact]
	public void SmoothCurveHasFlatEnds()
	{
		Assert.Equal(0, ValueNoise.Smooth(0));
		Assert.Equal(1, ValueNoise.Smooth(1));
		Assert.Equal(0.5f, ValueNoise.Smooth(0.5f));
		Assert.True(ValueNoise.Smooth(0.01f) < 0.001f); //prie galų beveik nesikeičia
	}

	[Fact]
	public void FractalNeedsAnOctave()
	{
		Assert.Throws<ArgumentException>(() => new ValueNoise(1).Fractal(0, 0, 0));
	}
}

public class TerrainTests
{
	//vienas reljefas visiems testams: kurti jį kiekvienam testui iš naujo būtų lėčiau
	private static readonly Terrain terrain = new Terrain(7);

	//skirtumas, o ne "3 skaičiai po kablelio": 57.9025 ir 57.9024 skiriasi tik 0.0001, bet suapvalinti skirtųsi
	private static void AssertClose(float expected, float actual)
	{
		Assert.True(MathF.Abs(expected - actual) < 0.001f, "Expected " + expected + ", got " + actual);
	}

	[Fact]
	public void SameSeedGivesSameIsland()
	{
		Terrain again = new Terrain(7);
		for (int i = 0; i <= terrain.Cells; i += 5)
		{
			Assert.Equal(terrain.VertexHeight(i, terrain.Cells - i), again.VertexHeight(i, terrain.Cells - i));
		}
	}

	[Fact]
	public void DifferentSeedGivesDifferentIsland()
	{
		Terrain other = new Terrain(8);
		Assert.NotEqual(terrain.HeightAt(0, 0), other.HeightAt(0, 0));
	}

	[Fact]
	public void MeshSizeMatchesGrid()
	{
		int n = terrain.Cells;
		Assert.Equal((n + 1) * (n + 1), terrain.Mesh().NVerts());
		Assert.Equal(n * n * 2, terrain.Mesh().NFaces());
		Assert.Equal(terrain.Mesh().NFaces(), terrain.Colors().Length);
	}

	[Fact]
	public void IslandIsCentered()
	{
		Assert.Equal(-terrain.Size() / 2, terrain.Start());
		Assert.Equal(new Vector3(terrain.Start(), terrain.VertexHeight(0, 0), terrain.Start()), terrain.Mesh().Vert(0));
	}

	[Fact]
	public void HeightsStayBetweenSeaLevelAndMaximum()
	{
		float highest = 0;
		for (int row = 0; row <= terrain.Cells; row++)
		{
			for (int column = 0; column <= terrain.Cells; column++)
			{
				float h = terrain.VertexHeight(column, row);
				Assert.InRange(h, Terrain.SeaLevel, terrain.MaxHeight);
				highest = MathF.Max(highest, h);
			}
		}
		Assert.True(highest > terrain.MaxHeight / 2, "The island should have real mountains");
	}

	[Fact]
	public void EdgesAreSea()
	{
		//kraštuose triukšmas užgesinamas - salos ribose nėra "nukirstų" kalnų
		for (int i = 0; i <= terrain.Cells; i++)
		{
			Assert.Equal(Terrain.SeaLevel, terrain.VertexHeight(i, 0));
			Assert.Equal(Terrain.SeaLevel, terrain.VertexHeight(0, i));
			Assert.Equal(Terrain.SeaLevel, terrain.VertexHeight(i, terrain.Cells));
			Assert.Equal(Terrain.SeaLevel, terrain.VertexHeight(terrain.Cells, i));
		}
	}

	[Fact]
	public void OutsideTheIslandIsSeaLevel()
	{
		Assert.Equal(Terrain.SeaLevel, terrain.HeightAt(10000, 0));
		Assert.Equal(Terrain.SeaLevel, terrain.HeightAt(0, -10000));
		Assert.Equal(Terrain.SeaLevel, terrain.HeightAt(float.NaN, 0));
	}

	[Fact]
	public void HeightAtGridPointIsVertexHeight()
	{
		for (int row = 1; row < terrain.Cells; row += 7)
		{
			for (int column = 1; column < terrain.Cells; column += 5)
			{
				float x = terrain.Start() + column * terrain.CellSize;
				float z = terrain.Start() + row * terrain.CellSize;
				AssertClose(terrain.VertexHeight(column, row), terrain.HeightAt(x, z));
			}
		}
	}

	[Fact]
	public void HeightAtLiesOnTheDrawnTriangles()
	{
		//kiekvieno trikampio svorio centre HeightAt turi sutapti su trikampio plokštuma - ten, kur žaidėjas mato žemę
		Model mesh = terrain.Mesh();
		for (int i = 0; i < mesh.NFaces(); i += 13)
		{
			Vector3 middle = (mesh.Vert(i, 0) + mesh.Vert(i, 1) + mesh.Vert(i, 2)) / 3;
			AssertClose(middle.Y, terrain.HeightAt(middle.X, middle.Z));
		}
	}

	[Fact]
	public void HeightAtIsContinuous()
	{
		//einant tiesia linija per visą salą, aukštis neturi šokinėti (tarp trikampių - jokių laiptų)
		float maxSlopePerUnit = terrain.MaxHeight; //daugiau nei bet koks tikras šlaitas
		float step = 0.05f;
		for (float x = terrain.Start(); x < -terrain.Start(); x += step)
		{
			float change = MathF.Abs(terrain.HeightAt(x + step, 13.7f) - terrain.HeightAt(x, 13.7f));
			Assert.True(change <= maxSlopePerUnit * step, "Jump at x = " + x);
		}
	}

	[Fact]
	public void AllTrianglesFaceUp()
	{
		Model mesh = terrain.Mesh();
		for (int i = 0; i < mesh.NFaces(); i++)
		{
			Vector3 normal = VectorMath.TriangleNormal(mesh.Vert(i, 0), mesh.Vert(i, 1), mesh.Vert(i, 2));
			Assert.True(normal.Y > 0, "Triangle " + i + " faces down");
		}
	}

	[Fact]
	public void IslandHasWaterAndLand()
	{
		int water = 0;
		foreach (Pixel c in terrain.Colors())
		{
			if (c.Equals(Terrain.Water))
			{
				water++;
			}
		}
		int total = terrain.Colors().Length;
		Assert.InRange(water, total / 5, total * 4 / 5);
	}

	[Fact]
	public void ColorsFollowHeightAndSteepness()
	{
		Assert.Equal(Terrain.Sand, terrain.Choose(1, 1, 0));
		Assert.Equal(Terrain.Grass, terrain.Choose(20, 1, 0));
		Assert.Equal(Terrain.Meadow, terrain.Choose(20, 1, 1));
		Assert.Equal(Terrain.Rock, terrain.Choose(20, 0.3f, 0)); //statu
		Assert.Equal(Terrain.Rock, terrain.Choose(terrain.MaxHeight * 0.7f, 1, 0)); //aukštai
		Assert.Equal(Terrain.Snow, terrain.Choose(terrain.MaxHeight * 0.9f, 0.9f, 0));
		Assert.Equal(Terrain.Rock, terrain.Choose(terrain.MaxHeight * 0.9f, 0.3f, 0)); //ant uolos sniegas nesilaiko
	}

	[Fact]
	public void InvalidTerrainIsRejected()
	{
		Assert.Throws<ArgumentException>(() => new Terrain(1, 0));
		Assert.Throws<ArgumentException>(() => new Terrain(1, 4, 0));
		Assert.Throws<ArgumentException>(() => new Terrain(1, 4, 1, -5));
		Assert.Throws<ArgumentException>(() => terrain.VertexHeight(-1, 0));
		Assert.Throws<ArgumentException>(() => terrain.VertexHeight(0, terrain.Cells + 1));
	}
}

public class WorldTests
{
	[Fact]
	public void SeaIsOneFlatSquareFacingUp()
	{
		Model sea = World.Sea(100, -2);
		Assert.Equal(2, sea.NFaces());
		for (int i = 0; i < 2; i++)
		{
			Vector3 normal = VectorMath.TriangleNormal(sea.Vert(i, 0), sea.Vert(i, 1), sea.Vert(i, 2));
			Assert.Equal(1, normal.Y, 5);
			Assert.Equal(-2, sea.Vert(i, 0).Y);
		}
	}

	[Fact]
	public void SeaIsBelowTheIslandWater()
	{
		//kitaip toli jūra "persišviestų" per salos vandenį ir pakrantes
		World world = new World(7);
		Image img = new Image(64, 36);
		DepthBuffer depth = new DepthBuffer(64, 36);
		Camera camera = new Camera(new Vector3(0, 300, 0), new Vector3(0, 0, -30)); //beveik tiesiai žemyn
		img.Clear(Game.Sky);
		Assert.True(world.Draw(img, depth, camera) > 0);
		Assert.NotEqual(Game.Sky, img.GetPixel(32, 18)); //tiesiai žemyn - sala
	}
}
