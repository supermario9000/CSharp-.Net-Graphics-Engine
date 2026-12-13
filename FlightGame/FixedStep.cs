namespace FlightGame;

//fiksuotas žingsnis: žaidimo logika (judėjimas, vėliau - fizika) visada skaičiuojama vienodais laiko tarpais,
//pvz., 60 kartų per sekundę, nesvarbu, kiek kadrų per sekundę spėja nupiešti kompiuteris.
//lėtas kompiuteris per vieną kadrą padaro kelis žingsnius, greitas - kartais nė vieno.
//taip lėktuvas skrenda vienodai visur, o fizika neišsiderina nuo per didelio ar per mažo dt
public class FixedStep
{
	public readonly double StepSeconds;   //vieno žingsnio trukmė
	public readonly int MaxStepsPerFrame; //apsauga nuo "mirties spiralės"

	private double accumulated; //laikas, kuris praėjo, bet dar nepaverstas žingsniais

	public FixedStep(double stepSeconds, int maxStepsPerFrame = 5)
	{
		if (!(stepSeconds > 0))
		{
			throw new ArgumentException("The step must be longer than 0 seconds");
		}
		if (maxStepsPerFrame < 1)
		{
			throw new ArgumentException("At least one step per frame must be allowed");
		}
		StepSeconds = stepSeconds;
		MaxStepsPerFrame = maxStepsPerFrame;
	}

	//kiek laiko liko iki kito žingsnio, kaip dalis žingsnio (0..1). Pravers, jei reikės tolygesnio judesio tarp žingsnių
	public double Leftover()
	{
		return accumulated / StepSeconds;
	}

	//praėjo elapsedSeconds nuo praeito kadro. Grąžina, kiek žingsnių dabar reikia padaryti
	public int Advance(double elapsedSeconds)
	{
		if (!(elapsedSeconds >= 0))
		{
			throw new ArgumentException("Elapsed time cannot be negative");
		}

		accumulated += elapsedSeconds;
		int steps = (int)(accumulated / StepSeconds);

		//"mirties spiralė": jei vienas žingsnis užtrunka ilgiau nei StepSeconds, kitam kadrui reikia dar daugiau žingsnių,
		//tada dar daugiau... ir žaidimas sustingsta. Todėl žingsnių skaičius ribojamas, o likęs laikas išmetamas -
		//žaidimas tiesiog trumpam sulėtėja. Taip pat nutinka, kai langas tempiamas pele ir ciklas kurį laiką stovi
		if (steps > MaxStepsPerFrame)
		{
			accumulated = 0;
			return MaxStepsPerFrame;
		}

		accumulated -= steps * StepSeconds;
		return steps;
	}
}
