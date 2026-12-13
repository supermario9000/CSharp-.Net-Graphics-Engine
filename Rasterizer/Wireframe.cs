using System.Numerics;

//3D objektų piešimas linijomis.
//Taško kelias: modelis -> pasaulis -> kamera -> projekcija -> dalyba iš w -> pikselis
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
		Matrix4x4 matrix = FullMatrix(img, world, camera);
		for (int i = 0; i < cubeEdges.Length; i += 2)
		{
			DrawLine3D(img, cubeCorners[cubeEdges[i]], cubeCorners[cubeEdges[i + 1]], matrix, color);
		}
	}

	public static void DrawModel(Image img, Model model, Matrix4x4 world, Camera camera, Pixel color)
	{
		Matrix4x4 matrix = FullMatrix(img, world, camera);
		for (int i = 0; i < model.NFaces(); i++)
		{
			DrawLine3D(img, model.Vert(i, 0), model.Vert(i, 1), matrix, color);
			DrawLine3D(img, model.Vert(i, 1), model.Vert(i, 2), matrix, color);
			DrawLine3D(img, model.Vert(i, 2), model.Vert(i, 0), matrix, color);
		}
	}

	//trys žingsniai sujungiami į vieną matricą, kad kiekvieną tašką reikėtų dauginti tik kartą
	private static Matrix4x4 FullMatrix(Image img, Matrix4x4 world, Camera camera)
	{
		Matrix4x4 worldAndView = VectorMath.Multiply(world, camera.View());
		return VectorMath.Multiply(worldAndView, camera.Projection(img.width, img.height));
	}

	private static void DrawLine3D(Image img, Vector3 start, Vector3 end, Matrix4x4 matrix, Pixel color)
	{
		Vector4 a = VectorMath.Transform(new Vector4(start, 1), matrix);
		Vector4 b = VectorMath.Transform(new Vector4(end, 1), matrix);

		//nukerpama PRIEŠ dalinant iš w: taškų už kameros w neigiamas, todėl padalinus jie atsirastų priekyje, apversti
		if (Clip(ref a, ref b))
		{
			(int ax, int ay) = ToScreen(a, img.width, img.height);
			(int bx, int by) = ToScreen(b, img.width, img.height);
			img.DrawLineBresenham(ax, ay, bx, by, color);
		}
	}

	//dalyba iš w ir pavertimas pikseliu. Padalinus x ir y yra nuo -1 iki 1
	public static (int x, int y) ToScreen(Vector4 point, int width, int height)
	{
		float x = point.X / point.W;
		float y = point.Y / point.W;
		int px = (int)MathF.Round((x + 1) / 2 * (width - 1));
		int py = (int)MathF.Round((1 - y) / 2 * (height - 1)); //apverčiama: 3D y didėja aukštyn, o nuotraukoje - žemyn
		return (px, py);
	}

	//nukerpa linijos dalis, kurių kamera nemato. Grąžina false, jei nematoma visa linija.
	//ref - kaip & per c++: metodas pakeičia pačius a ir b
	private static bool Clip(ref Vector4 a, ref Vector4 b)
	{
		for (int plane = 0; plane < 6; plane++)
		{
			float da = DistanceInside(a, plane);
			float db = DistanceInside(b, plane);

			if (da < 0 && db < 0)
			{
				return false; //abu galai už tos pačios ribos
			}
			if (da < 0)
			{
				a = Vector4.Lerp(a, b, da / (da - db)); //a perkeliamas ten, kur linija kerta ribą
			}
			else if (db < 0)
			{
				b = Vector4.Lerp(a, b, da / (da - db));
			}
		}
		return true;
	}

	//teigiamas - taškas matomas, neigiamas - už ribos.
	//matomi taškai: 0 <= z <= w, -w <= x <= w, -w <= y <= w
	private static float DistanceInside(Vector4 p, int plane)
	{
		switch (plane)
		{
			case 0: return p.Z;       //per arti arba už kameros
			case 1: return p.W - p.Z; //per toli
			case 2: return p.W + p.X; //kairė
			case 3: return p.W - p.X; //dešinė
			case 4: return p.W + p.Y; //apačia
			default: return p.W - p.Y; //viršus
		}
	}
}
