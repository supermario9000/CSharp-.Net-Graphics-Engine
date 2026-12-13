using System.Numerics;

//3D modelių piešimas užpildytais trikampiais. Artimesni paviršiai uždengia tolimesnius (depth buffer)
public static class Solid
{
	//colors - po spalvą kiekvienam trikampiui. Jei spalvų mažiau negu trikampių, jos kartojasi iš eilės
	public static void DrawModel(Image img, DepthBuffer depth, Model model, Matrix4x4 world, Camera camera, Pixel[] colors)
	{
		if (colors.Length == 0)
		{
			throw new ArgumentException("At least one color is needed");
		}

		Matrix4x4 matrix = Projection.FullMatrix(img.width, img.height, world, camera);
		for (int i = 0; i < model.NFaces(); i++)
		{
			DrawTriangle(img, depth, model.Vert(i, 0), model.Vert(i, 1), model.Vert(i, 2), matrix, colors[i % colors.Length]);
		}
	}

	public static void DrawModel(Image img, DepthBuffer depth, Model model, Matrix4x4 world, Camera camera, Pixel color)
	{
		DrawModel(img, depth, model, world, camera, new Pixel[] { color });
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
