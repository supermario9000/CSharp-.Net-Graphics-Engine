namespace FlightGame;

//"value noise" - tolygus atsitiktinumas. Paprastas Random duotų dygliuotą triukšmą (kiekvienas taškas be ryšio su kaimynu),
//o reljefui reikia, kad šalia esantys taškai būtų panašaus aukščio.
//idėja: sveikųjų koordinačių taškuose (tinklelyje) - atsitiktinės reikšmės, o tarp jų - tolygus perėjimas
public class ValueNoise
{
	private readonly uint seed;

	public ValueNoise(int seed)
	{
		this.seed = (uint)seed;
	}

	//atsitiktinė reikšmė 0..1 tinklelio taške (x, z). Ta pati sėkla ir tas pats taškas - visada ta pati reikšmė.
	//tai "hash" funkcija: skaičiai sumaišomi daugybomis iš didelių pirminių skaičių ir bitų postūmiais.
	//Random klasės čia nenaudoju, nes ji duoda skaičius iš eilės, o reikia bet kuriam taškui bet kuria tvarka
	public float Lattice(int x, int z)
	{
		unchecked //perpildymas čia norimas: daugyba "apsisuka" per uint ribas ir taip sumaišo bitus
		{
			uint h = (uint)x * 374761393u + (uint)z * 668265263u + seed * 2246822519u;
			h = (h ^ (h >> 13)) * 1274126177u;
			h ^= h >> 16;
			return (h & 0xFFFFFF) / (float)0xFFFFFF; //24 bitai -> 0..1
		}
	}

	//tolygus triukšmas bet kuriame taške: keturių aplinkinių tinklelio taškų reikšmės sumaišomos
	public float Value(float x, float z)
	{
		int x0 = (int)MathF.Floor(x);
		int z0 = (int)MathF.Floor(z);
		float fx = Smooth(x - x0);
		float fz = Smooth(z - z0);

		float top = Lerp(Lattice(x0, z0), Lattice(x0 + 1, z0), fx);
		float bottom = Lerp(Lattice(x0, z0 + 1), Lattice(x0 + 1, z0 + 1), fx);
		return Lerp(top, bottom, fz);
	}

	//"fractal" triukšmas: keli sluoksniai (oktavos). Pirmas - dideli kalnai, kiekvienas kitas 2 kartus smulkesnis ir 2 kartus žemesnis
	//(kalvos, kauburiai...). Kaip tikras reljefas: iš toli - kalnai, iš arti - nelygumai ant jų. Rezultatas 0..1
	public float Fractal(float x, float z, int octaves)
	{
		if (octaves < 1)
		{
			throw new ArgumentException("At least one octave is needed");
		}

		float sum = 0;
		float amplitude = 1;
		float frequency = 1;
		float totalAmplitude = 0;
		for (int i = 0; i < octaves; i++)
		{
			//+i*17.3 - kiekviena oktava paslenkama, kad jų tinkleliai nesutaptų ir neišryškėtų "langeliai"
			sum += Value(x * frequency + i * 17.3f, z * frequency + i * 17.3f) * amplitude;
			totalAmplitude += amplitude;
			amplitude *= 0.5f;
			frequency *= 2;
		}
		return sum / totalAmplitude;
	}

	//vietoj tiesinio perėjimo - "smoothstep": kreivė 3t²-2t³, kurios nuolydis tinklelio taškuose 0.
	//be jo tinklelio linijose matytųsi lūžiai (kaip ant stogo)
	public static float Smooth(float t)
	{
		return t * t * (3 - 2 * t);
	}

	private static float Lerp(float a, float b, float t)
	{
		return a + (b - a) * t;
	}
}
