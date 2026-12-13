using System.Diagnostics;

namespace FlightGame;

//žaidimo langas. Jo darbas: žaidimo ciklas, klaviatūra -> Input, paruoštas kadras -> ekranas.
//pačios žaidimo logikos čia nėra - ji Game klasėje
public sealed class GameWindow : Form
{
	public const int FrameScale = 2; //pradinis lango dydis - kadras, padidintas 2 kartus

	private readonly Game game = new Game();
	private readonly Input input = new Input();
	private readonly FramePresenter presenter = new FramePresenter(Game.Width, Game.Height);
	private readonly FixedStep step = new FixedStep(Game.StepSeconds);
	private readonly FpsCounter fps = new FpsCounter();
	private readonly Stopwatch clock = Stopwatch.StartNew(); //tiksliausias .NET laikrodis
	private double lastFrameTime;

	public GameWindow()
	{
		Text = "Skrydis";
		ClientSize = new Size(Game.Width * FrameScale, Game.Height * FrameScale); //ClientSize - vidus, be rėmelio ir pavadinimo juostos
		MinimumSize = new Size(320, 200);
		StartPosition = FormStartPosition.CenterScreen;
		BackColor = Color.Black;

		//DoubleBuffered: WinForms piešia į nematomą paveikslėlį ir tik baigus parodo jį ekrane - vaizdas nemirga.
		//ResizeRedraw: keičiant lango dydį, perpiešti visą langą, ne tik naujai atsiradusią dalį
		DoubleBuffered = true;
		ResizeRedraw = true;
		KeyPreview = true;

		//Idle įvykis: Windows praneša, kad žinučių eilė ištuštėjo - programa laisva. Tada ir sukasi žaidimo ciklas
		Application.Idle += OnIdle;
	}

	//---------- žaidimo ciklas ----------

	//kol žinučių eilėje nieko nėra - piešiami kadrai. Kai tik atsiranda žinutė (klavišas, pelė, lango uždarymas),
	//ciklas grąžina valdymą WinForms, kuris ją apdoroja, o tada vėl kviečia Idle
	private void OnIdle(object? sender, EventArgs e)
	{
		while (IsApplicationIdle())
		{
			RunFrame();
		}
	}

	private static bool IsApplicationIdle()
	{
		return !NativeMethods.PeekMessage(out _, IntPtr.Zero, 0, 0, 0);
	}

	//vienas kadras: laikas -> logikos žingsniai -> piešimas -> ekranas
	private void RunFrame()
	{
		double now = clock.Elapsed.TotalSeconds;
		double elapsed = now - lastFrameTime;
		lastFrameTime = now;

		if (WindowState == FormWindowState.Minimized)
		{
			//sumažinto lango piešti nėra prasmės. Trumpai pamiegama, kad ciklas be reikalo neapkrautų procesoriaus
			Thread.Sleep(20);
			return;
		}

		int steps = step.Advance(elapsed);
		for (int i = 0; i < steps; i++)
		{
			game.Update((float)Game.StepSeconds, input);
			input.EndStep();
		}

		game.Render();
		presenter.Upload(game.Frame());

		//Refresh = Invalidate (pažymėti, kad langą reikia perpiešti) + Update (perpiešti iškart, nelaukiant eilės).
		//tai iškviečia OnPaint
		Refresh();

		if (fps.Frame(elapsed))
		{
			UpdateTitle();
		}
	}

	private void UpdateTitle()
	{
		string title = string.Format("Skrydis - {0:0} FPS, {1:0.0} ms kadrui, {2} trikampių", fps.Fps(), fps.MillisecondsPerFrame(), game.TrianglesDrawn());
		if (game.IsPaused())
		{
			title += " - PAUZĖ (P - tęsti)";
		}
		Text = title;
	}

	//---------- piešimas ----------

	protected override void OnPaint(PaintEventArgs e)
	{
		presenter.Draw(e.Graphics, ClientSize);
	}

	//fono nepiešiame: presenter vis tiek uždengia visą langą. Kitaip fonas būtų nupieštas ir iškart uždengtas - bereikalingas darbas
	protected override void OnPaintBackground(PaintEventArgs e)
	{
	}

	//---------- klaviatūra ----------

	//rodyklės įprastai perkelia fokusą tarp mygtukų ir į OnKeyDown neateina. Pasakome, kad mums jos reikalingos
	protected override bool IsInputKey(Keys keyData)
	{
		Keys key = keyData & Keys.KeyCode;
		if (key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down)
		{
			return true;
		}
		return base.IsInputKey(keyData);
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Escape)
		{
			Close();
			return;
		}
		if (TryGetGameKey(e.KeyCode, out GameKey key))
		{
			input.Press(key);
			e.Handled = true;
			e.SuppressKeyPress = true; //be šito Windows dar siųstų "simbolio" žinutę ir pyptelėtų
		}
	}

	protected override void OnKeyUp(KeyEventArgs e)
	{
		if (TryGetGameKey(e.KeyCode, out GameKey key))
		{
			input.Release(key);
			e.Handled = true;
		}
	}

	//langas nebe priekyje (Alt+Tab, paspausta kitur): klavišų atleidimo nepamatysime, todėl atleidžiame visus ir sustabdome žaidimą
	protected override void OnDeactivate(EventArgs e)
	{
		base.OnDeactivate(e);
		input.ReleaseAll();
		game.Pause();
		UpdateTitle();
	}

	//kuris klavišas kuriam veiksmui
	public static bool TryGetGameKey(Keys keyCode, out GameKey key)
	{
		switch (keyCode)
		{
			case Keys.W: key = GameKey.Forward; return true;
			case Keys.S: key = GameKey.Back; return true;
			case Keys.A: key = GameKey.Left; return true;
			case Keys.D: key = GameKey.Right; return true;
			case Keys.E: key = GameKey.Up; return true;
			case Keys.Q: key = GameKey.Down; return true;
			case Keys.Left: key = GameKey.TurnLeft; return true;
			case Keys.Right: key = GameKey.TurnRight; return true;
			case Keys.Up: key = GameKey.LookUp; return true;
			case Keys.Down: key = GameKey.LookDown; return true;
			case Keys.ShiftKey: key = GameKey.Faster; return true;
			case Keys.P: key = GameKey.Pause; return true;
		}
		key = GameKey.Forward; //out parametrui reikia reikšmės net kai klavišas nežinomas; grąžinus false ji nenaudojama
		return false;
	}

	//---------- uždarymas ----------

	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		//Application.Idle yra statinis įvykis: jei neatsisakytume, jis ir toliau kviestų jau uždaryto lango metodą
		Application.Idle -= OnIdle;
		base.OnFormClosed(e);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			presenter.Dispose();
		}
		base.Dispose(disposing);
	}
}
