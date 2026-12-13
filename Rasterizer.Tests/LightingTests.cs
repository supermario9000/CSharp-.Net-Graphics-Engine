using System.Numerics;

public class LightingTests
{
	[Fact]
	public void Normal_points_towards_the_viewer_of_a_counter_clockwise_triangle()
	{
		//žiūrint iš +z (x į dešinę, y aukštyn): (0,0) -> (1,0) -> (0,1) eina prieš laikrodžio rodyklę
		Vector3 a = Vector3.Zero;
		Vector3 b = Vector3.UnitX;
		Vector3 c = Vector3.UnitY;

		MathAssert.Near(Vector3.UnitZ, VectorMath.TriangleNormal(a, b, c));
		MathAssert.Near(-Vector3.UnitZ, VectorMath.TriangleNormal(a, c, b)); //atvirkščia tvarka - priešinga pusė
	}

	[Fact]
	public void Normal_has_length_one_for_any_triangle_size()
	{
		Vector3 normal = VectorMath.TriangleNormal(Vector3.Zero, new Vector3(50, 3, 0), new Vector3(7, 0, 20));

		MathAssert.Near(1, VectorMath.Length(normal));
	}

	[Fact]
	public void Face_towards_the_light_is_fully_bright()
	{
		DirectionalLight light = new DirectionalLight(Vector3.UnitY, 0.1f);

		MathAssert.Near(1, light.Brightness(Vector3.UnitY));
	}

	[Fact]
	public void Side_face_gets_only_ambient_light()
	{
		DirectionalLight light = new DirectionalLight(Vector3.UnitY, 0.1f);

		MathAssert.Near(0.1f, light.Brightness(Vector3.UnitX));
	}

	[Fact]
	public void Face_away_from_the_light_gets_no_negative_light()
	{
		DirectionalLight light = new DirectionalLight(Vector3.UnitY, 0.1f);

		MathAssert.Near(0.1f, light.Brightness(-Vector3.UnitY));
		MathAssert.Near(0.1f, light.Brightness(new Vector3(1, -1, 0)));
	}

	[Fact]
	public void Facing_the_light_is_brighter_than_facing_sideways()
	{
		DirectionalLight light = new DirectionalLight(new Vector3(0, 1, 1));

		Assert.True(light.Brightness(new Vector3(0, 1, 1)) > light.Brightness(Vector3.UnitY));
		Assert.True(light.Brightness(Vector3.UnitY) > light.Brightness(Vector3.UnitX));
	}

	[Fact]
	public void Vector_lengths_do_not_change_the_brightness()
	{
		DirectionalLight shortLight = new DirectionalLight(new Vector3(1, 2, 0));
		DirectionalLight longLight = new DirectionalLight(new Vector3(10, 20, 0));
		Vector3 normal = new Vector3(0, 1, 1);

		float expected = shortLight.Brightness(VectorMath.Normalize(normal));
		MathAssert.Near(expected, shortLight.Brightness(normal * 7));
		MathAssert.Near(expected, longLight.Brightness(normal));
	}

	[Fact]
	public void Turning_the_light_away_makes_the_face_darker()
	{
		//šviesa sukama nuo +y link +x: kampas su viršaus normale didėja, šviesumas mažėja pagal cos
		float previous = 2;
		for (int degrees = 0; degrees <= 90; degrees += 15)
		{
			float angle = degrees * MathF.PI / 180;
			DirectionalLight light = new DirectionalLight(new Vector3(MathF.Sin(angle), MathF.Cos(angle), 0), 0);
			float brightness = light.Brightness(Vector3.UnitY);

			MathAssert.Near(MathF.Cos(angle), brightness);
			Assert.True(brightness < previous);
			previous = brightness;
		}
	}

	[Fact]
	public void Shade_multiplies_the_color()
	{
		Pixel color = new Pixel(200, 100, 50, 77);

		Assert.Equal(color, DirectionalLight.Shade(color, 1));
		Assert.Equal(new Pixel(0, 0, 0, 77), DirectionalLight.Shade(color, 0)); //alpha nekinta
		Assert.Equal(new Pixel(100, 50, 25, 77), DirectionalLight.Shade(color, 0.5f));
	}

	[Fact]
	public void Bad_light_is_rejected()
	{
		Assert.Throws<ArgumentException>(() => new DirectionalLight(Vector3.Zero));
		Assert.Throws<ArgumentException>(() => new DirectionalLight(Vector3.UnitY, -0.1f));
		Assert.Throws<ArgumentException>(() => new DirectionalLight(Vector3.UnitY, 1.1f));
	}
}

public class CullingTests
{
	private static readonly Camera Corner = new Camera(new Vector3(4, 3, 5), Vector3.Zero);

	[Fact]
	public void Front_facing_triangles_are_drawn_and_back_facing_are_skipped()
	{
		Image img = ImageAssert.NewImage(101, 101);
		int drawn = Solid.DrawModel(img, new DepthBuffer(101, 101), Model.Cube(), Matrix4x4.Identity, Corner, Colors.Red, null, cullBackFaces: true);

		Assert.Equal(6, drawn); //3 matomos sienos po 2 trikampius
		Assert.Equal(Colors.Red, img.GetPixel(50, 50));
	}

	[Fact]
	public void Culling_can_be_disabled()
	{
		int drawn = Solid.DrawModel(ImageAssert.NewImage(101, 101), new DepthBuffer(101, 101), Model.Cube(), Matrix4x4.Identity, Corner, Colors.Red);

		Assert.Equal(12, drawn);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(0.8f)]
	[InlineData(2.1f)]
	[InlineData(3.7f)]
	public void Culling_does_not_change_a_closed_object(float angle)
	{
		Matrix4x4 world = VectorMath.Multiply(VectorMath.RotationX(angle), VectorMath.RotationY(angle * 1.3f));
		Pixel[] colors = { Colors.Red, Colors.Green, Colors.Blue, Colors.White };

		Image culled = ImageAssert.NewImage(101, 101);
		Image all = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(culled, new DepthBuffer(101, 101), Model.Cube(), world, Corner, colors, null, cullBackFaces: true);
		Solid.DrawModel(all, new DepthBuffer(101, 101), Model.Cube(), world, Corner, colors, null, cullBackFaces: false);

		//skirtis gali tik kontūro pikseliai, kur be atmetimo kartais laimi nematoma siena (žr. 13.3 eksperimentą)
		Assert.True(CountDifferent(culled, all) <= 2);
	}

	[Fact]
	public void Reversed_winding_shows_the_inside_of_the_cube()
	{
		//viršūnės pagal laikrodžio rodyklę: atmetamos priekinės sienos, todėl matomos 3 galinės (iš vidaus)
		Model cube = Model.Cube();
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

		int drawn = Solid.DrawModel(ImageAssert.NewImage(101, 101), new DepthBuffer(101, 101), new Model(corners, faces), Matrix4x4.Identity, Corner, Colors.Red, null, cullBackFaces: true);

		Assert.Equal(6, drawn);
		for (int i = 0; i < 12; i++)
		{
			Vector3 a = corners[i * 3];
			Vector3 normal = VectorMath.TriangleNormal(a, corners[i * 3 + 1], corners[i * 3 + 2]);
			Assert.True(VectorMath.Dot(normal, a) < 0); //normalės rodo į vidų
		}
	}

	[Fact]
	public void Camera_inside_a_culled_cube_sees_nothing()
	{
		Image img = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(img, new DepthBuffer(101, 101), Model.Cube(), Matrix4x4.Identity, new Camera(Vector3.Zero, -Vector3.UnitZ), Colors.Red, null, cullBackFaces: true);

		ImageAssert.Equal(ImageAssert.NewImage(101, 101), img);
	}

	[Fact]
	public void Single_sheet_disappears_from_behind_only_with_culling()
	{
		Model sheet = new Model(new List<Vector3> { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(0, 1, 0) }, new List<int> { 0, 1, 2 });
		Camera front = new Camera(new Vector3(0, 0, 3), Vector3.Zero);
		Camera behind = new Camera(new Vector3(0, 0, -3), Vector3.Zero);

		Assert.Equal(1, Solid.DrawModel(ImageAssert.NewImage(51, 51), new DepthBuffer(51, 51), sheet, Matrix4x4.Identity, front, Colors.Red, null, true));
		Assert.Equal(0, Solid.DrawModel(ImageAssert.NewImage(51, 51), new DepthBuffer(51, 51), sheet, Matrix4x4.Identity, behind, Colors.Red, null, true));
		Assert.Equal(1, Solid.DrawModel(ImageAssert.NewImage(51, 51), new DepthBuffer(51, 51), sheet, Matrix4x4.Identity, behind, Colors.Red, null, false));
	}

	[Fact]
	public void Lit_cube_side_facing_the_light_is_brightest()
	{
		//šviesa iš viršaus: viršus pilnai šviesus, šonai gauna tik aplinkos šviesą
		Image img = ImageAssert.NewImage(101, 101);
		Solid.DrawModel(img, new DepthBuffer(101, 101), Model.Cube(), Matrix4x4.Identity, Corner, Colors.White, new DirectionalLight(Vector3.UnitY, 0.2f), true);

		Assert.Equal(Colors.White, img.GetPixel(47, 38));              //viršus
		Assert.Equal(new Pixel(51, 51, 51, 255), img.GetPixel(47, 60)); //priekis: 255 * 0.2
	}

	[Fact]
	public void Light_uses_world_coordinates()
	{
		//pasukus kubą 90 laipsnių, į šviesą atsuka kita siena, bet šviesumo vaizdas lieka toks pat
		Image still = ImageAssert.NewImage(101, 101);
		Image turned = ImageAssert.NewImage(101, 101);
		DirectionalLight light = new DirectionalLight(new Vector3(1, 2, 3));
		Solid.DrawModel(still, new DepthBuffer(101, 101), Model.Cube(), Matrix4x4.Identity, Corner, Colors.White, light, true);
		Solid.DrawModel(turned, new DepthBuffer(101, 101), Model.Cube(), VectorMath.RotationY(MathF.PI / 2), Corner, Colors.White, light, true);

		ImageAssert.Equal(still, turned);
	}

	private static int CountDifferent(Image a, Image b)
	{
		int count = 0;
		for (int y = 0; y < a.height; y++)
		{
			for (int x = 0; x < a.width; x++)
			{
				if (!a.GetPixel(x, y).Equals(b.GetPixel(x, y)))
				{
					count++;
				}
			}
		}
		return count;
	}
}
