using System.Numerics;

//3D objektų piešimas linijomis. Bendri žingsniai (matrica, nukirpimas, pikseliai) - Projection klasėje
public static class Wireframe
{
	//kubas nuo -1 iki 1
	private static readonly Vector3[] cubeCorners =
	{
		new Vector3(-1, -1, -1), //0
		new Vector3( 1, -1, -1), //1
		new Vector3( 1,  1, -1), //2
		new Vector3(-1,  1, -1), //3
		new Vector3(-1, -1,  1), //4
		new Vector3( 1, -1,  1), //5
		new Vector3( 1,  1,  1), //6
		new Vector3(-1,  1,  1)  //7
	};

	//kas du skaičiai - viena briauna (kampų numeriai)
	private static readonly int[] cubeEdges =
	{
		0, 1,  1, 2,  2, 3,  3, 0, //galinė siena
		4, 5,  5, 6,  6, 7,  7, 4, //priekinė siena
		0, 4,  1, 5,  2, 6,  3, 7  //jungiančios briaunos
	};

	//world - kur kubas stovi pasaulyje (pastūmimas, pasukimas, dydis)
	public static void DrawCube(Image img, Matrix4x4 world, Camera camera, Pixel color)
	{
		Matrix4x4 matrix = Projection.FullMatrix(img.width, img.height, world, camera);
		for (int i = 0; i < cubeEdges.Length; i += 2)
		{
			DrawLine3D(img, cubeCorners[cubeEdges[i]], cubeCorners[cubeEdges[i + 1]], matrix, color);
		}
	}

	public static void DrawModel(Image img, Model model, Matrix4x4 world, Camera camera, Pixel color)
	{
		Matrix4x4 matrix = Projection.FullMatrix(img.width, img.height, world, camera);
		for (int i = 0; i < model.NFaces(); i++)
		{
			DrawLine3D(img, model.Vert(i, 0), model.Vert(i, 1), matrix, color);
			DrawLine3D(img, model.Vert(i, 1), model.Vert(i, 2), matrix, color);
			DrawLine3D(img, model.Vert(i, 2), model.Vert(i, 0), matrix, color);
		}
	}

	private static void DrawLine3D(Image img, Vector3 start, Vector3 end, Matrix4x4 matrix, Pixel color)
	{
		Vector4 a = VectorMath.Transform(new Vector4(start, 1), matrix);
		Vector4 b = VectorMath.Transform(new Vector4(end, 1), matrix);

		if (Projection.ClipLine(ref a, ref b))
		{
			(int ax, int ay) = Projection.ToScreen(a, img.width, img.height);
			(int bx, int by) = Projection.ToScreen(b, img.width, img.height);
			img.DrawLineBresenham(ax, ay, bx, by, color);
		}
	}
}
