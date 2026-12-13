using System.Numerics;
using FlightGame;

namespace FlightGame.Tests;

public class FlyCameraTests
{
	private const float Tolerance = 1e-5f;

	private static void AssertClose(Vector3 expected, Vector3 actual)
	{
		Assert.True(Vector3.Distance(expected, actual) < Tolerance, "Expected " + expected + ", got " + actual);
	}

	[Fact]
	public void StartsLookingAlongMinusZ()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero);
		AssertClose(new Vector3(0, 0, -1), camera.Forward());
		AssertClose(new Vector3(1, 0, 0), camera.Right());
	}

	[Fact]
	public void PositiveYawTurnsRight()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero, MathF.PI / 2);
		AssertClose(new Vector3(1, 0, 0), camera.Forward());
		AssertClose(new Vector3(0, 0, 1), camera.Right());
	}

	[Fact]
	public void PositivePitchLooksUp()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero, 0, 0.5f);
		Assert.True(camera.Forward().Y > 0);
		Assert.Equal(1, camera.Forward().Length(), 5);
	}

	[Fact]
	public void PitchIsLimited()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero, 0, 3);
		Assert.Equal(FlyCamera.MaxPitch, camera.Pitch);

		Input input = new Input();
		input.Press(GameKey.LookDown);
		for (int i = 0; i < 200; i++)
		{
			camera.Update(0.05f, input);
		}
		Assert.Equal(-FlyCamera.MaxPitch, camera.Pitch);
	}

	[Fact]
	public void ForwardMovesBySpeedTimesTime()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero);
		Input input = new Input();
		input.Press(GameKey.Forward);
		camera.Update(0.5f, input);
		AssertClose(new Vector3(0, 0, -camera.Speed * 0.5f), camera.Position);
	}

	[Fact]
	public void DiagonalIsNotFaster()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero);
		Input input = new Input();
		input.Press(GameKey.Forward);
		input.Press(GameKey.Right);
		camera.Update(1, input);
		Assert.Equal(camera.Speed, camera.Position.Length(), 4);
	}

	[Fact]
	public void OppositeKeysCancelOut()
	{
		FlyCamera camera = new FlyCamera(new Vector3(1, 2, 3));
		Input input = new Input();
		input.Press(GameKey.Forward);
		input.Press(GameKey.Back);
		camera.Update(1, input);
		AssertClose(new Vector3(1, 2, 3), camera.Position);
	}

	[Fact]
	public void FasterMultipliesSpeed()
	{
		FlyCamera camera = new FlyCamera(Vector3.Zero);
		Input input = new Input();
		input.Press(GameKey.Up);
		input.Press(GameKey.Faster);
		camera.Update(1, input);
		AssertClose(new Vector3(0, camera.Speed * camera.FastMultiplier, 0), camera.Position);
	}

	[Fact]
	public void CameraLooksWhereTheFlyCameraLooks()
	{
		FlyCamera fly = new FlyCamera(new Vector3(5, 6, 7), 0.3f, -0.2f);
		Camera camera = fly.ToCamera();
		AssertClose(fly.Position, camera.Position);
		AssertClose(fly.Forward(), Vector3.Normalize(camera.Target - camera.Position));
	}
}

public class TestSceneTests
{
	[Fact]
	public void GroundHasTwoTrianglesPerTile()
	{
		Model ground = TestScene.Ground(3, 2);
		Assert.Equal(16, ground.NVerts());
		Assert.Equal(18, ground.NFaces());
	}

	[Fact]
	public void GroundIsCenteredAndFlat()
	{
		Model ground = TestScene.Ground(4, 5);
		Assert.Equal(new Vector3(-10, 0, -10), ground.Vert(0));
		Assert.Equal(new Vector3(10, 0, 10), ground.Vert(ground.NVerts() - 1));
	}

	[Fact]
	public void GroundFacesUp()
	{
		//jei normalės rodytų žemyn, atmetant nusisukusius trikampius žemė dingtų
		Model ground = TestScene.Ground(3, 1);
		for (int i = 0; i < ground.NFaces(); i++)
		{
			Vector3 normal = VectorMath.TriangleNormal(ground.Vert(i, 0), ground.Vert(i, 1), ground.Vert(i, 2));
			Assert.Equal(1, normal.Y, 5);
		}
	}

	[Fact]
	public void GroundColorsAreACheckerboardOfTiles()
	{
		Pixel[] colors = TestScene.GroundColors(2);
		Assert.Equal(8, colors.Length);
		Assert.Equal(colors[0], colors[1]); //abu pirmo langelio trikampiai
		Assert.NotEqual(colors[0], colors[2]); //kaimynas kitos spalvos
		Assert.Equal(colors[0], colors[6]); //įstrižai - tos pačios
	}

	[Fact]
	public void InvalidGroundIsRejected()
	{
		Assert.Throws<ArgumentException>(() => TestScene.Ground(0, 1));
		Assert.Throws<ArgumentException>(() => TestScene.Ground(2, 0));
	}
}

public class GameTests
{
	[Fact]
	public void FirstFrameShowsSkyAboveAndGroundBelow()
	{
		Game game = new Game();
		game.Render();
		Image frame = game.Frame();

		Assert.Equal(Game.Sky, frame.GetPixel(0, 0));
		Pixel bottom = frame.GetPixel(Game.Width / 2, Game.Height - 1);
		Assert.True(bottom.G > bottom.R && bottom.G > bottom.B, "The bottom of the screen should be green ground");
		Assert.True(game.TrianglesDrawn() > 0);
	}

	[Fact]
	public void TimeRunsOnlyWhenNotPaused()
	{
		Game game = new Game();
		Input input = new Input();
		game.Update(0.5f, input);
		Assert.Equal(0.5f, game.Time());

		input.Press(GameKey.Pause);
		game.Update(0.5f, input);
		input.EndStep();
		Assert.True(game.IsPaused());
		game.Update(0.5f, input);
		Assert.Equal(0.5f, game.Time());
	}

	[Fact]
	public void PauseKeyResumes()
	{
		Game game = new Game();
		Input input = new Input();
		game.Pause();
		input.Press(GameKey.Pause);
		game.Update(0.1f, input);
		Assert.False(game.IsPaused());
	}

	[Fact]
	public void CameraDoesNotMoveWhilePaused()
	{
		Game game = new Game();
		Input input = new Input();
		Vector3 start = game.Camera().Position;
		game.Pause();
		input.Press(GameKey.Forward);
		game.Update(1, input);
		Assert.Equal(start, game.Camera().Position);
	}

	[Fact]
	public void MovingChangesThePicture()
	{
		Game game = new Game();
		game.Render();
		Pixel[] before = game.Frame().Pixels().ToArray();

		Input input = new Input();
		input.Press(GameKey.TurnLeft);
		game.Update(0.5f, input);
		game.Render();
		Pixel[] after = game.Frame().Pixels().ToArray();

		Assert.NotEqual(before, after);
	}
}
