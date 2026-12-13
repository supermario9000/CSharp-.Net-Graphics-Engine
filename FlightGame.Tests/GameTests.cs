using System.Numerics;
using FlightGame;

namespace FlightGame.Tests;

public class FollowCameraTests
{
	private static readonly Terrain terrain = new Terrain(7);

	private static Plane HighPlane()
	{
		return new Plane(new Vector3(0, 300, 0), new Vector3(0, 0, -30), 0.5f);
	}

	private static void AssertClose(Vector3 expected, Vector3 actual, float tolerance = 1e-3f)
	{
		Assert.True(Vector3.Distance(expected, actual) < tolerance, "Expected " + expected + ", got " + actual);
	}

	[Fact]
	public void ChaseCameraStartsBehindAndAbove()
	{
		Plane plane = HighPlane();
		FollowCamera camera = new FollowCamera(plane);
		AssertClose(new Vector3(0, 300 + FollowCamera.Height, FollowCamera.Distance), camera.Position);
	}

	[Fact]
	public void ChaseCameraCatchesUpGradually()
	{
		Plane plane = HighPlane();
		FollowCamera camera = new FollowCamera(plane);
		plane.Position += new Vector3(0, 0, -100); //lėktuvas staiga nušoko
		camera.Update(1f / 60, plane, terrain);
		float left = Vector3.Distance(camera.Position, camera.DesiredPosition(plane));
		Assert.True(left > 50 && left < 100, "After one step the camera should be only part of the way");

		for (int i = 0; i < 300; i++)
		{
			camera.Update(1f / 60, plane, terrain);
		}
		AssertClose(camera.DesiredPosition(plane), camera.Position, 0.01f);
	}

	[Fact]
	public void FollowingDoesNotDependOnStepSize()
	{
		//du žingsniai po dt/2 turi duoti tą patį, ką vienas žingsnis dt - todėl naudojama e^(-k*dt)
		Plane plane = HighPlane();
		FollowCamera a = new FollowCamera(plane);
		FollowCamera b = new FollowCamera(plane);
		plane.Position += new Vector3(30, 0, 0);
		a.Update(0.1f, plane, terrain);
		b.Update(0.05f, plane, terrain);
		b.Update(0.05f, plane, terrain);
		AssertClose(a.Position, b.Position);
	}

	[Fact]
	public void CameraStaysAboveTheGround()
	{
		//lėktuvas tik metras virš kalno, nosis stipriai aukštyn: vieta "už" lėktuvo - kalno viduje
		Plane plane = new Plane(new Vector3(0, terrain.HeightAt(0, 0) + 1, 0), new Vector3(0, 0, -30), 0.5f);
		plane.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.2f);
		FollowCamera camera = new FollowCamera(plane);
		for (int i = 0; i < 120; i++)
		{
			camera.Update(1f / 60, plane, terrain);
			Assert.True(camera.Position.Y >= terrain.HeightAt(camera.Position.X, camera.Position.Z) + FollowCamera.GroundClearance - 1e-3f);
		}
	}

	[Fact]
	public void CockpitCameraLooksWhereTheNosePoints()
	{
		Plane plane = HighPlane();
		plane.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -0.5f); //pasviręs į dešinę
		FollowCamera camera = new FollowCamera(plane);
		camera.SwitchMode();
		camera.Update(1f / 60, plane, terrain);
		Camera view = camera.ToCamera();

		Assert.Equal(CameraMode.Cockpit, camera.Mode);
		AssertClose(plane.Forward(), Vector3.Normalize(view.Target - view.Position));
		AssertClose(plane.Up(), view.Up); //horizontas pasvyra kartu su lėktuvu
	}

	[Fact]
	public void ChaseCameraKeepsTheHorizonLevel()
	{
		Plane plane = HighPlane();
		plane.Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -0.5f);
		FollowCamera camera = new FollowCamera(plane);
		Assert.Equal(Vector3.UnitY, camera.ToCamera().Up);
	}

	[Fact]
	public void SwitchingTwiceReturnsToChase()
	{
		FollowCamera camera = new FollowCamera(HighPlane());
		camera.SwitchMode();
		camera.SwitchMode();
		Assert.Equal(CameraMode.Chase, camera.Mode);
	}
}

public class GameTests
{
	private const float Dt = 1f / 60;

	private static void Tap(Game game, Input input, GameKey key)
	{
		input.Press(key);
		game.Update(Dt, input);
		input.EndStep();
		input.Release(key);
	}

	private static void CrashIntoTheSea(Game game, Input input)
	{
		input.Press(GameKey.PitchDown);
		for (int i = 0; i < 60 * 20 && game.State() == GameState.Flying; i++)
		{
			game.Update(Dt, input);
		}
		input.Release(GameKey.PitchDown);
	}

	[Fact]
	public void FirstFrameShowsSkyAboveAndTheWorldBelow()
	{
		Game game = new Game();
		game.Render();
		Image frame = game.Frame();

		Assert.Equal(Game.Sky, frame.GetPixel(0, 0));
		Assert.NotEqual(Game.Sky, frame.GetPixel(Game.Width / 2, Game.Height - 1)); //apačioje - sala arba jūra, ne dangus
		Assert.True(game.TrianglesDrawn() > 0);
	}

	[Fact]
	public void PlaneStartsFlyingTowardsTheIsland()
	{
		Game game = new Game();
		Plane plane = game.Aircraft();
		Assert.Equal(GameState.Flying, game.State());
		Assert.True(plane.Position.Z > game.World().Terrain.Size() / 2, "Start over the sea, south of the island");
		Assert.True(plane.Velocity.Z < 0, "Fly north, towards the centre");
		Assert.False(plane.HitsGround(game.World().Terrain));
	}

	[Fact]
	public void KeysBecomeStickPositions()
	{
		Input input = new Input();
		input.Press(GameKey.PitchUp);
		input.Press(GameKey.RollLeft);
		input.Press(GameKey.ThrottleUp);
		input.Press(GameKey.ThrottleDown);
		PlaneControls c = Game.ReadControls(input);
		Assert.Equal(1, c.Pitch);
		Assert.Equal(-1, c.Roll);
		Assert.Equal(0, c.Yaw);
		Assert.Equal(0, c.Throttle); //abu kartu - vienas kitą panaikina
	}

	[Fact]
	public void TimeRunsOnlyWhenNotPaused()
	{
		Game game = new Game();
		Input input = new Input();
		game.Update(0.5f, input);
		Assert.Equal(0.5f, game.Time());

		Tap(game, input, GameKey.Pause);
		Assert.True(game.IsPaused());
		game.Update(0.5f, input);
		Assert.Equal(0.5f, game.Time());
	}

	[Fact]
	public void PlaneDoesNotMoveWhilePaused()
	{
		Game game = new Game();
		Input input = new Input();
		game.Pause();
		Vector3 start = game.Aircraft().Position;
		game.Update(1, input);
		Assert.Equal(start, game.Aircraft().Position);
	}

	[Fact]
	public void DivingIntoTheSeaIsACrash()
	{
		Game game = new Game();
		CrashIntoTheSea(game, new Input());
		Assert.Equal(GameState.Crashed, game.State());
		Assert.Contains("KATASTROFA", game.Status());
	}

	[Fact]
	public void CrashedPlaneStaysWhereItHit()
	{
		Game game = new Game();
		Input input = new Input();
		CrashIntoTheSea(game, input);
		Vector3 wreck = game.Aircraft().Position;
		game.Update(1, input);
		Assert.Equal(wreck, game.Aircraft().Position);
	}

	[Fact]
	public void RestartFliesAgainFromTheStart()
	{
		Game game = new Game();
		Input input = new Input();
		CrashIntoTheSea(game, input);
		Tap(game, input, GameKey.Restart);
		Assert.Equal(GameState.Flying, game.State());
		Assert.Equal(Game.StartHeight, game.Aircraft().Position.Y, 0);
		Assert.Equal(0, game.Time(), 1);
	}

	[Fact]
	public void CameraSwitchKeyChangesView()
	{
		Game game = new Game();
		Input input = new Input();
		Tap(game, input, GameKey.SwitchCamera);
		Assert.Equal(CameraMode.Cockpit, game.Camera().Mode);
	}

	[Fact]
	public void StatusShowsSpeedAndHeight()
	{
		Game game = new Game();
		string status = game.Status();
		Assert.Contains(((int)MathF.Round(Plane.CruiseSpeed * 3.6f)) + " km/h", status);
		Assert.Contains("aukštis", status);
	}

	[Fact]
	public void FlyingChangesThePicture()
	{
		Game game = new Game();
		game.Render();
		Pixel[] before = game.Frame().Pixels().ToArray();

		Input input = new Input();
		for (int i = 0; i < 30; i++)
		{
			game.Update(Dt, input);
		}
		game.Render();
		Pixel[] after = game.Frame().Pixels().ToArray();

		Assert.NotEqual(before, after);
	}
}
