using System.Numerics;
using FlightGame;

namespace FlightGame.Tests;

public class PlaneTests
{
	private const float Dt = 1f / 60;

	//aukštai virš jūros, skrenda -z kryptimi kreiseriniu greičiu, trauka - kiek reikia lygiam skrydžiui
	private static Plane LevelPlane()
	{
		return new Plane(new Vector3(0, 500, 0), new Vector3(0, 0, -Plane.CruiseSpeed), Plane.LevelThrottle());
	}

	private static void Fly(Plane plane, float seconds, PlaneControls controls)
	{
		int steps = (int)MathF.Round(seconds / Dt);
		for (int i = 0; i < steps; i++)
		{
			plane.Step(Dt, controls);
		}
	}

	private static PlaneControls Hands(float pitch = 0, float roll = 0, float yaw = 0, float throttle = 0)
	{
		return new PlaneControls(pitch, roll, yaw, throttle);
	}

	private static void AssertClose(Vector3 expected, Vector3 actual, float tolerance = 1e-4f)
	{
		Assert.True(Vector3.Distance(expected, actual) < tolerance, "Expected " + expected + ", got " + actual);
	}

	[Fact]
	public void NoseStartsInTheDirectionOfFlight()
	{
		Plane plane = new Plane(Vector3.Zero, new Vector3(10, 0, 0), 0.5f);
		AssertClose(new Vector3(1, 0, 0), plane.Forward());
		AssertClose(new Vector3(0, 1, 0), plane.Up());
		AssertClose(new Vector3(0, 0, 1), plane.Right());
	}

	[Fact]
	public void LevelFlightStaysLevel()
	{
		//keliamoji jėga = sunkis, trauka = pasipriešinimas: lėktuvas skrenda tiesiai ir tolygiai
		Plane plane = LevelPlane();
		Fly(plane, 10, Hands());
		Assert.Equal(500, plane.Position.Y, 2);
		Assert.Equal(-Plane.CruiseSpeed * 10, plane.Position.Z, 1);
		Assert.Equal(Plane.CruiseSpeed, plane.Airspeed(), 2);
	}

	[Fact]
	public void LevelThrottleBalancesDrag()
	{
		float thrust = Plane.LevelThrottle() * Plane.MaxThrust;
		float drag = Plane.DragCoefficient * Plane.CruiseSpeed * Plane.CruiseSpeed;
		Assert.Equal(drag, thrust, 5);
	}

	[Fact]
	public void FullThrottleClimbsSteadily()
	{
		//subalansuotas lėktuvas su papildoma trauka kyla pastoviu kampu, o ne verčiasi kilpa
		Plane plane = LevelPlane();
		Fly(plane, 40, Hands(throttle: 1));
		Assert.Equal(1, plane.Throttle);
		Assert.True(plane.Position.Y > 600, "Extra power should become height");
		Assert.InRange(plane.Forward().Y, 0.05f, 0.5f);
		Assert.InRange(plane.Airspeed(), Plane.StallSpeed, 50);
	}

	[Fact]
	public void TopSpeedIsWhereThrustEqualsDrag()
	{
		Assert.Equal(50, MathF.Sqrt(Plane.MaxThrust / Plane.DragCoefficient), 3);
	}

	[Fact]
	public void ManoeuvreSettlesBackToLevelFlight()
	{
		//patraukus ir paleidus vairalazdę lėktuvas kurį laiką "supasi", bet nurimsta (greičio stabilumas + stabilizacija)
		Plane plane = LevelPlane();
		Fly(plane, 1, Hands(pitch: 1));
		Fly(plane, 25, Hands());
		Assert.InRange(plane.Forward().Y, -0.1f, 0.1f);
		Assert.InRange(plane.Velocity.Y, -3, 3);
	}

	[Fact]
	public void WithoutEngineThePlaneGlidesDown()
	{
		Plane plane = LevelPlane();
		Fly(plane, 20, Hands(throttle: -1));
		Assert.Equal(0, plane.Throttle);
		Assert.True(plane.Position.Y < 450, "A glider must lose height");
		Assert.True(plane.Airspeed() > Plane.StallSpeed, "Lowering the nose keeps the speed up");
	}

	[Fact]
	public void PullingUpClimbsAndCostsSpeed()
	{
		Plane plane = LevelPlane();
		Fly(plane, 1, Hands(pitch: 1));
		Assert.True(plane.Forward().Y > 0.5f, "The nose should point up");
		Fly(plane, 3, Hands());
		Assert.True(plane.Position.Y > 520, "The plane should climb");
		Assert.True(plane.Airspeed() < Plane.CruiseSpeed, "Climbing trades speed for height");
	}

	[Fact]
	public void DivingGainsSpeed()
	{
		Plane plane = LevelPlane();
		Fly(plane, 1, Hands(pitch: -1));
		Fly(plane, 3, Hands());
		Assert.True(plane.Airspeed() > Plane.CruiseSpeed + 10);
		Assert.True(plane.Position.Y < 480);
	}

	[Fact]
	public void TurningDoesNotCreateSpeed()
	{
		//posūkis keičia tik kryptį. Su klaida, kuri buvo pirmoje versijoje, staigus posūkis greitį padidindavo
		Plane plane = new Plane(new Vector3(0, 500, 0), new Vector3(0, 0, -Plane.CruiseSpeed), 0);
		float before = plane.Velocity.Length();
		Fly(plane, 0.5f, Hands(pitch: 1));
		Assert.True(plane.Velocity.Length() <= before + 0.5f, "Speed went from " + before + " to " + plane.Velocity.Length());
	}

	[Fact]
	public void RollingRightLowersTheRightWing()
	{
		Plane plane = LevelPlane();
		Fly(plane, 0.3f, Hands(roll: 1));
		Assert.True(plane.Right().Y < -0.3f);
	}

	[Fact]
	public void BankedPlaneTurnsTowardsTheLowWing()
	{
		Plane plane = LevelPlane();
		Fly(plane, 0.3f, Hands(roll: 1));
		Fly(plane, 3, Hands());
		Assert.True(plane.Forward().X > 0.2f, "Banked right, the nose should swing right (+x)");
		Assert.True(plane.Position.X > 0);
	}

	[Fact]
	public void BankedTurnLosesHeightUnlessYouPull()
	{
		//pasvirus keliamoji jėga pakrypsta į šoną ir jos vertikali dalis nebeatsveria sunkio
		Plane plane = LevelPlane();
		Fly(plane, 0.3f, Hands(roll: 1));
		Fly(plane, 3, Hands());
		Assert.True(plane.Position.Y < 498);
	}

	[Fact]
	public void YawTurnsTheNose()
	{
		Plane plane = LevelPlane();
		Fly(plane, 0.5f, Hands(yaw: 1));
		Assert.True(plane.Forward().X > 0.05f);
	}

	[Fact]
	public void SlowPlaneStallsAndFalls()
	{
		Plane plane = new Plane(new Vector3(0, 500, 0), new Vector3(0, 0, -8), 0);
		Assert.True(plane.IsStalling());
		Assert.Equal(0, plane.WingEffect());
		Fly(plane, 1, Hands());
		Assert.True(plane.Velocity.Y < -5, "Without lift the plane falls");
	}

	[Fact]
	public void StalledPlaneDropsItsNoseAndRecovers()
	{
		//kaip tikras lėktuvas: krentant nosis nusileidžia, greitis atsiranda, sparnai vėl laiko
		Plane plane = new Plane(new Vector3(0, 500, 0), new Vector3(0, 0, -8), Plane.LevelThrottle());
		Fly(plane, 15, Hands());
		Assert.False(plane.IsStalling());
		Assert.True(plane.Position.Y > 300, "Recovery should not take forever");
	}

	[Fact]
	public void LiftFollowsTheStick()
	{
		float g = Plane.Gravity;
		float cruise = Plane.CruiseSpeed;
		Assert.Equal(g, Plane.Lift(cruise, 0), 4);                //laisva - 1g, lygus skrydis
		Assert.Equal(0, Plane.Lift(cruise, -1), 4);               //nustumta - 0g
		Assert.Equal(4 * g, Plane.Lift(cruise * 2, 0), 3);        //greičiau - daugiau (greičio stabilumas): (2)² = 4
		Assert.Equal(g / 4, Plane.Lift(cruise / 2, 0), 4);        //lėčiau - mažiau: (1/2)²
		Assert.Equal(0.7f * g, Plane.Lift(cruise, 0, 0.2f), 4);   //kylant - mažiau (stabilizacija): 1 - 1.5 * 0.2
		Assert.Equal(0, Plane.Lift(-5, 1));                       //atbulomis - nieko
	}

	[Fact]
	public void WingsHaveALimit()
	{
		float g = Plane.Gravity;
		float wingLimit = Plane.CruiseSpeed * Plane.CruiseSpeed / (Plane.StallSpeed * Plane.StallSpeed); //~3.1
		Assert.Equal(wingLimit * g, Plane.Lift(Plane.CruiseSpeed, 1), 3); //pilotas norėtų 4g, sparnai duoda 3.1g
		Assert.Equal(g, Plane.Lift(Plane.StallSpeed, 1), 4);              //StallSpeed greičiu - vos 1g
		Assert.Equal(Plane.MaxLoad * g, Plane.Lift(Plane.CruiseSpeed * 3, 1), 4); //labai greitai - ne daugiau nei MaxLoad
	}

	[Fact]
	public void ThrottleStaysBetweenZeroAndOne()
	{
		Plane plane = LevelPlane();
		Fly(plane, 5, Hands(throttle: 1));
		Assert.Equal(1, plane.Throttle);
		Fly(plane, 5, Hands(throttle: -1));
		Assert.Equal(0, plane.Throttle);
		Assert.Equal(1, new Plane(Vector3.Zero, Vector3.Zero, 7).Throttle);
	}

	[Fact]
	public void OversizedControlsAreLimited()
	{
		Plane a = LevelPlane();
		Plane b = LevelPlane();
		Fly(a, 0.5f, Hands(pitch: 1));
		Fly(b, 0.5f, Hands(pitch: 50));
		AssertClose(a.Forward(), b.Forward());
	}

	[Fact]
	public void LongRandomFlightStaysValid()
	{
		//2 minutės atsitiktinio valdymo: jokių NaN, orientacija lieka tikru pasisukimu (ilgis 1), ašys statmenos
		Plane plane = LevelPlane();
		Random random = new Random(1);
		for (int i = 0; i < 60 * 120; i++)
		{
			plane.Step(Dt, Hands(random.Next(-1, 2), random.Next(-1, 2), random.Next(-1, 2), random.Next(-1, 2)));
		}
		Assert.False(float.IsNaN(plane.Position.X + plane.Position.Y + plane.Position.Z));
		Assert.Equal(1, plane.Orientation.Length(), 4);
		Assert.Equal(0, Vector3.Dot(plane.Forward(), plane.Up()), 4);
		Assert.Equal(0, Vector3.Dot(plane.Forward(), plane.Right()), 4);
	}

	[Fact]
	public void WorldMatrixPlacesTheNoseForward()
	{
		Plane plane = new Plane(new Vector3(5, 50, 5), new Vector3(20, 0, 0), 0.5f);
		Vector3 nose = Vector3.Transform(new Vector3(0, 0, -4), plane.World());
		AssertClose(new Vector3(9, 50, 5), nose);
	}

	[Fact]
	public void PlaneHighAboveTheGroundDoesNotCrash()
	{
		Terrain terrain = new Terrain(7);
		Plane plane = new Plane(new Vector3(0, terrain.MaxHeight + 20, 0), new Vector3(0, 0, -30), 0.5f);
		Assert.False(plane.HitsGround(terrain));
	}

	[Fact]
	public void PlaneBelowTheGroundCrashes()
	{
		Terrain terrain = new Terrain(7);
		Plane plane = new Plane(new Vector3(0, terrain.HeightAt(0, 0) - 1, 0), new Vector3(0, 0, -30), 0.5f);
		Assert.True(plane.HitsGround(terrain));
	}

	[Fact]
	public void WingtipCanHitTheGround()
	{
		//centras virš žemės, bet pasviręs sparnas - po vandeniu
		Terrain terrain = new Terrain(7);
		Plane plane = new Plane(new Vector3(2000, 3, 0), new Vector3(0, 0, -30), 0.5f);
		Assert.False(plane.HitsGround(terrain));
		Fly(plane, 0.6f, Hands(roll: 1));
		Assert.True(plane.HitsGround(terrain));
	}

	[Fact]
	public void WaterIsGroundToo()
	{
		Terrain terrain = new Terrain(7);
		Plane plane = new Plane(new Vector3(5000, 0.1f, 0), new Vector3(0, 0, -30), 0.5f);
		Assert.True(plane.HitsGround(terrain)); //pilvas po vandeniu
	}
}

public class PlaneModelTests
{
	[Fact]
	public void PlaneIsBuiltFromCubes()
	{
		PlaneModel model = new PlaneModel();
		Assert.Equal(7, model.PartCount());
		Assert.Equal(7 * 12, model.TriangleCount());
	}

	[Fact]
	public void PlaneIsVisibleInFrontOfTheCamera()
	{
		PlaneModel model = new PlaneModel();
		Image img = new Image(64, 64);
		DepthBuffer depth = new DepthBuffer(64, 64);
		img.Clear(Game.Sky);
		Camera camera = new Camera(new Vector3(0, 5, 20), Vector3.Zero, 60);
		int drawn = model.Draw(img, depth, Matrix4x4.Identity, camera, new DirectionalLight(Vector3.UnitY), 0);
		Assert.True(drawn > 0);
		Assert.NotEqual(Game.Sky, img.GetPixel(32, 32));
	}
}
