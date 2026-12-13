using System.Numerics;

public class TextureSamplingTests
{
	//2x2 tekstūra: viršuje raudona ir žalia, apačioje mėlyna ir balta
	private static Texture Corners(WrapMode wrap = WrapMode.Clamp)
	{
		Image img = new Image(2, 2);
		img.SetPixel(0, 0, Colors.Red);
		img.SetPixel(1, 0, Colors.Green);
		img.SetPixel(0, 1, Colors.Blue);
		img.SetPixel(1, 1, Colors.White);
		return new Texture(img, wrap);
	}

	[Fact]
	public void V_goes_up_so_zero_zero_is_the_bottom_left()
	{
		Texture t = Corners();

		Assert.Equal(Colors.Blue, t.Sample(0, 0));
		Assert.Equal(Colors.White, t.Sample(0.99f, 0));
		Assert.Equal(Colors.Red, t.Sample(0, 0.99f));
		Assert.Equal(Colors.Green, t.Sample(0.99f, 0.99f));
	}

	[Fact]
	public void Every_texel_covers_an_equal_slice()
	{
		Image img = new Image(4, 1);
		Pixel[] colors = { Colors.Red, Colors.Green, Colors.Blue, Colors.White };
		for (int x = 0; x < 4; x++)
		{
			img.SetPixel(x, 0, colors[x]);
		}
		Texture t = new Texture(img);

		Assert.Equal(Colors.Red, t.Sample(0.24f, 0.5f));
		Assert.Equal(Colors.Green, t.Sample(0.25f, 0.5f));
		Assert.Equal(Colors.Green, t.Sample(0.49f, 0.5f));
		Assert.Equal(Colors.Blue, t.Sample(0.5f, 0.5f));
		Assert.Equal(Colors.White, t.Sample(0.75f, 0.5f));
	}

	[Fact]
	public void One_is_the_last_texel_with_clamp_and_the_first_with_repeat()
	{
		Assert.Equal(Colors.Green, Corners(WrapMode.Clamp).Sample(1, 1));
		Assert.Equal(Colors.Blue, Corners(WrapMode.Repeat).Sample(1, 1)); //1 tas pats kaip 0
	}

	[Theory]
	[InlineData(1.25f, 0.25f)]
	[InlineData(5.25f, 3.25f)]
	[InlineData(-0.75f, -1.75f)]
	public void Repeat_uses_only_the_fraction(float u, float v)
	{
		Assert.Equal(Corners(WrapMode.Repeat).Sample(0.25f, 0.25f), Corners(WrapMode.Repeat).Sample(u, v));
	}

	[Fact]
	public void Clamp_sticks_to_the_nearest_edge()
	{
		Texture t = Corners(WrapMode.Clamp);

		Assert.Equal(Colors.White, t.Sample(7, -3));
		Assert.Equal(Colors.Red, t.Sample(-0.5f, 1.5f));
		Assert.Equal(Colors.Blue, t.Sample(float.NaN, float.NegativeInfinity));
	}

	[Fact]
	public void Sampling_is_deterministic()
	{
		Texture t = Texture.Checkerboard(8, 3, Colors.Red, Colors.White);
		for (float u = -1; u < 2; u += 0.0137f)
		{
			Assert.Equal(t.Sample(u, u * 0.7f), t.Sample(u, u * 0.7f));
		}
	}

	[Fact]
	public void Checkerboard_starts_with_the_first_color_at_the_bottom_left()
	{
		Texture t = Texture.Checkerboard(4, 5, Colors.Red, Colors.White);

		Assert.Equal(20, t.Width());
		Assert.Equal(20, t.Height());
		Assert.Equal(Colors.Red, t.Sample(0.1f, 0.1f));
		Assert.Equal(Colors.White, t.Sample(0.3f, 0.1f));
		Assert.Equal(Colors.White, t.Sample(0.1f, 0.3f));
		Assert.Equal(Colors.Red, t.Sample(0.3f, 0.3f));
	}
}

public class TextureRenderingTests
{
	private static readonly Camera Front = new Camera(new Vector3(0, 0, 2), Vector3.Zero, 90);

	//kvadratas nuo -1 iki 1, atsuktas į kamerą, tekstūros koordinatės nuo 0 iki 1
	private static Model Square()
	{
		List<Vector3> corners = new List<Vector3> { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
		List<Vector2> uvs = new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
		List<int> faces = new List<int> { 0, 1, 2, 0, 2, 3 };
		return new Model(corners, faces, uvs, faces);
	}

	private static Image Draw(Model model, Matrix4x4 world, Camera camera, Texture texture, bool perspectiveCorrect = true)
	{
		Image img = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(img, new DepthBuffer(101, 101), model, world, camera, Colors.White, texture: texture, perspectiveCorrect: perspectiveCorrect);
		return img;
	}

	[Fact]
	public void Four_corners_use_the_four_texture_corners()
	{
		Image texture = new Image(2, 2);
		texture.SetPixel(0, 0, Colors.Red);
		texture.SetPixel(1, 0, Colors.Green);
		texture.SetPixel(0, 1, Colors.Blue);
		texture.SetPixel(1, 1, Colors.White);

		//kvadratas užima pikselius nuo 25 iki 75
		Image img = Draw(Square(), Matrix4x4.Identity, Front, new Texture(texture));

		Assert.Equal(Colors.Red, img.GetPixel(26, 26));   //viršus kairė
		Assert.Equal(Colors.Green, img.GetPixel(74, 26)); //viršus dešinė
		Assert.Equal(Colors.Blue, img.GetPixel(26, 74));  //apačia kairė
		Assert.Equal(Colors.White, img.GetPixel(74, 74)); //apačia dešinė
	}

	[Fact]
	public void Checkerboard_maps_to_the_square()
	{
		Image img = Draw(Square(), Matrix4x4.Identity, Front, Texture.Checkerboard(4, 4, Colors.Red, Colors.Green));

		//4x4 langeliai po 12.5 pikselio; tikriname kiekvieno langelio vidurį
		for (int row = 0; row < 4; row++)
		{
			for (int column = 0; column < 4; column++)
			{
				int x = (int)(25 + 12.5 * column + 6);
				int y = (int)(75 - 12.5 * row - 6); //eilutės skaičiuojamos nuo apačios
				Pixel expected = Colors.Green;
				if ((row + column) % 2 == 0)
				{
					expected = Colors.Red;
				}
				Assert.Equal(expected, img.GetPixel(x, y));
			}
		}
	}

	[Fact]
	public void Texture_is_shaded_by_the_light()
	{
		Image img = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(img, new DepthBuffer(101, 101), Square(), Matrix4x4.Identity, Front, Colors.White,
			new DirectionalLight(Vector3.UnitX, 0.5f), texture: Texture.Checkerboard(1, 1, Colors.White, Colors.White));

		Assert.Equal(new Pixel(128, 128, 128, 255), img.GetPixel(50, 50)); //tik aplinkos šviesa: 255 * 0.5
	}

	//grindys: viršutinė tekstūros pusė (v > 0.5) raudona, apatinė balta.
	//3D erdvėje riba v = 0.5 yra tiesi linija per grindų vidurį, todėl ekrane ji turi būti vienoje eilutėje
	private static int[] BoundaryRows(bool perspectiveCorrect, out int expectedRow)
	{
		Image halves = new Image(1, 2);
		halves.SetPixel(0, 0, Colors.Red);
		halves.SetPixel(0, 1, Colors.White);

		Matrix4x4 floor = VectorMath.Multiply(VectorMath.Multiply(VectorMath.RotationX(-MathF.PI / 2), VectorMath.Scaling(2, 1, 4)), VectorMath.Translation(0, -1, -4));
		Camera camera = new Camera(new Vector3(0, 0.5f, 2), new Vector3(0, -1, -4));
		Image img = Draw(Square(), floor, camera, new Texture(halves), perspectiveCorrect);

		Matrix4x4 full = Projection.FullMatrix(101, 101, floor, camera);
		Vector4 center = VectorMath.Transform(new Vector4(0, 0, 0, 1), full);
		expectedRow = Projection.ToScreen(center, 101, 101).y;

		int[] rows = new int[5];
		int[] columns = { 30, 40, 50, 60, 70 };
		for (int i = 0; i < columns.Length; i++)
		{
			rows[i] = -1;
			for (int y = 1; y < 101; y++)
			{
				if (!img.GetPixel(columns[i], y).Equals(img.GetPixel(columns[i], y - 1)) && !img.GetPixel(columns[i], y - 1).Equals(Colors.Black))
				{
					rows[i] = y;
					break;
				}
			}
		}
		return rows;
	}

	[Fact]
	public void Perspective_correct_texture_is_not_bent()
	{
		int expected;
		int[] rows = BoundaryRows(true, out expected);

		foreach (int row in rows)
		{
			Assert.InRange(row, expected - 1, expected + 1);
		}
	}

	[Fact]
	public void Without_correction_the_texture_is_bent()
	{
		//įrodymas, kad ankstesnis testas tikrai pastebėtų klaidą
		int expected;
		int[] rows = BoundaryRows(false, out expected);

		Assert.True(rows.Max() - rows.Min() > 3 || Math.Abs(rows[2] - expected) > 3);
	}

	[Fact]
	public void Textured_triangle_partly_behind_the_camera_is_safe()
	{
		Matrix4x4 floor = VectorMath.Multiply(VectorMath.Multiply(VectorMath.RotationX(-MathF.PI / 2), VectorMath.Scaling(20, 1, 20)), VectorMath.Translation(0, -1, 0));
		Image img = Draw(Square(), floor, new Camera(Vector3.Zero, new Vector3(0, 0, -1)), Texture.Checkerboard(16, 2, Colors.Red, Colors.Green));

		for (int y = 0; y < 101; y++)
		{
			for (int x = 0; x < 101; x++)
			{
				Pixel p = img.GetPixel(x, y);
				Assert.True(p.Equals(Colors.Black) || p.Equals(Colors.Red) || p.Equals(Colors.Green));
			}
		}
		Assert.Equal(Colors.Black, img.GetPixel(50, 10));
		Assert.NotEqual(Colors.Black, img.GetPixel(50, 95));
	}

	[Fact]
	public void Model_without_texture_coordinates_is_rejected()
	{
		Model plain = new Model(new List<Vector3> { Vector3.Zero, Vector3.UnitX, Vector3.UnitY }, new List<int> { 0, 1, 2 });

		Assert.False(plain.HasTextureCoordinates());
		Assert.Throws<ArgumentException>(() => Draw(plain, Matrix4x4.Identity, Front, Texture.Checkerboard(2, 2, Colors.Red, Colors.Green)));
	}
}

public class TextureFileTests
{
	[Fact]
	public void Missing_file_gives_a_clear_error()
	{
		FileNotFoundException e = Assert.Throws<FileNotFoundException>(() => Texture.Load("no_such_texture.tga"));

		Assert.Contains("no_such_texture.tga", e.Message);
	}

	[Fact]
	public void Unknown_format_is_rejected()
	{
		WithFile(".bmp", new byte[] { 1, 2, 3 }, path => Assert.Throws<InvalidDataException>(() => Texture.Load(path)));
	}

	[Fact]
	public void Uncompressed_tga_from_the_bottom()
	{
		//pirma eilutė faile - APATINĖ. Pikseliai B, G, R
		byte[] pixels = { 255, 0, 0, 255, 255, 255,  0, 0, 255, 0, 255, 0 }; //apačia: mėlyna, balta; viršus: raudona, žalia
		WithFile(".tga", Tga(2, 2, 2, 24, 0, pixels), path => CheckCorners(Texture.Load(path)));
	}

	[Fact]
	public void Uncompressed_tga_from_the_top()
	{
		byte[] pixels = { 0, 0, 255, 0, 255, 0,  255, 0, 0, 255, 255, 255 }; //viršus pirmas
		WithFile(".tga", Tga(2, 2, 2, 24, 0x20, pixels), path => CheckCorners(Texture.Load(path)));
	}

	[Fact]
	public void Compressed_tga()
	{
		//0x81 - kartoti kitą pikselį 2 kartus; 0x01 - toliau 2 skirtingi pikseliai
		byte[] data = { 0x81, 255, 0, 0,  0x01, 0, 0, 255, 0, 255, 0 }; //apačia: 2 mėlyni; viršus: raudona, žalia
		WithFile(".tga", Tga(2, 2, 10, 24, 0, data), path =>
		{
			Texture t = Texture.Load(path);
			Assert.Equal(Colors.Blue, t.Sample(0, 0));
			Assert.Equal(Colors.Blue, t.Sample(0.9f, 0));
			Assert.Equal(Colors.Red, t.Sample(0, 0.9f));
			Assert.Equal(Colors.Green, t.Sample(0.9f, 0.9f));
		});
	}

	[Fact]
	public void Grey_and_alpha_tga()
	{
		WithFile(".tga", Tga(1, 1, 3, 8, 0, new byte[] { 77 }), path =>
			Assert.Equal(new Pixel(77, 77, 77, 255), Texture.Load(path).Sample(0, 0)));
		WithFile(".tga", Tga(1, 1, 2, 32, 0, new byte[] { 1, 2, 3, 4 }), path =>
			Assert.Equal(new Pixel(3, 2, 1, 4), Texture.Load(path).Sample(0, 0)));
	}

	[Theory]
	[InlineData(0, 2)]
	[InlineData(2, 0)]
	public void Tga_with_zero_size_is_rejected(int width, int height)
	{
		WithFile(".tga", Tga(width, height, 2, 24, 0, new byte[12]), path =>
		{
			InvalidDataException e = Assert.Throws<InvalidDataException>(() => Texture.Load(path));
			Assert.Contains("size", e.Message);
		});
	}

	[Fact]
	public void Broken_tga_files_are_rejected()
	{
		WithFile(".tga", new byte[10], path => Assert.Throws<InvalidDataException>(() => Texture.Load(path)));                     //per trumpa antraštė
		WithFile(".tga", Tga(2, 2, 2, 24, 0, new byte[11]), path => Assert.Throws<InvalidDataException>(() => Texture.Load(path))); //trūksta pikselių
		WithFile(".tga", Tga(2, 2, 1, 8, 0, new byte[4]), path => Assert.Throws<InvalidDataException>(() => Texture.Load(path)));   //paletė nepalaikoma
		WithFile(".tga", Tga(2, 2, 2, 16, 0, new byte[8]), path => Assert.Throws<InvalidDataException>(() => Texture.Load(path)));  //16 bitų nepalaikoma
		WithFile(".tga", Tga(1, 1, 10, 24, 0, new byte[] { 0x85, 1, 2, 3 }), path => Assert.Throws<InvalidDataException>(() => Texture.Load(path))); //RLE per daug pikselių
	}

	[Fact]
	public void Ppm_written_by_the_image_can_be_loaded()
	{
		Image img = new Image(2, 2);
		img.SetPixel(0, 0, Colors.Red);
		img.SetPixel(1, 0, Colors.Green);
		img.SetPixel(0, 1, Colors.Blue);
		img.SetPixel(1, 1, Colors.White);

		WithFile(".ppm", System.Text.Encoding.ASCII.GetBytes(ImageAssert.ToPpm(img)), path => CheckCorners(Texture.Load(path)));
	}

	[Theory]
	[InlineData("P6 2 2 255")]
	[InlineData("P3 0 2 255")]
	[InlineData("P3 2 2 255 1 2 3")]
	[InlineData("P3 1 1 255 1 2 300")]
	public void Broken_ppm_files_are_rejected(string text)
	{
		WithFile(".ppm", System.Text.Encoding.ASCII.GetBytes(text), path => Assert.Throws<InvalidDataException>(() => Texture.Load(path)));
	}

	private static void CheckCorners(Texture t)
	{
		Assert.Equal(2, t.Width());
		Assert.Equal(2, t.Height());
		Assert.Equal(Colors.Red, t.Sample(0, 0.9f));
		Assert.Equal(Colors.Green, t.Sample(0.9f, 0.9f));
		Assert.Equal(Colors.Blue, t.Sample(0, 0));
		Assert.Equal(Colors.White, t.Sample(0.9f, 0));
	}

	private static byte[] Tga(int width, int height, byte type, byte bits, byte descriptor, byte[] pixels)
	{
		byte[] header = new byte[18];
		header[2] = type;
		header[12] = (byte)(width & 0xFF);
		header[13] = (byte)(width >> 8);
		header[14] = (byte)(height & 0xFF);
		header[15] = (byte)(height >> 8);
		header[16] = bits;
		header[17] = descriptor;
		return header.Concat(pixels).ToArray();
	}

	private static void WithFile(string extension, byte[] content, Action<string> test)
	{
		string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + extension);
		try
		{
			File.WriteAllBytes(path, content);
			test(path);
		}
		finally
		{
			File.Delete(path);
		}
	}
}

public class ModelTextureTests
{
	[Fact]
	public void Texture_coordinates_are_loaded()
	{
		string path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, "v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0.1 0.2\nvt 0.3 0.4 0\nvt 0.5 0.6\nf 1/3 2/1 3/2\n");
			Model model = new Model(path);

			Assert.True(model.HasTextureCoordinates());
			Assert.Equal(new Vector2(0.5f, 0.6f), model.Uv(0, 0));
			Assert.Equal(new Vector2(0.1f, 0.2f), model.Uv(0, 1));
			Assert.Equal(new Vector2(0.3f, 0.4f), model.Uv(0, 2));
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public void Faces_without_texture_coordinates()
	{
		string path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1//1 2//1 3//1\n");
			Model model = new Model(path);

			Assert.False(model.HasTextureCoordinates());
			Assert.Throws<InvalidOperationException>(() => model.Uv(0, 0));
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Theory]
	[InlineData("vt 0.5")]
	[InlineData("vt 0.5 x")]
	[InlineData("f 1/4 2/1 3/1")]
	[InlineData("f 1/x 2/1 3/1")]
	public void Bad_texture_coordinates_give_an_error(string badLine)
	{
		string path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, "v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 0 1\n" + badLine + "\n");
			InvalidDataException e = Assert.Throws<InvalidDataException>(() => new Model(path));
			Assert.Contains("line 7", e.Message);
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public void Cube_has_texture_coordinates()
	{
		Assert.True(Model.Cube().HasTextureCoordinates());
	}
}
