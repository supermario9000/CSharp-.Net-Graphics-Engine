using System.Numerics;

//vektorių ir matricų veiksmai, kad suprastume matematiką.
//Tipus (Vector3, Vector4, Matrix4x4) imame iš System.Numerics. Testai lygina mūsų rezultatus su System.Numerics.
//
//Taisyklė kaip ir System.Numerics: vektorius yra eilutė ir dauginamas iš kairės (v * M).
//Todėl matricos taikomos iš kairės į dešinę: Multiply(sukti, stumti) pirma suka, tada stumia.
public static class VectorMath
{
	//---------- vektoriai ----------

	//kiek dvi kryptys sutampa: teigiamas - ta pati pusė, 0 - statmenos, neigiamas - priešingos
	public static float Dot(Vector3 a, Vector3 b)
	{
		return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
	}

	//vektorius, statmenas abiem. Sukeitus a ir b vietomis, rodo į priešingą pusę
	public static Vector3 Cross(Vector3 a, Vector3 b)
	{
		return new Vector3(
			a.Y * b.Z - a.Z * b.Y,
			a.Z * b.X - a.X * b.Z,
			a.X * b.Y - a.Y * b.X);
	}

	//ilgis pagal Pitagorą. Vektoriaus dot su savimi = x*x + y*y + z*z
	public static float Length(Vector3 v)
	{
		return MathF.Sqrt(Dot(v, v));
	}

	//ta pati kryptis, bet ilgis 1.
	//nulinis vektorius krypties neturi, todėl grąžinamas nulinis (System.Numerics grąžintų NaN, kuris sugadintų visus tolesnius skaičiavimus)
	public static Vector3 Normalize(Vector3 v)
	{
		float length = Length(v);
		if (length == 0)
		{
			return Vector3.Zero;
		}
		return new Vector3(v.X / length, v.Y / length, v.Z / length);
	}

	//trikampio normalė: statmena jam, ilgio 1.
	//jei žiūrint į trikampį viršūnės a, b, c eina prieš laikrodžio rodyklę, normalė rodo į žiūrintįjį
	public static Vector3 TriangleNormal(Vector3 a, Vector3 b, Vector3 c)
	{
		return Normalize(Cross(b - a, c - a));
	}

	//---------- matricos taikymas vektoriui ----------

	//kiekvienas rezultato skaičius = vektoriaus dot su vienu matricos stulpeliu
	public static Vector4 Transform(Vector4 v, Matrix4x4 m)
	{
		return new Vector4(
			v.X * m.M11 + v.Y * m.M21 + v.Z * m.M31 + v.W * m.M41,
			v.X * m.M12 + v.Y * m.M22 + v.Z * m.M32 + v.W * m.M42,
			v.X * m.M13 + v.Y * m.M23 + v.Z * m.M33 + v.W * m.M43,
			v.X * m.M14 + v.Y * m.M24 + v.Z * m.M34 + v.W * m.M44);
	}

	//taškas: w = 1, todėl stūmimas jį paveikia.
	//netinka perspektyvai: ten reikia Transform su Vector4 ir dalinti iš w
	public static Vector3 TransformPoint(Vector3 point, Matrix4x4 m)
	{
		Vector4 result = Transform(new Vector4(point, 1), m);
		return new Vector3(result.X, result.Y, result.Z);
	}

	//kryptis: w = 0, todėl stūmimas jos nepaveikia
	public static Vector3 TransformDirection(Vector3 direction, Matrix4x4 m)
	{
		Vector4 result = Transform(new Vector4(direction, 0), m);
		return new Vector3(result.X, result.Y, result.Z);
	}

	//---------- matricos ----------

	//sujungia dvi transformacijas į vieną: pirma taikoma a, tada b
	public static Matrix4x4 Multiply(Matrix4x4 a, Matrix4x4 b)
	{
		Matrix4x4 result = new Matrix4x4(); //visi skaičiai 0
		for (int row = 0; row < 4; row++)
		{
			for (int column = 0; column < 4; column++)
			{
				float sum = 0;
				for (int i = 0; i < 4; i++)
				{
					sum += a[row, i] * b[i, column];
				}
				result[row, column] = sum;
			}
		}
		return result;
	}

	//stūmimas
	public static Matrix4x4 Translation(float x, float y, float z)
	{
		return new Matrix4x4(
			1, 0, 0, 0,
			0, 1, 0, 0,
			0, 0, 1, 0,
			x, y, z, 1);
	}

	//didinimas / mažinimas
	public static Matrix4x4 Scaling(float x, float y, float z)
	{
		return new Matrix4x4(
			x, 0, 0, 0,
			0, y, 0, 0,
			0, 0, z, 0,
			0, 0, 0, 1);
	}

	//sukimas aplink x, y ir z ašis. Kampas radianais (180 laipsnių = PI)
	public static Matrix4x4 RotationX(float angle)
	{
		float cos = MathF.Cos(angle);
		float sin = MathF.Sin(angle);
		return new Matrix4x4(
			1, 0, 0, 0,
			0, cos, sin, 0,
			0, -sin, cos, 0,
			0, 0, 0, 1);
	}

	public static Matrix4x4 RotationY(float angle)
	{
		float cos = MathF.Cos(angle);
		float sin = MathF.Sin(angle);
		return new Matrix4x4(
			cos, 0, -sin, 0,
			0, 1, 0, 0,
			sin, 0, cos, 0,
			0, 0, 0, 1);
	}

	public static Matrix4x4 RotationZ(float angle)
	{
		float cos = MathF.Cos(angle);
		float sin = MathF.Sin(angle);
		return new Matrix4x4(
			cos, sin, 0, 0,
			-sin, cos, 0, 0,
			0, 0, 1, 0,
			0, 0, 0, 1);
	}

	//atvirkštinė matrica - atšaukia transformaciją.
	//kai kurių atšaukti neįmanoma (pvz. padidinimo 0 kartų), tada metama klaida
	public static Matrix4x4 Invert(Matrix4x4 m)
	{
		Matrix4x4 result;
		if (!Matrix4x4.Invert(m, out result))
		{
			throw new ArgumentException("The matrix cannot be inverted");
		}
		return result;
	}
}
