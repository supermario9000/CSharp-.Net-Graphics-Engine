using System.Numerics;

//bendri žingsniai, reikalingi ir linijoms (Wireframe), ir užpildytiems trikampiams (Solid).
//Taško kelias: modelis -> pasaulis -> kamera -> projekcija -> nukirpimas -> dalyba iš w -> pikselis
public static class Projection
{
	//trys žingsniai sujungiami į vieną matricą, kad kiekvieną tašką reikėtų dauginti tik kartą
	public static Matrix4x4 FullMatrix(int width, int height, Matrix4x4 world, Camera camera)
	{
		Matrix4x4 worldAndView = VectorMath.Multiply(world, camera.View());
		return VectorMath.Multiply(worldAndView, camera.Projection(width, height));
	}

	//dalyba iš w ir pavertimas pikseliu. Padalinus x ir y yra nuo -1 iki 1
	public static (int x, int y) ToScreen(Vector4 point, int width, int height)
	{
		(float x, float y) = ToScreenExact(point, width, height);
		return ((int)MathF.Round(x), (int)MathF.Round(y));
	}

	//tas pats, bet nesuapvalinta (pvz. 37.42) - užpildytiems trikampiams.
	//-1 tampa -0.5, o 1 tampa width - 0.5: tai kraštinių pikselių IŠORINIAI kraštai, ne centrai.
	//todėl visų pikselių centrai yra matomoje srityje, net jei nukirpimas dėl float paklaidos truputį pasislenka
	public static (float x, float y) ToScreenExact(Vector4 point, int width, int height)
	{
		float x = point.X / point.W;
		float y = point.Y / point.W;
		float px = (x + 1) / 2 * width - 0.5f;
		float py = (1 - y) / 2 * height - 0.5f; //apverčiama: 3D y didėja aukštyn, o nuotraukoje - žemyn
		return (px, py);
	}

	//gylis: padalinus iš w, matomi taškai turi 0 (prie Near) iki 1 (prie Far).
	//jį galima tiesiog interpoliuoti per ekraną tais pačiais svoriais kaip spalvas
	public static float Depth(Vector4 point)
	{
		return point.Z / point.W;
	}

	//nukerpa linijos dalis, kurių kamera nemato. Grąžina false, jei nematoma visa linija.
	//nukerpama PRIEŠ dalinant iš w: taškų už kameros w neigiamas, todėl padalinus jie atsirastų priekyje, apversti
	//ref - kaip & per c++: metodas pakeičia pačius a ir b
	public static bool ClipLine(ref Vector4 a, ref Vector4 b)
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

	//nukerpa daugiakampį (pradžioje - trikampį) po vieną ribą (Sutherland-Hodgman algoritmas).
	//nukirpus trikampio kampą, lieka keturkampis, todėl rezultatas gali turėti 0 - 9 viršūnes
	public static List<Vector4> ClipPolygon(List<Vector4> polygon)
	{
		for (int plane = 0; plane < 6; plane++)
		{
			List<Vector4> result = new List<Vector4>();
			for (int i = 0; i < polygon.Count; i++)
			{
				Vector4 current = polygon[i];
				Vector4 next = polygon[(i + 1) % polygon.Count]; //paskutinė kraštinė grįžta į pirmą viršūnę
				float dc = DistanceInside(current, plane);
				float dn = DistanceInside(next, plane);

				if (dc >= 0)
				{
					result.Add(current); //matoma viršūnė lieka
				}
				if ((dc >= 0) != (dn >= 0))
				{
					result.Add(Vector4.Lerp(current, next, dc / (dc - dn))); //kraštinė kerta ribą - ten nauja viršūnė
				}
			}

			polygon = result;
			if (polygon.Count == 0)
			{
				break; //viskas nukirpta
			}
		}
		return polygon;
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
