namespace FlightGame;

//kadrų per sekundę skaitiklis. Skaičius atnaujinamas kas pusę sekundės - jei keistųsi kas kadrą, jo nebūtų galima perskaityti
public class FpsCounter
{
	public readonly double IntervalSeconds;

	private int frames;
	private double time;
	private double fps;
	private double millisecondsPerFrame;

	public FpsCounter(double intervalSeconds = 0.5)
	{
		if (!(intervalSeconds > 0))
		{
			throw new ArgumentException("The interval must be longer than 0 seconds");
		}
		IntervalSeconds = intervalSeconds;
	}

	//kviečiama kartą per kadrą. Grąžina true, kai skaičiai ką tik atnaujinti
	public bool Frame(double elapsedSeconds)
	{
		frames++;
		time += elapsedSeconds;
		if (time < IntervalSeconds)
		{
			return false;
		}

		fps = frames / time;
		millisecondsPerFrame = time * 1000 / frames;
		frames = 0;
		time = 0;
		return true;
	}

	public double Fps()
	{
		return fps;
	}

	public double MillisecondsPerFrame()
	{
		return millisecondsPerFrame;
	}
}
