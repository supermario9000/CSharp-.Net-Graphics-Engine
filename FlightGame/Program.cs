namespace FlightGame;

public static class Program
{
	//[STAThread] - langų sistema reikalauja, kad visi langai gyventų vienoje gijoje ("single-threaded apartment").
	//be šito kai kurie Windows dalykai (pvz., iškarpinė, failų dialogai) neveiktų
	[STAThread]
	public static int Main(string[] args)
	{
		//"demo" - be lango sukuria demonstracinį puslapį (branduolio ir žaidimo dalys): dotnet run --project FlightGame -c Release -- demo [kelias iki .obj]
		if (args.Length > 0 && args[0] == "demo")
		{
			//WinExe neturi konsolės. Prisijungiama prie terminalo, iš kurio paleista, kad matytųsi eiga
			NativeMethods.AttachConsole(NativeMethods.AttachParentProcess);
			string modelPath = Demo.DefaultModelPath;
			if (args.Length > 1)
			{
				modelPath = args[1];
			}
			try
			{
				GameDemo.Run("Demo", modelPath);
				return 0;
			}
			catch (Exception e)
			{
				Console.Error.WriteLine("Demonstracija sustojo dėl klaidos:\n" + e);
				return 1;
			}
		}

		//WinForms nustatymai: ryškumo (DPI) režimas, šriftai, vizualinis stilius
		ApplicationConfiguration.Initialize();

		//klaidos, įvykusios lango įvykiuose (piešiant, paspaudus klavišą), išmetamos iš Application.Run,
		//o ne parodomos standartiniame WinForms lange "tęsti / išeiti". Tada jas pagauna žemiau esantis catch
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);

		try
		{
			using GameWindow window = new GameWindow();
			Application.Run(window); //čia programa "gyvena", kol langas uždaromas
			return 0;
		}
		catch (Exception e)
		{
			//WinExe neturi konsolės, todėl klaida parodoma lange. Be to įrašoma į stderr - matosi paleidus iš terminalo
			Console.Error.WriteLine(e);
			MessageBox.Show("Žaidimas sustojo dėl klaidos:\n\n" + e.Message, "Skrydis - klaida", MessageBoxButtons.OK, MessageBoxIcon.Error);
			return 1;
		}
	}
}
