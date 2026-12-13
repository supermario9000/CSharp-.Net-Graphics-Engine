using System.Numerics;

namespace FlightGame;

//valdymas vienam fizikos žingsniui. Reikšmės -1..1 (kaip vairalazdės padėtis), ne klavišai:
//fizika nežino, ar valdoma klaviatūra, ar vairalazde, todėl ją lengva testuoti
public struct PlaneControls
{
	public float Pitch;    //+1 - nosis aukštyn
	public float Roll;     //+1 - posvyris į dešinę (dešinysis sparnas žemyn)
	public float Yaw;      //+1 - nosis į dešinę (vairas, "rudder")
	public float Throttle; //+1 - didinti traukos svirtį, -1 - mažinti

	public PlaneControls(float pitch, float roll, float yaw, float throttle)
	{
		Pitch = pitch;
		Roll = roll;
		Yaw = yaw;
		Throttle = throttle;
	}
}

//lėktuvo fizika. Supaprastinta, bet jėgos tikros: sunkis, trauka, pasipriešinimas ir keliamoji jėga.
//vienetai: metrai, sekundės. Lėktuvo "priekis" (nosis) - jo paties -z kryptis, "viršus" - +y, "dešinė" - +x,
//kaip ir kameros: nežiūrint, kaip lėktuvas pasisukęs, jo ašys paverčiamos į pasaulio per Orientation
public class Plane
{
	public const float Gravity = 9.81f;
	public const float CruiseSpeed = 30;   //greitis, kuriuo keliamoji jėga lygiai atsveria sunkį
	public const float StallSpeed = 17;    //lėčiau - sparnai nebelaiko ("stall"), lėktuvas krenta
	public const float MaxThrust = 4;      //pagreitis (m/s²) visu galingumu: ~0.4 svorio, kaip lengvo lėktuvo (naikintuvo ~1)
	public const float DragCoefficient = 0.0016f; //pasipriešinimas = k * v². Didžiausias greitis, kai MaxThrust = k * v²: 50 m/s
	public const float MaxLoad = 4;        //keliamoji jėga ne didesnė nei 4g (kaip ir tikram lėktuvui - sparnai ir pilotas turi ribą)
	public const float Grip = 2;           //kaip greitai oras "pasuka" judėjimą ten, kur rodo nosis
	public const float WeatherVane = 1;    //kaip greitai nosis pasisuka į judėjimo kryptį (kaip vėtrungė)
	public const float Stabilization = 1.5f; //kaip stipriai slopinami svyravimai aukštyn-žemyn (žr. Lift)

	public const float PitchRate = 1.2f;   //radianais per sekundę, valdymą laikant iki galo
	public const float RollRate = 2.0f;
	public const float YawRate = 0.5f;
	public const float ThrottleRate = 0.5f; //svirtis nuo 0 iki 1 per 2 sekundes

	public Vector3 Position;
	public Vector3 Velocity;
	public Quaternion Orientation = Quaternion.Identity; //pasisukimas erdvėje (žr. paaiškinimą Rotate)
	public float Throttle;                               //0..1

	public Plane(Vector3 position, Vector3 velocity, float throttle)
	{
		Position = position;
		Velocity = velocity;
		Throttle = Math.Clamp(throttle, 0, 1);
		//nosis nukreipiama į pradinio judėjimo pusę
		if (velocity.LengthSquared() > 0)
		{
			TurnTowards(Vector3.Normalize(velocity), 1);
		}
	}

	//lėktuvo ašys pasaulio koordinatėmis
	public Vector3 Forward()
	{
		return Vector3.Transform(-Vector3.UnitZ, Orientation);
	}

	public Vector3 Up()
	{
		return Vector3.Transform(Vector3.UnitY, Orientation);
	}

	public Vector3 Right()
	{
		return Vector3.Transform(Vector3.UnitX, Orientation);
	}

	//greitis nosies kryptimi. Tik šis oro srautas per sparnus kuria keliamąją jėgą
	public float Airspeed()
	{
		return Vector3.Dot(Velocity, Forward());
	}

	//kokia traukos svirtis reikalinga skristi tiesiai CruiseSpeed greičiu: trauka = pasipriešinimas
	public static float LevelThrottle()
	{
		return DragCoefficient * CruiseSpeed * CruiseSpeed / MaxThrust;
	}

	//kiek sparnai "laiko": 1 - pilnai, 0 - "stall". Tarp 0.7 * StallSpeed ir StallSpeed - tolygus perėjimas
	public float WingEffect()
	{
		float t = Math.Clamp((Airspeed() - 0.7f * StallSpeed) / (0.3f * StallSpeed), 0, 1);
		return ValueNoise.Smooth(t);
	}

	public bool IsStalling()
	{
		return WingEffect() < 1;
	}

	//vienas fizikos žingsnis
	public void Step(float dt, PlaneControls controls)
	{
		Throttle = Math.Clamp(Throttle + Math.Clamp(controls.Throttle, -1, 1) * ThrottleRate * dt, 0, 1);

		float pitch = Math.Clamp(controls.Pitch, -1, 1);
		float roll = Math.Clamp(controls.Roll, -1, 1);
		float yaw = Math.Clamp(controls.Yaw, -1, 1);

		//1. vairai suka lėktuvą aplink JO PATIES ašis. Lėtai skrendant vairai veikia silpniau - mažai oro juos aplenkia
		float authority = Math.Clamp(Airspeed() / CruiseSpeed, 0.2f, 1);
		Rotate(Vector3.UnitX, pitch * PitchRate * authority * dt);
		Rotate(Vector3.UnitZ, -roll * RollRate * authority * dt);
		Rotate(Vector3.UnitY, -yaw * YawRate * authority * dt);

		//2. pasviręs lėktuvas suka. Tikrame lėktuve pasvirusi keliamoji jėga traukia į šoną, o uodegos stabilizatorius
		//pasuka nosį į posūkį. Taip vadinamas "koordinuotas posūkis": posūkio greitis = g * tan(posvyris) / greitis
		float bank = MathF.Asin(Math.Clamp(-Right().Y, -1, 1)); //teigiamas - pasviręs į dešinę
		bank = Math.Clamp(bank, -1.4f, 1.4f);                   //prie 90 laipsnių tan -> begalybė
		float turnRate = Gravity * MathF.Tan(bank) / MathF.Max(Airspeed(), 10) * WingEffect();
		Orientation = Normalized(Quaternion.Concatenate(Orientation, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -turnRate * dt)));

		//3. jėgos (tiksliau - pagreičiai, nes masė laikoma 1)
		float airspeed = Airspeed();
		float wings = WingEffect();
		Vector3 gravity = new Vector3(0, -Gravity, 0);
		Vector3 thrust = Forward() * Throttle * MaxThrust;
		Vector3 drag = -Velocity * Velocity.Length() * DragCoefficient; //prieš judėjimą, auga su greičio kvadratu
		Vector3 up = Up();
		//kiek lėktuvas kyla (+) ar leidžiasi (-): trajektorijos kampo sinusas. Stabilizacija veikia tik normaliai skrendant
		//(up.Y > 0); aukštyn kojom ji tik trukdytų, todėl padauginama iš up.Y ir 0, jei lėktuvas apverstas
		float climb = 0;
		if (Velocity.Length() > 1 && up.Y > 0)
		{
			climb = Velocity.Y / Velocity.Length() * up.Y;
		}
		float lift = Lift(airspeed, pitch, climb) * wings;
		Velocity += (gravity + thrust + drag + up * lift) * dt;

		//4. oras neleidžia lėktuvui slysti į šoną ar "plaukti" pilvu į priekį: dalis judėjimo, kuris ne nosies kryptimi,
		//pasukama į nosies kryptį. Taip pakėlus nosį lėktuvas kyla, o ne tik pasisuka vietoje. Per "stall" šito beveik nėra.
		//keičiama tik kryptis, ne greitis: kitaip kiekvienas posūkis lėktuvą "pastumtų" - energija atsirastų iš niekur
		float speed = Velocity.Length();
		Vector3 sideways = Velocity - Forward() * Vector3.Dot(Velocity, Forward());
		Vector3 turned = Velocity - sideways * MathF.Min(1, Grip * wings * dt);
		if (turned.LengthSquared() > 1e-6f)
		{
			Velocity = Vector3.Normalize(turned) * speed;
		}

		//5. vėtrungė: nosis pamažu pasisuka į judėjimo kryptį. Ypač svarbu per "stall": krentant nosis nusileidžia,
		//lėktuvas įgauna greitį ir vėl gali skristi - kaip tikras lėktuvas
		if (Velocity.LengthSquared() > 1)
		{
			TurnTowards(Vector3.Normalize(Velocity), MathF.Min(1, WeatherVane * dt));
		}

		Position += Velocity * dt;
	}

	//keliamoji jėga (pagreitis lėktuvo "viršaus" kryptimi), du apribojimai:
	//1) ką nori pilotas. Lėktuvas "subalansuotas" (trim) kreiseriniam greičiui: paleidus vairalazdę sparnai kelia
	//   g * (v / CruiseSpeed)². Greičiau skrendant - daugiau nei g, todėl lėktuvas pats išeina iš pikiravimo;
	//   lėčiau - mažiau, todėl nosis nusileidžia ir greitis atsistato. Tai vadinama greičio stabilumu.
	//   be to, stabilizacija (climb): kylant sparnai kelia šiek tiek mažiau, leidžiantis - daugiau.
	//   be jos lėktuvas po kiekvieno manevro ilgai "supasi" aukštyn-žemyn (fugoidas). Tikrame lėktuve tai slopina
	//   pilotas ar paprastas autopilotas; čia - viena eilutė.
	//   patraukus vairalazdę - papildomai iki MaxLoad, nustūmus - iki 0.
	//2) ką sparnai gali. Daugiausia g * (v / StallSpeed)²: būtent StallSpeed greičiu sparnai vos išlaiko lėktuvą (1g),
	//   lėčiau - nebeišlaiko. Taip ir apibrėžiamas "stall" greitis
	public static float Lift(float airspeed, float pitch, float climb = 0)
	{
		if (airspeed <= 0)
		{
			return 0; //skrendant atbulomis sparnai nekelia
		}
		float trim = MathF.Max(0, airspeed * airspeed / (CruiseSpeed * CruiseSpeed) - Stabilization * climb);
		float load = trim * (1 + pitch);       //stumiant: trim -> 0
		if (pitch > 0)
		{
			load = trim + pitch * (MaxLoad - 1); //traukiant: daugiau
		}
		float available = MathF.Min(MaxLoad, airspeed * airspeed / (StallSpeed * StallSpeed));
		return MathF.Min(load, available) * Gravity;
	}

	//Quaternion - pasisukimo užrašymas 4 skaičiais. Kodėl ne trys kampai (yaw, pitch, roll)? Su kampais, pakėlus nosį 90 laipsnių,
	//"yaw" ir "roll" sutampa ir vienas sukimas pasimeta ("gimbal lock"). Lėktuvas gali skristi bet kaip, net aukštyn kojom,
	//todėl reikia būdo be tokių "aklų taškų".
	//Concatenate(a, b) - pirma a, tada b. Sukimas aplink lėktuvo ašį: pirma pasukama lėktuvo koordinatėse, tada visa tai į pasaulį
	private void Rotate(Vector3 localAxis, float angle)
	{
		Orientation = Normalized(Quaternion.Concatenate(Quaternion.CreateFromAxisAngle(localAxis, angle), Orientation));
	}

	//pasuka nosį į kryptį direction. amount 1 - iki galo, 0.1 - dešimtadalį kampo
	private void TurnTowards(Vector3 direction, float amount)
	{
		Vector3 forward = Forward();
		Vector3 axis = Vector3.Cross(forward, direction);
		float sin = axis.Length();
		float cos = Vector3.Dot(forward, direction);
		if (sin < 1e-6f)
		{
			if (cos > 0)
			{
				return; //jau ta kryptimi
			}
			axis = Up(); //tiksliai priešinga kryptis - apsisukama aplink "viršų"
			sin = 1;
		}
		float angle = MathF.Atan2(sin, cos) * amount;
		Quaternion turn = Quaternion.CreateFromAxisAngle(axis / sin, angle); //pasaulio ašis: pirma Orientation, tada turn
		Orientation = Normalized(Quaternion.Concatenate(Orientation, turn));
	}

	//dėl apvalinimo klaidų po tūkstančių daugybų kvaternionas pamažu "išsitemptų" ir lėktuvas imtų deformuotis
	private static Quaternion Normalized(Quaternion q)
	{
		return Quaternion.Normalize(q);
	}

	//lėktuvo modelio -> pasaulio matrica piešimui
	public Matrix4x4 World()
	{
		return Matrix4x4.CreateFromQuaternion(Orientation) * Matrix4x4.CreateTranslation(Position);
	}

	//ar lėktuvas atsitrenkė į žemę ar vandenį. Tikrinami trys taškai: nosis ir sparnų galai,
	//kad skrendant žemai pasvirus sparnas negalėtų "pereiti" per kalvą
	public bool HitsGround(Terrain terrain)
	{
		Vector3[] points =
		{
			Position + Forward() * PlaneModel.NoseLength,
			Position + Right() * PlaneModel.HalfWingspan,
			Position - Right() * PlaneModel.HalfWingspan,
			Position - Up() * PlaneModel.BellyHeight
		};
		foreach (Vector3 p in points)
		{
			if (p.Y < terrain.HeightAt(p.X, p.Z))
			{
				return true;
			}
		}
		return false;
	}
}
