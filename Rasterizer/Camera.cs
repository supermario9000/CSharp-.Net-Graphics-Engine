using System.Numerics;

//kamera: kur ji stovi, į ką žiūri ir kokį platų vaizdą mato
public class Camera
{
	public Vector3 Position;
	public Vector3 Target;
	public float FovDegrees; //matymo kampas (field of view) aukštyn-žemyn. Didesnis kampas - telpa daugiau, todėl viskas atrodo mažiau

	//kas arčiau už Near ar toliau už Far - nepiešiama. Near negali būti 0, nes perspektyvoje dalinama iš atstumo
	public float Near = 0.1f;
	public float Far = 1000;

	public Camera(Vector3 position, Vector3 target, float fovDegrees = 60)
	{
		if (position == target)
		{
			throw new ArgumentException("The camera cannot look at its own position");
		}
		if (!(fovDegrees > 0 && fovDegrees < 180))
		{
			throw new ArgumentException("The field of view must be between 0 and 180 degrees");
		}
		Position = position;
		Target = target;
		FovDegrees = fovDegrees;
	}

	//pasaulio koordinatės -> kameros koordinatės: kamera atsiduria (0,0,0) ir žiūri -z kryptimi
	public Matrix4x4 View()
	{
		Vector3 up = Vector3.UnitY;
		Vector3 direction = VectorMath.Normalize(Target - Position);
		if (VectorMath.Length(VectorMath.Cross(direction, up)) < 0.001f)
		{
			up = Vector3.UnitZ; //žiūrint tiesiai aukštyn arba žemyn, y ašis nebetinka "viršui" nurodyti
		}
		return Matrix4x4.CreateLookAt(Position, Target, up);
	}

	//kameros koordinatės -> projekcija: į w įrašomas atstumas iki kameros
	public Matrix4x4 Projection(int width, int height)
	{
		float fov = FovDegrees * MathF.PI / 180; //laipsniai -> radianai
		return Matrix4x4.CreatePerspectiveFieldOfView(fov, (float)width / height, Near, Far);
	}
}
