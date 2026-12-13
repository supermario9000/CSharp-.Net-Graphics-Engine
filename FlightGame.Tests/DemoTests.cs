using FlightGame;

namespace FlightGame.Tests;

public class GameDemoTests
{
	[Fact]
	public void DemoPageContainsEveryStage()
	{
		//visas puslapis laikiname aplanke. Modelio nėra - tada modelio paveikslėliai praleidžiami, o visa kita sukuriama
		string folder = Path.Combine(Path.GetTempPath(), "skrydis_demo_" + Guid.NewGuid().ToString("N"));
		try
		{
			GameDemo.Run(folder, Path.Combine(folder, "nera.obj"));
			string page = File.ReadAllText(Path.Combine(folder, "index.html"));

			Assert.Contains("1. Linijos", page);
			Assert.Contains("8. Langas ir žaidimo ciklas", page);
			Assert.Contains("9. Sugeneruota sala", page);
			Assert.Contains("10. Lėktuvas ir skrydžio fizika", page);
			Assert.Contains("11. Skrydis", page);
			Assert.Contains("Kūrimo eiga", page);
			Assert.Contains("Pabaigoje lėktuvas skrenda toliau", page); //įrašytas skrydis nesibaigia katastrofa
			Assert.True(File.Exists(Path.Combine(folder, "10_grafikas.png")));
			Assert.True(File.Exists(Path.Combine(folder, "11_kadras_000.png")));

			//kiekvienas puslapyje minimas paveikslėlis tikrai sukurtas
			foreach (string part in page.Split("src=\"").Skip(1))
			{
				string file = part.Substring(0, part.IndexOf('"'));
				Assert.True(File.Exists(Path.Combine(folder, file)), "Missing " + file);
			}
		}
		finally
		{
			if (Directory.Exists(folder))
			{
				Directory.Delete(folder, true);
			}
		}
	}
}
