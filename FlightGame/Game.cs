using System.Numerics;

namespace FlightGame;

public enum GameState
{
	Flying,
	Crashed
}

//žaidimas be lango: būsena, logikos žingsnis (Update) ir kadro piešimas (Render) į branduolio Image.
//ši klasė nežino nieko apie WinForms - ją galima testuoti ar paleisti su kitu langu (pvz., SDL)
public class Game
{
	//piešiama mažesne raiška, o langas paveikslėlį padidina. Programinis piešimas vyksta procesoriuje,
	//todėl kiekvienas pikselis kainuoja: 480x270 yra 4 kartus mažiau darbo nei 960x540
	public const int Width = 480;
	public const int Height = 270;
	public const double StepSeconds = 1.0 / 60; //logikos žingsnis: 60 kartų per sekundę
	public const float StartHeight = 60;

	public static readonly Pixel Sky = new Pixel(135, 190, 235, 255);

	private readonly Image frame;
	private readonly DepthBuffer depth;
	private readonly World world;
	private readonly PlaneModel planeModel = new PlaneModel();

	private Plane plane;
	private FollowCamera camera;
	private GameState state;
	private bool paused;
	private float time;           //skrydžio laikas sekundėmis. Per pauzę nedidėja
	private float propellerAngle;
	private int trianglesDrawn;

	//seed - sėkla: tas pats skaičius visada duoda tą pačią salą
	public Game(int seed = 7)
	{
		frame = new Image(Width, Height);
		depth = new DepthBuffer(Width, Height);
		world = new World(seed);
		plane = StartingPlane();
		camera = new FollowCamera(plane);
	}

	//pradžia: virš jūros už pietinio salos krašto, skrendant į salos centrą (-z kryptimi) kreiseriniu greičiu
	private Plane StartingPlane()
	{
		Vector3 position = new Vector3(0, StartHeight, world.Terrain.Size() / 2 + 60);
		return new Plane(position, new Vector3(0, 0, -Plane.CruiseSpeed), Plane.LevelThrottle());
	}

	public void Restart()
	{
		CameraMode mode = camera.Mode;
		plane = StartingPlane();
		camera = new FollowCamera(plane);
		camera.Mode = mode;
		camera.Snap(plane);
		state = GameState.Flying;
		time = 0;
	}

	//vienas logikos žingsnis, dt sekundžių
	public void Update(float dt, Input input)
	{
		if (input.WasPressed(GameKey.Pause))
		{
			paused = !paused;
		}
		if (input.WasPressed(GameKey.Restart))
		{
			Restart();
			paused = false;
		}
		if (paused)
		{
			return;
		}
		if (input.WasPressed(GameKey.SwitchCamera))
		{
			camera.SwitchMode();
			camera.Snap(plane);
		}

		if (state == GameState.Flying)
		{
			time += dt;
			plane.Step(dt, ReadControls(input));
			propellerAngle += (10 + 50 * plane.Throttle) * dt;
			if (plane.HitsGround(world.Terrain))
			{
				state = GameState.Crashed;
			}
		}
		camera.Update(dt, plane, world.Terrain);
	}

	//klavišai -> vairalazdės padėtis. Dviejų klavišų pora tampa viena ašimi -1..1
	public static PlaneControls ReadControls(Input input)
	{
		return new PlaneControls(
			Axis(input, GameKey.PitchUp, GameKey.PitchDown),
			Axis(input, GameKey.RollRight, GameKey.RollLeft),
			Axis(input, GameKey.YawRight, GameKey.YawLeft),
			Axis(input, GameKey.ThrottleUp, GameKey.ThrottleDown));
	}

	private static float Axis(Input input, GameKey positive, GameKey negative)
	{
		float value = 0;
		if (input.IsDown(positive))
		{
			value += 1;
		}
		if (input.IsDown(negative))
		{
			value -= 1;
		}
		return value;
	}

	//nupiešia dabartinę būseną į Frame()
	public void Render()
	{
		frame.Clear(Sky);
		depth.Clear();
		Camera view = camera.ToCamera();
		trianglesDrawn = world.Draw(frame, depth, view);
		trianglesDrawn += planeModel.Draw(frame, depth, plane.World(), view, world.Sun, propellerAngle);
	}

	//trumpa būsena tekstu (kol kas - lango pavadinimui, vėliau bus prietaisai ekrane)
	public string Status()
	{
		float altitude = plane.Position.Y - world.Terrain.HeightAt(plane.Position.X, plane.Position.Z);
		string text = string.Format("{0:0} km/h, aukštis {1:0} m, trauka {2:0}%", plane.Airspeed() * 3.6f, altitude, plane.Throttle * 100);
		if (plane.IsStalling() && state == GameState.Flying)
		{
			text += " - PRARANDAMAS GREITIS!";
		}
		if (state == GameState.Crashed)
		{
			text += " - KATASTROFA (R - iš naujo)";
		}
		if (paused)
		{
			text += " - PAUZĖ (P - tęsti)";
		}
		return text;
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

	public GameState State()
	{
		return state;
	}

	public float Time()
	{
		return time;
	}

	public int TrianglesDrawn()
	{
		return trianglesDrawn;
	}

	public World World()
	{
		return world;
	}

	public Plane Aircraft() //ne "Plane()": metodas tokiu pat vardu kaip klasė uždengtų klasę ir Plane.CruiseSpeed neveiktų
	{
		return plane;
	}

	public FollowCamera Camera()
	{
		return camera;
	}
}
