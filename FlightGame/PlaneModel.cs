using System.Numerics;

namespace FlightGame;

//lėktuvo išvaizda, sudėta iš ištemptų kubų: liemuo, sparnai, uodega, sraigtas.
//kiekviena dalis - tas pats kubas su savo matrica (mastelis + vieta lėktuvo koordinatėse). Nosis -z kryptimi
public class PlaneModel
{
	//matmenys metrais. Naudojami ir susidūrimams (Plane.HitsGround)
	public const float NoseLength = 4;     //nuo centro iki nosies
	public const float HalfWingspan = 5;   //nuo centro iki sparno galo
	public const float BellyHeight = 0.6f; //nuo centro iki pilvo

	private struct Part
	{
		public Matrix4x4 Local; //kubas (-1..1) -> dalis lėktuvo koordinatėse
		public Pixel Color;

		public Part(Vector3 halfSize, Vector3 center, Pixel color)
		{
			Local = Matrix4x4.CreateScale(halfSize) * Matrix4x4.CreateTranslation(center);
			Color = color;
		}
	}

	private static readonly Pixel Body = new Pixel(220, 70, 50, 255);
	private static readonly Pixel WingColor = new Pixel(235, 235, 225, 255);
	private static readonly Pixel Glass = new Pixel(60, 90, 120, 255);
	private static readonly Pixel Dark = new Pixel(40, 40, 45, 255);

	private readonly Model cube = Model.Cube();
	private readonly List<Part> parts = new List<Part>();
	//sraigtas atskirai, nes jis sukasi: jo matrica kas kadrą kitokia
	private static readonly Vector3 PropellerHalfSize = new Vector3(1.6f, 0.15f, 0.04f);
	private static readonly Vector3 PropellerCenter = new Vector3(0, 0, -NoseLength - 0.05f);

	public PlaneModel()
	{
		parts.Add(new Part(new Vector3(0.6f, 0.6f, 3.5f), new Vector3(0, 0, 0.3f), Body));             //liemuo
		parts.Add(new Part(new Vector3(0.45f, 0.35f, 0.8f), new Vector3(0, 0.75f, -1), Glass));        //kabina
		parts.Add(new Part(new Vector3(HalfWingspan, 0.12f, 1.1f), new Vector3(0, 0, -0.5f), WingColor)); //sparnai
		parts.Add(new Part(new Vector3(2, 0.08f, 0.6f), new Vector3(0, 0.2f, 3.3f), WingColor));      //horizontalus stabilizatorius
		parts.Add(new Part(new Vector3(0.08f, 1, 0.7f), new Vector3(0, 1.4f, 3.3f), Body));           //vertikalus stabilizatorius
		parts.Add(new Part(new Vector3(0.3f, 0.3f, 0.3f), new Vector3(0, 0, -NoseLength + 0.3f), Dark)); //nosies gaubtas
	}

	public int PartCount()
	{
		return parts.Count + 1;
	}

	public int TriangleCount()
	{
		return PartCount() * cube.NFaces();
	}

	//propellerAngle - sraigto pasisukimas radianais. Grąžina, kiek trikampių nupiešta
	public int Draw(Image img, DepthBuffer depth, Matrix4x4 planeWorld, Camera camera, DirectionalLight light, float propellerAngle)
	{
		int drawn = 0;
		foreach (Part part in parts)
		{
			//dalis -> lėktuvas -> pasaulis (eilutinių vektorių tvarka: iš kairės į dešinę)
			drawn += Solid.DrawModel(img, depth, cube, part.Local * planeWorld, camera, part.Color, light, cullBackFaces: true);
		}

		//sraigtas pirma pasukamas aplink savo ašį (lėktuvo z), tik tada nunešamas į vietą
		Matrix4x4 propeller = Matrix4x4.CreateScale(PropellerHalfSize) * Matrix4x4.CreateRotationZ(propellerAngle) * Matrix4x4.CreateTranslation(PropellerCenter);
		drawn += Solid.DrawModel(img, depth, cube, propeller * planeWorld, camera, Dark, light, cullBackFaces: true);
		return drawn;
	}
}
