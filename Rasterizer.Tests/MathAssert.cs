using System.Numerics;
using Xunit.Sdk;

//float rezultatai retai būna tikslūs, todėl lyginame su nedidele paklaida
public static class MathAssert
{
	private const float Tolerance = 0.0001f;

	public static void Near(float expected, float actual)
	{
		Check(MathF.Abs(expected - actual), expected, actual);
	}

	public static void Near(Vector3 expected, Vector3 actual)
	{
		Check(Vector3.Distance(expected, actual), expected, actual);
	}

	public static void Near(Vector4 expected, Vector4 actual)
	{
		Check(Vector4.Distance(expected, actual), expected, actual);
	}

	public static void Near(Matrix4x4 expected, Matrix4x4 actual)
	{
		for (int row = 0; row < 4; row++)
		{
			for (int column = 0; column < 4; column++)
			{
				Check(MathF.Abs(expected[row, column] - actual[row, column]), expected, actual);
			}
		}
	}

	private static void Check(float difference, object expected, object actual)
	{
		//jei skirtumas NaN, jis nėra <= už nieką, todėl testas irgi nepavyks
		bool ok = difference <= Tolerance;
		if (!ok)
		{
			throw new XunitException($"Expected {expected}, but got {actual}");
		}
	}
}
