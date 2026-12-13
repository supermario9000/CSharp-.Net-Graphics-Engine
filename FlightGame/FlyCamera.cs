using System.Numerics;

namespace FlightGame;

//laisvai skraidanti kamera bandymams: kol nėra lėktuvo, galima apžiūrėti sceną.
//kryptis saugoma dviem kampais: yaw - pasisukimas į šonus, pitch - žvilgsnis aukštyn/žemyn
public class FlyCamera
{
	public Vector3 Position;
	public float Yaw;   //radianais. 0 - žiūri į -z, teigiamas - pasisuka į dešinę
	public float Pitch; //radianais. 0 - horizontaliai, teigiamas - aukštyn

	public float Speed = 30;                     //vienetų per sekundę
	public float FastMultiplier = 4;             //laikant Faster
	public float TurnSpeed = MathF.PI / 2;       //90 laipsnių per sekundę
	public const float MaxPitch = 85 * MathF.PI / 180; //ties 90 laipsnių žiūrėtų tiesiai aukštyn ir "viršus" taptų neaiškus

	public FlyCamera(Vector3 position, float yaw = 0, float pitch = 0)
	{
		Position = position;
		Yaw = yaw;
		Pitch = Math.Clamp(pitch, -MaxPitch, MaxPitch);
	}

	//kryptis, į kurią žiūri kamera (ilgis 1)
	public Vector3 Forward()
	{
		float horizontal = MathF.Cos(Pitch);
		return new Vector3(MathF.Sin(Yaw) * horizontal, MathF.Sin(Pitch), -MathF.Cos(Yaw) * horizontal);
	}

	//kryptis į dešinę (visada horizontali, kad judant į šoną kamera nekiltų ir nesileistų)
	public Vector3 Right()
	{
		return new Vector3(MathF.Cos(Yaw), 0, MathF.Sin(Yaw));
	}

	//vienas žaidimo žingsnis: dt sekundžių
	public void Update(float dt, Input input)
	{
		if (input.IsDown(GameKey.TurnLeft))
		{
			Yaw -= TurnSpeed * dt;
		}
		if (input.IsDown(GameKey.TurnRight))
		{
			Yaw += TurnSpeed * dt;
		}
		if (input.IsDown(GameKey.LookUp))
		{
			Pitch += TurnSpeed * dt;
		}
		if (input.IsDown(GameKey.LookDown))
		{
			Pitch -= TurnSpeed * dt;
		}
		Pitch = Math.Clamp(Pitch, -MaxPitch, MaxPitch);

		//judėjimo kryptis surenkama iš visų nuspaustų klavišų, tada normalizuojama -
		//kitaip įstrižai (W + D) judėtų 1.41 karto greičiau
		Vector3 move = Vector3.Zero;
		if (input.IsDown(GameKey.Forward))
		{
			move += Forward();
		}
		if (input.IsDown(GameKey.Back))
		{
			move -= Forward();
		}
		if (input.IsDown(GameKey.Right))
		{
			move += Right();
		}
		if (input.IsDown(GameKey.Left))
		{
			move -= Right();
		}
		if (input.IsDown(GameKey.Up))
		{
			move += Vector3.UnitY;
		}
		if (input.IsDown(GameKey.Down))
		{
			move -= Vector3.UnitY;
		}
		if (move == Vector3.Zero)
		{
			return;
		}

		float speed = Speed;
		if (input.IsDown(GameKey.Faster))
		{
			speed *= FastMultiplier;
		}
		Position += Vector3.Normalize(move) * speed * dt;
	}

	//branduolio kamera piešimui
	public Camera ToCamera(float fovDegrees = 70)
	{
		Camera camera = new Camera(Position, Position + Forward(), fovDegrees);
		camera.Near = 0.3f;
		camera.Far = 2000; //sala 640 vienetų pločio - turi matytis visa
		return camera;
	}
}
