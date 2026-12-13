using System.Numerics;

public class CameraUpTests
{
	//kur ekrane (101x101) atsiduria taškas, kamerai stovint (0,0,5) ir žiūrint į (0,0,0)
	private static (float x, float y) ScreenPosition(Vector3 point, Vector3 up)
	{
		Camera camera = new Camera(new Vector3(0, 0, 5), Vector3.Zero);
		camera.Up = up;
		Matrix4x4 full = Projection.FullMatrix(101, 101, Matrix4x4.Identity, camera);
		return Projection.ToScreenExact(VectorMath.Transform(new Vector4(point, 1), full), 101, 101);
	}

	[Fact]
	public void DefaultUpIsY()
	{
		Assert.Equal(Vector3.UnitY, new Camera(Vector3.One, Vector3.Zero).Up);
		(float x, float y) = ScreenPosition(new Vector3(0, 1, 0), Vector3.UnitY);
		Assert.Equal(50, x, 3);
		Assert.True(y < 50, "A point above the target is drawn higher on the screen");
	}

	[Fact]
	public void TiltedUpTiltsThePicture()
	{
		//"viršus" = +x: taškas dešinėje pasaulyje dabar nupiešiamas ekrano viršuje (kaip pasvirus 90 laipsnių)
		(float x, float y) = ScreenPosition(new Vector3(1, 0, 0), Vector3.UnitX);
		Assert.Equal(50, x, 3);
		Assert.True(y < 50);
	}

	[Fact]
	public void UpParallelToViewFallsBack()
	{
		//"viršus" sutampa su žiūrėjimo kryptimi - neaišku, kur šonai, todėl naudojama y ašis
		(float x, float y) = ScreenPosition(new Vector3(0, 1, 0), Vector3.UnitZ);
		Assert.Equal(50, x, 3);
		Assert.True(y < 50);
	}

	[Fact]
	public void ZeroUpFallsBack()
	{
		(float x, float y) = ScreenPosition(new Vector3(0, 1, 0), Vector3.Zero);
		Assert.Equal(50, x, 3);
		Assert.True(y < 50);
	}
}
