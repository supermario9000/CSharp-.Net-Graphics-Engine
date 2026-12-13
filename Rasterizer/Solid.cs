using System.Numerics;

//3D modelių piešimas užpildytais trikampiais. Artimesni paviršiai uždengia tolimesnius (depth buffer)
public static class Solid
{
	//colors - po spalvą kiekvienam trikampiui. Jei spalvų mažiau negu trikampių, jos kartojasi iš eilės.
	//light - jei null, spalvos piešiamos tokios, kokios yra.
	//cullBackFaces - ar praleisti nuo kameros nusisukusius trikampius. Tinka tik uždariems objektams (kubas, modelis),
	//nes nusisukusius trikampius visada uždengia priekiniai. Plokščiam lapui jį reikia išjungti, kitaip iš galo jis dingsta.
	//texture - jei ne null, spalvos imamos iš jos, o colors nenaudojamos. Modelis turi turėti tekstūros koordinates.
	//perspectiveCorrect - false tik palyginimui: tekstūra tada interpoliuojama tiesiog per ekraną ir iškreipiama
	//grąžina, kiek trikampių buvo piešta (neatmesta)
	public static int DrawModel(Image img, DepthBuffer depth, Model model, Matrix4x4 world, Camera camera, Pixel[] colors,
		DirectionalLight? light = null, bool cullBackFaces = false, Texture? texture = null, bool perspectiveCorrect = true)
	{
		if (colors.Length == 0)
		{
			throw new ArgumentException("At least one color is needed");
		}
		if (texture != null && !model.HasTextureCoordinates())
		{
			throw new ArgumentException("The model has no texture coordinates");
		}

		//modelis -> pasaulis daroma atskirai, nes normalės, šviesa ir kameros vieta yra pasaulio koordinatėse
		Matrix4x4 viewAndProjection = Projection.FullMatrix(img.width, img.height, Matrix4x4.Identity, camera);
		int drawn = 0;
		for (int i = 0; i < model.NFaces(); i++)
		{
			Vector3 a = VectorMath.TransformPoint(model.Vert(i, 0), world);
			Vector3 b = VectorMath.TransformPoint(model.Vert(i, 1), world);
			Vector3 c = VectorMath.TransformPoint(model.Vert(i, 2), world);
			Vector3 normal = VectorMath.TriangleNormal(a, b, c);

			if (cullBackFaces && !FacesCamera(a, normal, camera.Position))
			{
				continue;
			}

			float brightness = 1;
			if (light != null)
			{
				brightness = light.Brightness(normal);
			}

			List<ClipVertex> triangle = new List<ClipVertex>();
			for (int j = 0; j < 3; j++)
			{
				Vector3 corner = VectorMath.TransformPoint(model.Vert(i, j), world);
				Vector2 uv = Vector2.Zero;
				if (texture != null)
				{
					uv = model.Uv(i, j);
				}
				triangle.Add(new ClipVertex(VectorMath.Transform(new Vector4(corner, 1), viewAndProjection), uv));
			}

			DrawTriangle(img, depth, triangle, colors[i % colors.Length], texture, brightness, perspectiveCorrect);
			drawn++;
		}
		return drawn;
	}

	public static int DrawModel(Image img, DepthBuffer depth, Model model, Matrix4x4 world, Camera camera, Pixel color,
		DirectionalLight? light = null, bool cullBackFaces = false, Texture? texture = null, bool perspectiveCorrect = true)
	{
		return DrawModel(img, depth, model, world, camera, new Pixel[] { color }, light, cullBackFaces, texture, perspectiveCorrect);
	}

	//trikampis atsuktas į kamerą, jei normalė rodo į tą pačią pusę kaip kryptis iš trikampio į kamerą.
	//tai tas pats, kas tikrinti, ar ekrane viršūnės eina prieš laikrodžio rodyklę
	public static bool FacesCamera(Vector3 pointOnTriangle, Vector3 normal, Vector3 cameraPosition)
	{
		return VectorMath.Dot(normal, cameraPosition - pointOnTriangle) > 0;
	}

	private static void DrawTriangle(Image img, DepthBuffer depth, List<ClipVertex> triangle, Pixel color, Texture? texture, float brightness, bool perspectiveCorrect)
	{
		List<ClipVertex> polygon = Projection.ClipPolygon(triangle);

		//nukirptas daugiakampis vėl suskaldomas į trikampius "vėduokle" iš pirmos viršūnės: (0,1,2), (0,2,3), ...
		for (int i = 1; i + 1 < polygon.Count; i++)
		{
			ScreenVertex a = ToScreen(polygon[0], img);
			ScreenVertex b = ToScreen(polygon[i], img);
			ScreenVertex c = ToScreen(polygon[i + 1], img);
			img.FillTriangle(a, b, c, color, texture, brightness, perspectiveCorrect, depth);
		}
	}

	private static ScreenVertex ToScreen(ClipVertex v, Image img)
	{
		(float x, float y) = Projection.ToScreenExact(v.Position, img.width, img.height);
		return new ScreenVertex(x, y, Projection.Depth(v.Position), 1 / v.Position.W, v.Uv.X, v.Uv.Y);
	}
}
