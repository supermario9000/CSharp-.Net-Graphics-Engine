using System.Numerics;

public class DepthBufferTests
{
	[Fact]
	public void New_buffer_is_infinitely_far_everywhere()
	{
		DepthBuffer depth = new DepthBuffer(3, 2);

		Assert.Equal(float.PositiveInfinity, depth.Get(0, 0));
		Assert.Equal(float.PositiveInfinity, depth.Get(2, 1));
	}

	[Fact]
	public void Clear_resets_the_buffer()
	{
		DepthBuffer depth = new DepthBuffer(3, 2);
		depth.Set(1, 1, 0.5f);

		depth.Clear();

		Assert.Equal(float.PositiveInfinity, depth.Get(1, 1));
	}

	[Fact]
	public void Outside_and_bad_sizes_are_rejected()
	{
		DepthBuffer depth = new DepthBuffer(3, 2);

		Assert.Throws<ArgumentException>(() => depth.Get(3, 0));
		Assert.Throws<ArgumentException>(() => depth.Set(0, -1, 0));
		Assert.Throws<ArgumentException>(() => new DepthBuffer(0, 5));
	}

	[Fact]
	public void Depth_buffer_must_match_the_image()
	{
		Image img = ImageAssert.NewImage(10, 10);

		Assert.Throws<ArgumentException>(() => img.FillTriangle(0, 0, 0, 5, 0, 0, 0, 5, 0, Colors.Red, new DepthBuffer(10, 11)));
		Assert.Throws<ArgumentException>(() => img.FillTriangle(0, 0, 0, 5, 0, 0, 0, 5, 0, Colors.Red, new DepthBuffer(9, 10)));
	}
}

//2D trikampiai su gyliu
public class DepthTriangleTests
{
	[Fact]
	public void Depth_is_blended_between_the_corners()
	{
		//gylis = 0.2 + 0.02 * x + 0.04 * y
		Image img = ImageAssert.NewImage(11, 11);
		DepthBuffer depth = new DepthBuffer(11, 11);
		img.FillTriangle(0, 0, 0.2f, 10, 0, 0.4f, 0, 10, 0.6f, Colors.Red, depth);

		MathAssert.Near(0.2f, depth.Get(0, 0));
		MathAssert.Near(0.4f, depth.Get(10, 0));
		MathAssert.Near(0.6f, depth.Get(0, 10));
		MathAssert.Near(0.3f, depth.Get(5, 0));
		MathAssert.Near(0.32f, depth.Get(2, 2));
		Assert.Equal(float.PositiveInfinity, depth.Get(10, 10)); //už trikampio
	}

	[Fact]
	public void Same_shape_as_the_flat_fill()
	{
		Image flat = ImageAssert.NewImage(30, 30);
		Image withDepth = ImageAssert.NewImage(30, 30);
		flat.FillTriangle(3, 2, 28, 11, 9, 27, Colors.Red);
		withDepth.FillTriangle(3, 2, 0.5f, 28, 11, 0.5f, 9, 27, 0.5f, Colors.Red, new DepthBuffer(30, 30));

		ImageAssert.Equal(flat, withDepth);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void Nearer_triangle_wins_in_any_order(bool nearFirst)
	{
		Image img = ImageAssert.NewImage(10, 10);
		DepthBuffer depth = new DepthBuffer(10, 10);

		if (nearFirst)
		{
			img.FillTriangle(0, 0, 0.2f, 9, 0, 0.2f, 0, 9, 0.2f, Colors.Red, depth);
			img.FillTriangle(0, 0, 0.7f, 9, 0, 0.7f, 0, 9, 0.7f, Colors.Green, depth);
		}
		else
		{
			img.FillTriangle(0, 0, 0.7f, 9, 0, 0.7f, 0, 9, 0.7f, Colors.Green, depth);
			img.FillTriangle(0, 0, 0.2f, 9, 0, 0.2f, 0, 9, 0.2f, Colors.Red, depth);
		}

		Assert.Equal(Colors.Red, img.GetPixel(3, 3));
		MathAssert.Near(0.2f, depth.Get(3, 3));
	}

	[Fact]
	public void At_equal_depth_the_first_triangle_stays()
	{
		Image img = ImageAssert.NewImage(10, 10);
		DepthBuffer depth = new DepthBuffer(10, 10);
		img.FillTriangle(0, 0, 0.5f, 9, 0, 0.5f, 0, 9, 0.5f, Colors.Red, depth);
		img.FillTriangle(0, 0, 0.5f, 9, 0, 0.5f, 0, 9, 0.5f, Colors.Green, depth);

		Assert.Equal(Colors.Red, img.GetPixel(3, 3));
	}

	[Fact]
	public void Crossing_triangles_each_win_where_they_are_nearer()
	{
		//raudonas arti kairėje, žalias arti dešinėje, susikerta per vidurį (x = 10)
		Image img = ImageAssert.NewImage(21, 21);
		DepthBuffer depth = new DepthBuffer(21, 21);
		img.FillTriangle(0, 0, 0.1f, 20, 0, 0.9f, 0, 20, 0.1f, Colors.Red, depth);
		img.FillTriangle(0, 0, 0.9f, 20, 0, 0.1f, 0, 20, 0.9f, Colors.Green, depth);

		Assert.Equal(Colors.Red, img.GetPixel(3, 5));
		Assert.Equal(Colors.Green, img.GetPixel(14, 2));
	}
}

//3D modeliai
public class SolidTests
{
	private static readonly Pixel Cyan = new Pixel(0, 255, 255, 255);
	private static readonly Pixel Magenta = new Pixel(255, 0, 255, 255);
	private static readonly Pixel Yellow = new Pixel(255, 255, 0, 255);
	//priekis, galas, dešinė, kairė, viršus, apačia - kaip Model.Cube()
	private static readonly Pixel[] FaceColors = { Colors.Red, Cyan, Colors.Green, Magenta, Colors.Blue, Yellow };

	[Fact]
	public void Cube_triangles_face_outwards()
	{
		//kryptis, statmena trikampiui (pagal viršūnių tvarką), turi rodyti iš kubo centro į lauką
		Model cube = Model.Cube();
		Assert.Equal(12, cube.NFaces());
		for (int i = 0; i < cube.NFaces(); i++)
		{
			Vector3 a = cube.Vert(i, 0);
			Vector3 normal = VectorMath.Cross(cube.Vert(i, 1) - a, cube.Vert(i, 2) - a);
			Assert.True(VectorMath.Dot(normal, a) > 0, "Triangle " + i + " faces inwards");
		}
	}

	[Theory]
	[InlineData(0, 0, 6, 0)]  //priekis
	[InlineData(0, 0, -6, 1)] //galas
	[InlineData(6, 0, 0, 2)]  //dešinė
	[InlineData(-6, 0, 0, 3)]
	[InlineData(0, 6, 0, 4)]  //viršus
	[InlineData(0, -6, 0, 5)]
	public void Only_the_side_facing_the_camera_is_visible(float x, float y, float z, int face)
	{
		Image img = Draw(Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(x, y, z), Vector3.Zero));

		Assert.Equal(1, CountColors(img)); //tik viena spalva (be juodos)
		Assert.Equal(FaceColors[face], img.GetPixel(50, 50));
	}

	[Fact]
	public void Cube_from_a_corner_shows_three_sides()
	{
		Image img = Draw(Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(4, 3, 5), Vector3.Zero));

		Assert.Equal(3, CountColors(img));
		Assert.Equal(0, CountPixels(img, Cyan));    //galas
		Assert.Equal(0, CountPixels(img, Magenta)); //kairė
		Assert.Equal(0, CountPixels(img, Yellow));  //apačia
	}

	[Theory]
	[InlineData(0)]
	[InlineData(0.5f)]
	[InlineData(1.3f)]
	[InlineData(2.9f)]
	[InlineData(4.4f)]
	public void Rotating_cube_looks_the_same_in_any_draw_order(float angle)
	{
		Matrix4x4 world = VectorMath.Multiply(VectorMath.RotationX(angle * 0.7f), VectorMath.RotationY(angle));
		Camera camera = new Camera(new Vector3(0, 1, 5), Vector3.Zero);

		Image normal = Draw(Model.Cube(), world, camera);
		Image reversed = Draw(Reversed(Model.Cube()), world, camera, true);

		ImageAssert.Equal(normal, reversed);
		Assert.InRange(CountColors(normal), 1, 3); //daugiau negu 3 sienų vienu metu pamatyti negalima
	}

	[Fact]
	public void Depth_buffer_must_be_cleared_between_frames()
	{
		Image img = ImageAssert.NewImage(101, 101);
		DepthBuffer depth = new DepthBuffer(101, 101);
		Solid.DrawModel(img, depth, Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 3), Vector3.Zero), FaceColors);

		//antras kadras: kamera toliau. Neišvalius gylio, naujas kubas yra toliau už seną ir nepiešiamas
		img.Clear();
		Solid.DrawModel(img, depth, Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 10), Vector3.Zero), FaceColors);
		Assert.Equal(0, CountColors(img));

		img.Clear();
		depth.Clear();
		Solid.DrawModel(img, depth, Model.Cube(), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 10), Vector3.Zero), FaceColors);
		Assert.Equal(Colors.Red, img.GetPixel(50, 50));
	}

	[Fact]
	public void Triangle_partly_behind_the_camera_is_cut()
	{
		//grindys, einančios ir už kameros: matoma tik apatinė nuotraukos pusė, viršus lieka juodas
		Model floor = Triangle(new Vector3(-50, -1, 20), new Vector3(50, -1, 20), new Vector3(0, -1, -50));
		Image img = Draw(floor, Matrix4x4.Identity, new Camera(Vector3.Zero, new Vector3(0, 0, -1), 90), Colors.Red);

		Assert.Equal(Colors.Red, img.GetPixel(50, 100));
		Assert.Equal(Colors.Red, img.GetPixel(0, 100));
		Assert.Equal(Colors.Black, img.GetPixel(50, 49));
		Assert.Equal(Colors.Black, img.GetPixel(50, 0));
	}

	[Fact]
	public void Triangle_completely_behind_the_camera_is_not_drawn()
	{
		Model behind = Triangle(new Vector3(-1, -1, 5), new Vector3(1, -1, 5), new Vector3(0, 1, 5));
		Image img = Draw(behind, Matrix4x4.Identity, new Camera(Vector3.Zero, new Vector3(0, 0, -1)), Colors.Red);

		Assert.Equal(0, CountColors(img));
	}

	[Fact]
	public void Camera_inside_the_cube_sees_the_walls_around_it()
	{
		Image img = Draw(Model.Cube(), Matrix4x4.Identity, new Camera(Vector3.Zero, new Vector3(0, 0, -1), 120));

		Assert.Equal(Cyan, img.GetPixel(50, 50)); //galinė siena priekyje
		Assert.Equal(0, CountPixels(img, Colors.Black)); //sienos visur aplink
	}

	[Fact]
	public void Very_far_objects_still_hide_each_other()
	{
		Camera camera = new Camera(Vector3.Zero, new Vector3(0, 0, -1), 60);
		camera.Far = 1000000;
		Model far = Triangle(new Vector3(-100000, -100000, -200000), new Vector3(100000, -100000, -200000), new Vector3(0, 100000, -200000));
		Model nearer = Triangle(new Vector3(-50000, -50000, -100000), new Vector3(50000, -50000, -100000), new Vector3(0, 50000, -100000));

		Image img = ImageAssert.NewImage(101, 101);
		DepthBuffer depth = new DepthBuffer(101, 101);
		Solid.DrawModel(img, depth, nearer, Matrix4x4.Identity, camera, Colors.Red);
		Solid.DrawModel(img, depth, far, Matrix4x4.Identity, camera, Colors.Green);

		Assert.Equal(Colors.Red, img.GetPixel(50, 50));
		Assert.True(depth.Get(50, 50) >= 0 && depth.Get(50, 50) <= 1);
	}

	[Fact]
	public void Beyond_far_is_not_drawn()
	{
		Camera camera = new Camera(Vector3.Zero, new Vector3(0, 0, -1));
		camera.Far = 10;
		Model triangle = Triangle(new Vector3(-10, -10, -20), new Vector3(10, -10, -20), new Vector3(0, 10, -20));

		Assert.Equal(0, CountColors(Draw(triangle, Matrix4x4.Identity, camera, Colors.Red)));
	}

	[Fact]
	public void Model_from_lists_is_checked()
	{
		List<Vector3> verts = new List<Vector3> { Vector3.Zero, Vector3.UnitX, Vector3.UnitY };

		Assert.Throws<ArgumentException>(() => new Model(verts, new List<int> { 0, 1 }));
		Assert.Throws<ArgumentException>(() => new Model(verts, new List<int> { 0, 1, 3 }));
		Assert.Throws<ArgumentException>(() => new Model(verts, new List<int> { 0, 1, -1 }));
	}

	private static Image Draw(Model model, Matrix4x4 world, Camera camera, bool reversedColors = false)
	{
		Pixel[] colors = new Pixel[12];
		for (int i = 0; i < 12; i++)
		{
			colors[i] = FaceColors[i / 2];
		}
		if (reversedColors)
		{
			Array.Reverse(colors);
		}
		Image img = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(img, new DepthBuffer(101, 101), model, world, camera, colors);
		return img;
	}

	private static Image Draw(Model model, Matrix4x4 world, Camera camera, Pixel color)
	{
		Image img = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(img, new DepthBuffer(101, 101), model, world, camera, color);
		return img;
	}

	private static Model Triangle(Vector3 a, Vector3 b, Vector3 c)
	{
		return new Model(new List<Vector3> { a, b, c }, new List<int> { 0, 1, 2 });
	}

	private static Model Reversed(Model model)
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

	//kiek skirtingų spalvų (be juodos) yra nuotraukoje
	private static int CountColors(Image img)
	{
		HashSet<Pixel> colors = new HashSet<Pixel>();
		for (int y = 0; y < img.height; y++)
		{
			for (int x = 0; x < img.width; x++)
			{
				colors.Add(img.GetPixel(x, y));
			}
		}
		colors.Remove(Colors.Black);
		return colors.Count;
	}

	private static int CountPixels(Image img, Pixel color)
	{
		int count = 0;
		for (int y = 0; y < img.height; y++)
		{
			for (int x = 0; x < img.width; x++)
			{
				if (img.GetPixel(x, y).Equals(color))
				{
					count++;
				}
			}
		}
		return count;
	}
}
