using System.Numerics;

namespace FlightGame;

//žaidimas be lango: būsena, logikos žingsnis (Update) ir kadro piešimas (Render) į branduolio Image.
//ši klasė nežino nieko apie WinForms - ją galima testuoti ar paleisti su kitu langu (pvz., SDL)
public class Game
{
	//piešiama mažesne raiška, o langas paveikslėlį padidina. Programinis piešimas vyksta procesoriuje,
	//todėl kiekvienas pikselis kainuoja: 480x270 yra 4 kartus mažiau darbo nei 960x540
	public const int Width = 480;
	public const int Height = 270;
	public const double StepSeconds = 1.0 / 60; //logikos žingsnis: 60 kartų per sekundę

	public static readonly Pixel Sky = new Pixel(135, 190, 235, 255);

	private readonly Image frame;
	private readonly DepthBuffer depth;
	private readonly TestScene scene;
	private readonly FlyCamera camera;

	private bool paused;
	private float time;       //žaidimo laikas sekundėmis. Per pauzę nedidėja
	private int trianglesDrawn;

	public Game()
	{
		frame = new Image(Width, Height);
		depth = new DepthBuffer(Width, Height);
		scene = new TestScene();
		camera = new FlyCamera(new Vector3(0, 8, 45), 0, -0.15f);
	}

	//vienas logikos žingsnis, dt sekundžių
	public void Update(float dt, Input input)
	{
		if (input.WasPressed(GameKey.Pause))
		{
			paused = !paused;
		}
		if (paused)
		{
			return;
		}
		time += dt;
		camera.Update(dt, input);
	}

	//nupiešia dabartinę būseną į Frame()
	public void Render()
	{
		frame.Clear(Sky);
		depth.Clear();
		trianglesDrawn = scene.Draw(frame, depth, camera.ToCamera(), time);
	}

	public Image Frame()
	{
		return frame;
	}

	public bool IsPaused()
	{
		return paused;
	}

	//pvz., langas prarado fokusą - žaidimas sustabdomas, kad lėktuvas nenukristų, kol žaidėjas kitur
	public void Pause()
	{
		paused = true;
	}

	public float Time()
	{
		return time;
	}

	public int TrianglesDrawn()
	{
		return trianglesDrawn;
	}

	public FlyCamera Camera()
	{
		return camera;
	}
}
