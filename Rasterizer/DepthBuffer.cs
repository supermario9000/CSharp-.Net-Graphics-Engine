//kiekvienam pikseliui - atstumas iki arčiausio iki šiol nupiešto taško.
//Mažesnis skaičius = arčiau kameros
public class DepthBuffer
{
	public int width;
	public int height;
	private float[] values;

	public DepthBuffer(int width, int height)
	{
		if (width <= 0 || height <= 0)
		{
			throw new ArgumentException("Width and height must be positive");
		}
		this.width = width;
		this.height = height;
		values = new float[width * height];
		Clear();
	}

	//kiekvieno naujo kadro pradžioje: dar nieko nenupiešta, todėl visur "be galo toli"
	public void Clear()
	{
		Array.Fill(values, float.PositiveInfinity);
	}

	public float Get(int x, int y)
	{
		CheckBounds(x, y);
		return values[y * width + x];
	}

	public void Set(int x, int y, float depth)
	{
		CheckBounds(x, y);
		values[y * width + x] = depth;
	}

	private void CheckBounds(int x, int y)
	{
		if (x < 0 || x >= width || y < 0 || y >= height)
		{
			throw new ArgumentException("The coordinates must be inside the depth buffer's bounds");
		}
	}
}
