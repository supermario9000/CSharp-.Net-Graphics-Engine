using System.Numerics;

namespace FlightGame;

//viskas, kas yra pasaulyje: sala, jūra aplink ją ir šviesa (saulė). Vėliau čia atsiras žiedai ir lėktuvas
public class World
{
	public const float SeaSizeMultiplier = 10; //jūra tiek kartų didesnė už salą - iki horizonto

	public readonly Terrain Terrain;
	public readonly DirectionalLight Sun;
	private readonly Model sea;

	public World(int seed)
	{
		Terrain = new Terrain(seed);
		//saulė iš šono ir aukštai: šlaitai į saulę šviesūs, nuo jos - tamsesni, todėl matosi reljefo forma
		Sun = new DirectionalLight(new Vector3(0.5f, 0.8f, 0.3f), 0.35f);
		sea = Sea(Terrain.Size() * SeaSizeMultiplier, Terrain.SeaLevel - 0.5f);
	}

	//grąžina, kiek trikampių nupiešta
	public int Draw(Image img, DepthBuffer depth, Camera camera)
	{
		//jūra truputį žemiau salos vandens, kad salos trikampiai visada laimėtų gylio patikrinimą.
		//net jei toli (kur gylio tikslumas mažas) kartais laimėtų jūra - spalva ta pati, skirtumo nesimato
		int drawn = Solid.DrawModel(img, depth, sea, Matrix4x4.Identity, camera, Terrain.Water, Sun, cullBackFaces: true);
		drawn += Solid.DrawModel(img, depth, Terrain.Mesh(), Matrix4x4.Identity, camera, Terrain.Colors(), Sun, cullBackFaces: true);
		return drawn;
	}

	//vienas didelis kvadratas iš 2 trikampių aukštyje y, normalės į viršų.
	//milžiniški trikampiai - ne problema: ką kamera mato tik iš dalies, nukerpa ClipPolygon
	public static Model Sea(float size, float y)
	{
		float half = size / 2;
		List<Vector3> corners = new List<Vector3>
		{
			new Vector3(-half, y, -half),
			new Vector3(half, y, -half),
			new Vector3(half, y, half),
			new Vector3(-half, y, half)
		};
		return new Model(corners, new List<int> { 0, 3, 2, 0, 2, 1 });
	}
}
