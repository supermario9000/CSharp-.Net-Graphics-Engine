using System.Numerics;

namespace FlightGame;

public enum CameraMode
{
	Chase,   //iš už lėktuvo, šiek tiek iš viršaus
	Cockpit  //iš kabinos: horizontas pasvyra kartu su lėktuvu
}

//kamera, sekanti lėktuvą
public class FollowCamera
{
	public const float Distance = 16;   //kiek už lėktuvo
	public const float Height = 4;      //kiek virš lėktuvo
	public const float LookAhead = 20;  //į kurį tašką priešais lėktuvą žiūrima
	public const float Stiffness = 5;   //kaip greitai kamera pasiveja norimą vietą (1/s)
	public const float GroundClearance = 2;

	public CameraMode Mode = CameraMode.Chase;
	public Vector3 Position;
	private Vector3 target;
	private Vector3 up = Vector3.UnitY;

	public FollowCamera(Plane plane)
	{
		Snap(plane);
	}

	public void SwitchMode()
	{
		if (Mode == CameraMode.Chase)
		{
			Mode = CameraMode.Cockpit;
		}
		else
		{
			Mode = CameraMode.Chase;
		}
	}

	//kur kamera norėtų būti dabar
	public Vector3 DesiredPosition(Plane plane)
	{
		if (Mode == CameraMode.Cockpit)
		{
			return plane.Position + plane.Up() * 1.0f + plane.Forward() * 1.9f; //piloto akys: tiesiai prieš kabinos stiklą, kad jis neuždengtų vaizdo, o apačioje matytųsi nosis ir sparnai
		}
		//už lėktuvo jo judėjimo kryptimi, o aukštis - pagal pasaulio "viršų": lėktuvui apsivertus kamera neatsiduria po juo
		return plane.Position - plane.Forward() * Distance + Vector3.UnitY * Height;
	}

	//iškart į vietą, be vėlavimo (pradžioje ir po perkrovimo)
	public void Snap(Plane plane)
	{
		Position = DesiredPosition(plane);
		Aim(plane);
	}

	public void Update(float dt, Plane plane, Terrain terrain)
	{
		Vector3 desired = DesiredPosition(plane);
		if (Mode == CameraMode.Cockpit)
		{
			Position = desired; //kabina pritvirtinta prie lėktuvo
		}
		else
		{
			//kamera ne šokinėja kartu su lėktuvu, o jį "vejasi": kas žingsnį priartėja dalį likusio atstumo.
			//1 - e^(-k*dt) vietoj tiesiog k*dt: tada rezultatas nepriklauso nuo žingsnio dydžio
			//(du žingsniai po dt/2 = vienas po dt), ir net su dideliu dt kamera nepraššoka tikslo
			float follow = 1 - MathF.Exp(-Stiffness * dt);
			Position += (desired - Position) * follow;

			//kamera neturi nusileisti po žeme - tada matytųsi kalnų "vidus"
			float ground = terrain.HeightAt(Position.X, Position.Z) + GroundClearance;
			if (Position.Y < ground)
			{
				Position.Y = ground;
			}
		}
		Aim(plane);
	}

	private void Aim(Plane plane)
	{
		if (Mode == CameraMode.Cockpit)
		{
			target = Position + plane.Forward();
			up = plane.Up();
		}
		else
		{
			target = plane.Position + plane.Forward() * LookAhead;
			up = Vector3.UnitY;
		}
	}

	public Camera ToCamera()
	{
		Vector3 lookAt = target;
		if (Vector3.DistanceSquared(lookAt, Position) < 1e-6f)
		{
			lookAt = Position - Vector3.UnitZ; //kamera negali žiūrėti į savo pačios vietą
		}
		Camera camera = new Camera(Position, lookAt, 70);
		camera.Near = 0.3f;
		camera.Far = 2000;
		camera.Up = up;
		return camera;
	}
}
