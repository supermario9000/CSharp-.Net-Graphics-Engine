using System.Numerics;

public class WireframeTests
{
	[Fact]
	public void Screen_coordinates_map_to_the_right_pixels()
	{
		Assert.Equal((0, 0), Projection.ToScreen(new Vector4(-1, 1, 0, 1), 101, 51));     //viršus, kairė
		Assert.Equal((100, 50), Projection.ToScreen(new Vector4(1, -1, 0, 1), 101, 51));  //apačia, dešinė
		Assert.Equal((50, 25), Projection.ToScreen(new Vector4(0, 0, 0, 1), 101, 51));    //centras
		Assert.Equal((75, 25), Projection.ToScreen(new Vector4(2, 0, 0, 4), 101, 51));    //dalinama iš w
	}

	[Fact]
	public void Cube_from_the_front_is_two_squares_of_the_right_size()
	{
		//kampas 90, todėl ekrano kraštas matomas ten, kur x = atstumas. Kamera 4 vienetai nuo centro:
		//priekinė siena už 3 vienetų -> 50 * 1/3 = 17 pikselių nuo centro, galinė už 5 -> 10 pikselių
		Image img = Draw(new Camera(new Vector3(0, 0, 4), Vector3.Zero, 90));

		Assert.Equal((33, 33, 67, 67), Bounds(img));
		Assert.Equal(Colors.Red, img.GetPixel(33, 50)); //priekinė siena
		Assert.Equal(Colors.Red, img.GetPixel(40, 50)); //galinė siena
		Assert.Equal(Colors.Black, img.GetPixel(50, 50));
	}

	[Theory]
	[InlineData(0, 0, 6)]
	[InlineData(0, 0, -6)]
	[InlineData(6, 0, 0)]
	[InlineData(0, 6, 0)] //tiesiai iš viršaus
	[InlineData(0, -6, 0)]
	public void Cube_stays_centered_from_every_side(float x, float y, float z)
	{
		(int left, int top, int right, int bottom) = Bounds(Draw(new Camera(new Vector3(x, y, z), Vector3.Zero)));

		Assert.Equal(100, left + right);
		Assert.Equal(100, top + bottom);
	}

	[Fact]
	public void Cube_is_drawn_from_a_corner()
	{
		(int left, int top, int right, int bottom) = Bounds(Draw(new Camera(new Vector3(4, 3, 5), Vector3.Zero)));

		Assert.InRange(left, 1, 49);
		Assert.InRange(top, 1, 49);
		Assert.InRange(right, 51, 99);
		Assert.InRange(bottom, 51, 99);
	}

	[Fact]
	public void Farther_camera_makes_the_cube_smaller()
	{
		int near = Width(Draw(new Camera(new Vector3(0, 0, 4), Vector3.Zero)));
		int far = Width(Draw(new Camera(new Vector3(0, 0, 8), Vector3.Zero)));

		Assert.True(far < near);
	}

	[Fact]
	public void Wider_field_of_view_makes_the_cube_smaller()
	{
		int narrow = Width(Draw(new Camera(new Vector3(0, 0, 5), Vector3.Zero, 40)));
		int wide = Width(Draw(new Camera(new Vector3(0, 0, 5), Vector3.Zero, 90)));

		Assert.True(wide < narrow);
	}

	[Fact]
	public void Moving_the_camera_right_moves_the_cube_left()
	{
		var before = Bounds(Draw(new Camera(new Vector3(0, 0, 6), new Vector3(0, 0, 0))));
		var after = Bounds(Draw(new Camera(new Vector3(1, 0, 6), new Vector3(1, 0, 0))));

		Assert.True(after.left < before.left);
		Assert.True(after.right < before.right);
	}

	[Fact]
	public void Moving_the_camera_up_moves_the_cube_down()
	{
		var before = Bounds(Draw(new Camera(new Vector3(0, 0, 6), new Vector3(0, 0, 0))));
		var after = Bounds(Draw(new Camera(new Vector3(0, 1, 6), new Vector3(0, 1, 0))));

		Assert.True(after.top > before.top);
		Assert.True(after.bottom > before.bottom);
	}

	[Fact]
	public void World_matrix_moves_the_cube()
	{
		Image img = ImageAssert.NewImage(101, 101);
		Wireframe.DrawCube(img, VectorMath.Translation(2, 0, 0), new Camera(new Vector3(0, 0, 8), Vector3.Zero), Colors.Red);

		Assert.True(Bounds(img).left > 50);
	}

	[Fact]
	public void Cube_keeps_its_shape_in_a_wide_image()
	{
		Image img = ImageAssert.NewImage(201, 101);
		Wireframe.DrawCube(img, Matrix4x4.Identity, new Camera(new Vector3(0, 0, 4), Vector3.Zero, 90), Colors.Red);
		(int left, int top, int right, int bottom) = Bounds(img);

		Assert.InRange((right - left) - (bottom - top), -1, 1);
	}

	[Fact]
	public void Cube_behind_the_camera_is_not_drawn()
	{
		ImageAssert.Equal(ImageAssert.NewImage(101, 101), Draw(new Camera(new Vector3(0, 0, 5), new Vector3(0, 0, 10))));
	}

	[Fact]
	public void Line_is_cut_where_it_goes_behind_the_camera()
	{
		//kamera kubo viduje žiūri į priekį: matoma tolima siena ir prie kameros artėjančios briaunos.
		//nenukirpus, galinė siena atsirastų apversta per vidurį
		Image img = Draw(new Camera(Vector3.Zero, new Vector3(0, 0, -1), 120));

		//siena už 1 vieneto, kampas 120: 50 / tan(60) = 29 pikseliai nuo centro
		Assert.Equal(Colors.Red, img.GetPixel(50 - 29, 50));
		Assert.Equal(Colors.Red, img.GetPixel(50 + 29, 50));
		Assert.Equal(Colors.Red, img.GetPixel(0, 0)); //briauna nueina į patį nuotraukos kampą
		Assert.Equal(Colors.Black, img.GetPixel(50, 50));
	}

	[Theory]
	[InlineData(1, 1, 1)] //pačiame kampe
	[InlineData(1, 0, 0)] //ant sienos
	[InlineData(1, 0, 1)] //ant briaunos
	[InlineData(0.99f, 0.99f, 5)]
	[InlineData(1.0001f, 1, 1)]
	public void Extreme_camera_positions_do_not_crash(float x, float y, float z)
	{
		Draw(new Camera(new Vector3(x, y, z), new Vector3(0, 0.1f, -2), 170));
	}

	[Fact]
	public void Bad_camera_is_rejected()
	{
		Assert.Throws<ArgumentException>(() => new Camera(Vector3.One, Vector3.One));
		Assert.Throws<ArgumentException>(() => new Camera(Vector3.One, Vector3.Zero, 0));
		Assert.Throws<ArgumentException>(() => new Camera(Vector3.One, Vector3.Zero, 180));
	}

	private static Image Draw(Camera camera)
	{
		Image img = ImageAssert.NewImage(101, 101);
		Wireframe.DrawCube(img, Matrix4x4.Identity, camera, Colors.Red);
		return img;
	}

	private static int Width(Image img)
	{
		var bounds = Bounds(img);
		return bounds.right - bounds.left;
	}

	//mažiausias stačiakampis, į kurį telpa visi nupiešti pikseliai
	private static (int left, int top, int right, int bottom) Bounds(Image img)
	{
		int left = img.width;
		int top = img.height;
		int right = -1;
		int bottom = -1;
		for (int y = 0; y < img.height; y++)
		{
			for (int x = 0; x < img.width; x++)
			{
				if (img.GetPixel(x, y).Equals(Colors.Red))
				{
					left = Math.Min(left, x);
					right = Math.Max(right, x);
					top = Math.Min(top, y);
					bottom = Math.Max(bottom, y);
				}
			}
		}
		Assert.True(right >= 0, "Nothing was drawn");
		return (left, top, right, bottom);
	}
}
