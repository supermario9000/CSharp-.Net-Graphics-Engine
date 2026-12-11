using System.Numerics;

public class MatrixTests
{
	private const float Angle90 = MathF.PI / 2;
	private static readonly Vector3 P = new Vector3(1, 2, 3);

	[Fact]
	public void Identity_changes_nothing()
	{
		Matrix4x4 m = VectorMath.Translation(1, 2, 3);

		MathAssert.Near(P, VectorMath.TransformPoint(P, Matrix4x4.Identity));
		MathAssert.Near(m, VectorMath.Multiply(m, Matrix4x4.Identity));
		MathAssert.Near(m, VectorMath.Multiply(Matrix4x4.Identity, m));
	}

	[Fact]
	public void Translation_moves_a_point_but_not_a_direction()
	{
		Matrix4x4 move = VectorMath.Translation(10, 20, 30);

		MathAssert.Near(new Vector3(11, 22, 33), VectorMath.TransformPoint(P, move));
		MathAssert.Near(P, VectorMath.TransformDirection(P, move));
	}

	[Fact]
	public void Scaling_changes_each_axis_separately()
	{
		MathAssert.Near(new Vector3(2, 6, 12), VectorMath.TransformPoint(P, VectorMath.Scaling(2, 3, 4)));
	}

	[Fact]
	public void Scaling_by_two_doubles_the_length()
	{
		Vector3 scaled = VectorMath.TransformPoint(P, VectorMath.Scaling(2, 2, 2));

		MathAssert.Near(2 * VectorMath.Length(P), VectorMath.Length(scaled));
	}

	[Fact]
	public void Rotation_by_90_degrees_turns_one_axis_into_the_next()
	{
		Vector3 x = Vector3.UnitX;
		Vector3 y = Vector3.UnitY;
		Vector3 z = Vector3.UnitZ;

		MathAssert.Near(z, VectorMath.TransformPoint(y, VectorMath.RotationX(Angle90)));
		MathAssert.Near(x, VectorMath.TransformPoint(z, VectorMath.RotationY(Angle90)));
		MathAssert.Near(y, VectorMath.TransformPoint(x, VectorMath.RotationZ(Angle90)));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(0.5f)]
	[InlineData(-2)]
	[InlineData(10)]
	public void Rotation_preserves_length(float angle)
	{
		float length = VectorMath.Length(P);

		MathAssert.Near(length, VectorMath.Length(VectorMath.TransformPoint(P, VectorMath.RotationX(angle))));
		MathAssert.Near(length, VectorMath.Length(VectorMath.TransformPoint(P, VectorMath.RotationY(angle))));
		MathAssert.Near(length, VectorMath.Length(VectorMath.TransformPoint(P, VectorMath.RotationZ(angle))));
	}

	[Fact]
	public void Left_matrix_is_applied_first()
	{
		Matrix4x4 rotate = VectorMath.RotationZ(Angle90);
		Matrix4x4 move = VectorMath.Translation(5, 0, 0);
		Vector3 point = new Vector3(1, 0, 0);

		//pirma sukame: (1,0,0) -> (0,1,0), tada stumiame -> (5,1,0)
		MathAssert.Near(new Vector3(5, 1, 0), VectorMath.TransformPoint(point, VectorMath.Multiply(rotate, move)));
		//pirma stumiame: (1,0,0) -> (6,0,0), tada sukame -> (0,6,0)
		MathAssert.Near(new Vector3(0, 6, 0), VectorMath.TransformPoint(point, VectorMath.Multiply(move, rotate)));
	}

	[Fact]
	public void Combined_matrix_equals_applying_one_by_one()
	{
		Matrix4x4 a = VectorMath.RotationX(0.7f);
		Matrix4x4 b = VectorMath.Translation(4, 5, 6);

		Vector3 oneByOne = VectorMath.TransformPoint(VectorMath.TransformPoint(P, a), b);

		MathAssert.Near(oneByOne, VectorMath.TransformPoint(P, VectorMath.Multiply(a, b)));
	}

	[Fact]
	public void Inverse_undoes_the_transformation()
	{
		Matrix4x4 m = VectorMath.Multiply(VectorMath.RotationY(0.3f), VectorMath.Translation(1, 2, 3));

		Vector3 moved = VectorMath.TransformPoint(P, m);

		MathAssert.Near(P, VectorMath.TransformPoint(moved, VectorMath.Invert(m)));
	}

	[Fact]
	public void Matrix_without_inverse_is_rejected()
	{
		//padidinus 0 kartų, visi taškai sukrenta į vieną ir atstatyti jų nebeįmanoma
		Assert.Throws<ArgumentException>(() => VectorMath.Invert(VectorMath.Scaling(0, 0, 0)));
	}

	[Fact]
	public void Results_match_System_Numerics()
	{
		Matrix4x4 a = Matrix4x4.CreateFromYawPitchRoll(0.4f, 0.5f, 0.6f);
		Matrix4x4 b = Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, 0.1f, 100);
		Vector4 v = new Vector4(1, 2, 3, 4);

		MathAssert.Near(Matrix4x4.CreateTranslation(1, 2, 3), VectorMath.Translation(1, 2, 3));
		MathAssert.Near(Matrix4x4.CreateScale(1, 2, 3), VectorMath.Scaling(1, 2, 3));
		MathAssert.Near(Matrix4x4.CreateRotationX(0.7f), VectorMath.RotationX(0.7f));
		MathAssert.Near(Matrix4x4.CreateRotationY(0.7f), VectorMath.RotationY(0.7f));
		MathAssert.Near(Matrix4x4.CreateRotationZ(0.7f), VectorMath.RotationZ(0.7f));
		MathAssert.Near(a * b, VectorMath.Multiply(a, b));
		MathAssert.Near(Vector4.Transform(v, a * b), VectorMath.Transform(v, a * b));
	}
}

//kaip veikia System.Numerics kameros ir perspektyvos matricos - jų prireiks 8 etape
public class CameraTests
{
	[Fact]
	public void View_puts_the_camera_at_the_center_looking_along_negative_z()
	{
		Vector3 camera = new Vector3(5, 0, 0);
		Vector3 target = new Vector3(2, 0, 0); //3 vienetai prieš kamerą

		Matrix4x4 view = Matrix4x4.CreateLookAt(camera, target, Vector3.UnitY);

		MathAssert.Near(Vector3.Zero, VectorMath.TransformPoint(camera, view));
		MathAssert.Near(new Vector3(0, 0, -3), VectorMath.TransformPoint(target, view));
	}

	[Fact]
	public void Twice_as_far_looks_half_the_size()
	{
		Matrix4x4 projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 1, 0.1f, 100);

		Vector4 near = VectorMath.Transform(new Vector4(1, 0, -2, 1), projection);
		Vector4 far = VectorMath.Transform(new Vector4(1, 0, -4, 1), projection);

		//w yra atstumas iki kameros, iš jo reikia padalinti
		MathAssert.Near(2, near.W);
		MathAssert.Near(4, far.W);
		MathAssert.Near(0.5f, near.X / near.W);
		MathAssert.Near(0.25f, far.X / far.W);
	}
}
