using System.Numerics;

public class ModelTests
{
	private const string Corners = "v 0 1 0\nv -1 -1 0\nv 1 -1 0\n";

	[Fact]
	public void Single_triangle_loads()
	{
		Model model = Load("# comment\n\n" + Corners + "f 1 2 3\n");

		Assert.Equal(3, model.NVerts());
		Assert.Equal(1, model.NFaces());
		Assert.Equal(new Vector3(0, 1, 0), model.Vert(0, 0));
		Assert.Equal(new Vector3(-1, -1, 0), model.Vert(0, 1));
		Assert.Equal(new Vector3(1, -1, 0), model.Vert(0, 2));
	}

	[Theory]
	[InlineData("f 1/1 2/2 3/3")]
	[InlineData("f 1/1/1 2/2/2 3/3/3")]
	[InlineData("f 1//1 2//2 3//3")]
	[InlineData("f -3 -2 -1")] //neigiami skaičiuojami nuo galo
	public void All_ways_to_write_a_face_work(string face)
	{
		Model model = Load("vn 0 0 1\nvt 0 0\nvt 1 0\nvt 0 1\n" + Corners + face);

		Assert.Equal(new Vector3(0, 1, 0), model.Vert(0, 0));
		Assert.Equal(new Vector3(1, -1, 0), model.Vert(0, 2));
	}

	[Fact]
	public void Loaded_triangle_is_drawn()
	{
		Image img = ImageAssert.NewImage(101, 101);
		Wireframe.DrawModel(img, Load(Corners + "f 1 2 3"), Matrix4x4.Identity, new Camera(new Vector3(0, 0, 2), Vector3.Zero, 90), Colors.Red);

		Assert.Equal(Colors.Red, img.GetPixel(50, 25)); //viršūnė
		Assert.Equal(Colors.Red, img.GetPixel(25, 75)); //kairys kampas
		Assert.Equal(Colors.Red, img.GetPixel(75, 75)); //dešinys kampas
	}

	[Theory]
	[InlineData("v 1 2", 4)]
	[InlineData("v 1 abc 3", 4)]
	[InlineData("v 1 NaN 3", 4)]
	[InlineData("f 1 2", 4)]
	[InlineData("f 1 2 3 1", 4)] //keturkampis
	[InlineData("f 1 2 x", 4)]
	[InlineData("f 1 2 0", 4)] //skaičiuojama nuo 1
	[InlineData("f 1 2 4", 4)] //tokios viršūnės nėra
	[InlineData("f 1 2 -4", 4)]
	public void Malformed_line_gives_an_error_with_the_line_number(string badLine, int lineNumber)
	{
		InvalidDataException e = Assert.Throws<InvalidDataException>(() => Load(Corners + badLine));

		Assert.Contains("line " + lineNumber, e.Message);
		Assert.Contains(badLine, e.Message);
	}

	[Fact]
	public void File_without_triangles_is_rejected()
	{
		Assert.Throws<InvalidDataException>(() => Load(Corners));
	}

	private static Model Load(string text)
	{
		string path = Path.GetTempFileName();
		try
		{
			File.WriteAllText(path, text);
			return new Model(path);
		}
		finally
		{
			File.Delete(path);
		}
	}
}
