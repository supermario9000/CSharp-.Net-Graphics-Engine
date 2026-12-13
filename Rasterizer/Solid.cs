using System.Numerics;

//3D modelių piešimas užpildytais trikampiais. Artimesni paviršiai uždengia tolimesnius (depth buffer)
public static class Solid
{
	//colors - po spalvą kiekvienam trikampiui. Jei spalvų mažiau negu trikampių, jos kartojasi iš eilės.
	//light - jei null, spalvos piešiamos tokios, kokios yra.
	//cullBackFaces - ar praleisti nuo kameros nusisukusius trikampius. Tinka tik uždariems objektams (kubas, modelis),
	//nes nusisukusius trikampius visada uždengia priekiniai. Plokščiam lapui jį reikia išjungti, kitaip iš galo jis dingsta.
	//grąžina, kiek trikampių buvo piešta (neatmesta)
	public static int DrawModel(Image img, DepthBuffer depth, Model model, Matrix4x4 world, Camera camera, Pixel[] colors,
		DirectionalLight? light = null, bool cullBackFaces = false)
	{
		if (colors.Length == 0)
		{
			throw new ArgumentException("At least one color is needed");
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

			Pixel color = colors[i % colors.Length];
			if (light != null)
			{
				color = DirectionalLight.Shade(color, light.Brightness(normal));
			}
			DrawTriangle(img, depth, a, b, c, viewAndProjection, color);
			drawn++;
		}
		return drawn;
	}

	public static int DrawModel(Image img, DepthBuffer depth, Model model, Matrix4x4 world, Camera camera, Pixel color,
		DirectionalLight? light = null, bool cullBackFaces = false)
	{
		return DrawModel(img, depth, model, world, camera, new Pixel[] { color }, light, cullBackFaces);
	}

	//trikampis atsuktas į kamerą, jei normalė rodo į tą pačią pusę kaip kryptis iš trikampio į kamerą.
	//tai tas pats, kas tikrinti, ar ekrane viršūnės eina prieš laikrodžio rodyklę
	public static bool FacesCamera(Vector3 pointOnTriangle, Vector3 normal, Vector3 cameraPosition)
	{
		return VectorMath.Dot(normal, cameraPosition - pointOnTriangle) > 0;
	}

	private static void DrawTriangle(Image img, DepthBuffer depth, Vector3 a, Vector3 b, Vector3 c, Matrix4x4 matrix, Pixel color)
	{
		List<Vector4> triangle = new List<Vector4>();
		triangle.Add(VectorMath.Transform(new Vector4(a, 1), matrix));
		triangle.Add(VectorMath.Transform(new Vector4(b, 1), matrix));
		triangle.Add(VectorMath.Transform(new Vector4(c, 1), matrix));

		List<Vector4> polygon = Projection.ClipPolygon(triangle);

		//nukirptas daugiakampis vėl suskaldomas į trikampius "vėduokle" iš pirmos viršūnės: (0,1,2), (0,2,3), ...
		for (int i = 1; i + 1 < polygon.Count; i++)
		{
			FillProjected(img, depth, polygon[0], polygon[i], polygon[i + 1], color);
		}
	}

	private static void FillProjected(Image img, DepthBuffer depth, Vector4 a, Vector4 b, Vector4 c, Pixel color)
	{
		(float ax, float ay) = Projection.ToScreenExact(a, img.width, img.height);
		(float bx, float by) = Projection.ToScreenExact(b, img.width, img.height);
		(float cx, float cy) = Projection.ToScreenExact(c, img.width, img.height);
		img.FillTriangle(ax, ay, Projection.Depth(a), bx, by, Projection.Depth(b), cx, cy, Projection.Depth(c), color, depth);
	}
}
