namespace FlightGame;

//žaidimo veiksmai. Žaidimas klausia "ar spaudžiamas PitchUp?", o ne "ar spaudžiamas rodyklė žemyn?".
//kuris klavišas kuriam veiksmui - sprendžia langas (GameWindow.ToGameKey). Taip žaidimo logika nepriklauso nuo WinForms
public enum GameKey
{
	PitchUp,
	PitchDown,
	RollLeft,
	RollRight,
	YawLeft,
	YawRight,
	ThrottleUp,
	ThrottleDown,
	SwitchCamera,
	Restart,
	Pause
}

//klaviatūros būsena. Langas praneša apie paspaudimus ir atleidimus, žaidimas klausia būsenos
public class Input
{
	private readonly HashSet<GameKey> down = new HashSet<GameKey>();    //laikomi nuspaudus dabar
	private readonly HashSet<GameKey> pressed = new HashSet<GameKey>(); //paspausti nuo praeito žingsnio

	public void Press(GameKey key)
	{
		//laikant klavišą Windows kartoja KeyDown (kaip rašant tekstą). Naujas paspaudimas - tik jei klavišas dar nebuvo nuspaustas
		if (down.Add(key))
		{
			pressed.Add(key);
		}
	}

	public void Release(GameKey key)
	{
		down.Remove(key);
	}

	//langas prarado fokusą (pvz., Alt+Tab): KeyUp įvykis atiteks kitai programai, todėl klavišai "užstrigtų" nuspausti
	public void ReleaseAll()
	{
		down.Clear();
		pressed.Clear();
	}

	//ar klavišas laikomas - tolygiam judėjimui
	public bool IsDown(GameKey key)
	{
		return down.Contains(key);
	}

	//ar klavišas ką tik paspaustas - vienkartiniams veiksmams (pauzė, kameros keitimas)
	public bool WasPressed(GameKey key)
	{
		return pressed.Contains(key);
	}

	//kviečiama po kiekvieno žaidimo žingsnio: paspaudimą pamato tik vienas žingsnis.
	//jei per kadrą žingsnių nebuvo, paspaudimas išlieka iki kito žingsnio ir nepasimeta
	public void EndStep()
	{
		pressed.Clear();
	}
}
