using System.Numerics;

//kryptinė šviesa - kaip saulė: visur šviečia ta pačia kryptimi.
//Atskirta nuo piešimo: gauna normalę, grąžina šviesumą. Todėl ją galima testuoti be jokių nuotraukų
public class DirectionalLight
{
	public Vector3 TowardsLight; //kryptis IŠ paviršiaus Į šviesą
	public float Ambient;        //aplinkos šviesa: mažiausias šviesumas, kad šešėlyje esančios sienos nebūtų visiškai juodos

	public DirectionalLight(Vector3 towardsLight, float ambient = 0.1f)
	{
		if (towardsLight == Vector3.Zero)
		{
			throw new ArgumentException("The light needs a direction");
		}
		if (!(ambient >= 0 && ambient <= 1))
		{
			throw new ArgumentException("Ambient light must be between 0 and 1");
		}
		TowardsLight = towardsLight;
		Ambient = ambient;
	}

	//0 - visiškai tamsu, 1 - visiškai šviesu.
	//abi kryptys sutrumpinamos iki ilgio 1, kitaip Dot rezultatas priklausytų nuo vektorių ilgio, o ne tik nuo kampo
	public float Brightness(Vector3 normal)
	{
		float diffuse = VectorMath.Dot(VectorMath.Normalize(normal), VectorMath.Normalize(TowardsLight));
		if (diffuse < 0)
		{
			diffuse = 0; //paviršius nusisukęs nuo šviesos - neigiamos šviesos nebūna
		}
		return Ambient + (1 - Ambient) * diffuse;
	}

	//spalva padauginama iš šviesumo. Alpha nekeičiama
	public static Pixel Shade(Pixel color, float brightness)
	{
		return new Pixel(Scale(color.R, brightness), Scale(color.G, brightness), Scale(color.B, brightness), color.A);
	}

	private static byte Scale(byte value, float brightness)
	{
		double result = Math.Round(value * (double)brightness);
		return (byte)Math.Clamp(result, 0, 255);
	}
}
