using System.Numerics;

public class VectorTests
{
	private static readonly Vector3 A = new Vector3(1, 2, 3);
	private static readonly Vector3 B = new Vector3(4, -5, 6);

	[Fact]
	public void Adding_and_subtracting()
	{
		MathAssert.Near(new Vector3(5, -3, 9), A + B);
		MathAssert.Near(new Vector3(-3, 7, -3), A - B);
		MathAssert.Near(A, A + Vector3.Zero);
	}

	[Fact]
	public void Dot_matches_hand_calculation()
	{
		//1*4 + 2*(-5) + 3*6 = 12
		MathAssert.Near(12, VectorMath.Dot(A, B));
	}

	[Theory]
	[InlineData(2, 0, 2)]   //ta pati kryptis
	[InlineData(0, 3, 0)]   //statmena
	[InlineData(-2, 0, -2)] //priešinga
	public void Dot_shows_how_much_directions_agree(float x, float y, float expected)
	{
		MathAssert.Near(expected, VectorMath.Dot(new Vector3(1, 0, 0), new Vector3(x, y, 0)));
	}

	[Fact]
	public void Cross_matches_hand_calculation()
	{
		//(2*6 - 3*(-5), 3*4 - 1*6, 1*(-5) - 2*4) = (27, 6, -13)
		MathAssert.Near(new Vector3(27, 6, -13), VectorMath.Cross(A, B));
	}

	[Fact]
	public void Cross_is_perpendicular_to_both_vectors()
	{
		Vector3 cross = VectorMath.Cross(A, B);

		MathAssert.Near(0, VectorMath.Dot(cross, A));
		MathAssert.Near(0, VectorMath.Dot(cross, B));
	}

	[Fact]
	public void Cross_in_reverse_order_points_the_other_way()
	{
		MathAssert.Near(-VectorMath.Cross(A, B), VectorMath.Cross(B, A));
	}

	[Fact]
	public void Cross_of_parallel_vectors_is_zero()
	{
		MathAssert.Near(Vector3.Zero, VectorMath.Cross(A, A * 2));
	}

	[Fact]
	public void Length_matches_hand_calculation()
	{
		MathAssert.Near(5, VectorMath.Length(new Vector3(3, 4, 0)));
		MathAssert.Near(0, VectorMath.Length(Vector3.Zero));
	}

	[Fact]
	public void Normalized_vector_keeps_direction_and_has_length_one()
	{
		MathAssert.Near(new Vector3(0.6f, 0.8f, 0), VectorMath.Normalize(new Vector3(3, 4, 0)));
		MathAssert.Near(1, VectorMath.Length(VectorMath.Normalize(B)));
	}

	[Fact]
	public void Normalized_zero_vector_stays_zero()
	{
		MathAssert.Near(Vector3.Zero, VectorMath.Normalize(Vector3.Zero));
	}

	[Fact]
	public void Results_match_System_Numerics()
	{
		MathAssert.Near(Vector3.Dot(A, B), VectorMath.Dot(A, B));
		MathAssert.Near(Vector3.Cross(A, B), VectorMath.Cross(A, B));
		MathAssert.Near(Vector3.Normalize(A), VectorMath.Normalize(A));
		MathAssert.Near(A.Length(), VectorMath.Length(A));
	}
}
