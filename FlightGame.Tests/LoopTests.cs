using FlightGame;

namespace FlightGame.Tests;

public class FixedStepTests
{
	[Fact]
	public void ExactlyOneStepOfTimeGivesOneStep()
	{
		FixedStep step = new FixedStep(0.25);
		Assert.Equal(1, step.Advance(0.25));
	}

	[Fact]
	public void ShortFramesAddUpToAStep()
	{
		//kompiuteris greitesnis už logiką: pirmi du kadrai be žingsnių, trečias jau turi žingsnį
		FixedStep step = new FixedStep(0.25);
		Assert.Equal(0, step.Advance(0.1));
		Assert.Equal(0, step.Advance(0.1));
		Assert.Equal(1, step.Advance(0.1));
		Assert.Equal(0.05 / 0.25, step.Leftover(), 9);
	}

	[Fact]
	public void LongFrameGivesSeveralSteps()
	{
		FixedStep step = new FixedStep(0.25);
		Assert.Equal(3, step.Advance(0.8));
		Assert.Equal(0.05 / 0.25, step.Leftover(), 9);
	}

	[Fact]
	public void TotalStepsMatchTotalTime()
	{
		//1000 nelygių kadrų: žingsnių iš viso turi būti tiek, kiek telpa į visą laiką
		FixedStep step = new FixedStep(1.0 / 60);
		Random random = new Random(1);
		double total = 0;
		int steps = 0;
		for (int i = 0; i < 1000; i++)
		{
			double elapsed = random.NextDouble() * 0.04;
			total += elapsed;
			steps += step.Advance(elapsed);
		}
		Assert.Equal((int)(total * 60), steps);
	}

	[Fact]
	public void VeryLongFrameIsLimitedAndTheRestIsDropped()
	{
		FixedStep step = new FixedStep(0.1, maxStepsPerFrame: 5);
		Assert.Equal(5, step.Advance(10));
		Assert.Equal(0, step.Leftover());
		Assert.Equal(0, step.Advance(0.05)); //likę 9.5 sekundės nebuvo "skolingi"
	}

	[Fact]
	public void ZeroTimeGivesNoSteps()
	{
		FixedStep step = new FixedStep(0.1);
		Assert.Equal(0, step.Advance(0));
	}

	[Fact]
	public void NegativeTimeIsRejected()
	{
		FixedStep step = new FixedStep(0.1);
		Assert.Throws<ArgumentException>(() => step.Advance(-0.01));
		Assert.Throws<ArgumentException>(() => step.Advance(double.NaN));
	}

	[Fact]
	public void InvalidSettingsAreRejected()
	{
		Assert.Throws<ArgumentException>(() => new FixedStep(0));
		Assert.Throws<ArgumentException>(() => new FixedStep(-1));
		Assert.Throws<ArgumentException>(() => new FixedStep(0.1, 0));
	}
}

public class FpsCounterTests
{
	[Fact]
	public void NothingIsReportedBeforeTheInterval()
	{
		FpsCounter fps = new FpsCounter(0.5);
		for (int i = 0; i < 10; i++)
		{
			Assert.False(fps.Frame(0.01));
		}
		Assert.Equal(0, fps.Fps());
	}

	[Fact]
	public void SixtyFramesPerSecondIsMeasured()
	{
		FpsCounter fps = new FpsCounter(0.5);
		bool reported = false;
		for (int i = 0; i < 31; i++)
		{
			reported = fps.Frame(1.0 / 60);
			if (reported)
			{
				break;
			}
		}
		Assert.True(reported);
		Assert.Equal(60, fps.Fps(), 6);
		Assert.Equal(1000.0 / 60, fps.MillisecondsPerFrame(), 6);
	}

	[Fact]
	public void CountingStartsAgainAfterEachReport()
	{
		FpsCounter fps = new FpsCounter(1);
		Assert.True(fps.Frame(1));   //1 kadras per sekundę
		Assert.Equal(1, fps.Fps(), 6);
		//0.125 dvejetainėje sistemoje užrašomas tiksliai. Su 0.1 dešimt kadrų duotų 0.9999999 ir sekundė dar nesueitų
		for (int i = 0; i < 7; i++)
		{
			Assert.False(fps.Frame(0.125));
		}
		Assert.True(fps.Frame(0.125)); //8 kadrai per sekundę
		Assert.Equal(8, fps.Fps(), 6);
	}

	[Fact]
	public void IntervalMustBePositive()
	{
		Assert.Throws<ArgumentException>(() => new FpsCounter(0));
	}
}

public class InputTests
{
	[Fact]
	public void PressedKeyIsDownAndJustPressed()
	{
		Input input = new Input();
		input.Press(GameKey.PitchUp);
		Assert.True(input.IsDown(GameKey.PitchUp));
		Assert.True(input.WasPressed(GameKey.PitchUp));
		Assert.False(input.IsDown(GameKey.PitchDown));
	}

	[Fact]
	public void JustPressedLastsOneStep()
	{
		Input input = new Input();
		input.Press(GameKey.Pause);
		input.EndStep();
		Assert.False(input.WasPressed(GameKey.Pause));
		Assert.True(input.IsDown(GameKey.Pause)); //vis dar laikomas
	}

	[Fact]
	public void KeyRepeatIsNotANewPress()
	{
		//laikant klavišą Windows kartoja KeyDown. Pauzė neturi įsijungti ir išsijungti kas kelias milisekundes
		Input input = new Input();
		input.Press(GameKey.Pause);
		input.EndStep();
		input.Press(GameKey.Pause);
		Assert.False(input.WasPressed(GameKey.Pause));
	}

	[Fact]
	public void PressAfterReleaseIsANewPress()
	{
		Input input = new Input();
		input.Press(GameKey.Pause);
		input.EndStep();
		input.Release(GameKey.Pause);
		input.Press(GameKey.Pause);
		Assert.True(input.WasPressed(GameKey.Pause));
	}

	[Fact]
	public void QuickTapIsNotLostBetweenSteps()
	{
		//klavišas paspaustas ir atleistas tarp dviejų žingsnių - kitas žingsnis vis tiek turi jį pamatyti
		Input input = new Input();
		input.Press(GameKey.Pause);
		input.Release(GameKey.Pause);
		Assert.True(input.WasPressed(GameKey.Pause));
		Assert.False(input.IsDown(GameKey.Pause));
	}

	[Fact]
	public void ReleaseAllClearsEverything()
	{
		Input input = new Input();
		input.Press(GameKey.PitchUp);
		input.Press(GameKey.RollLeft);
		input.ReleaseAll();
		Assert.False(input.IsDown(GameKey.PitchUp));
		Assert.False(input.IsDown(GameKey.RollLeft));
		Assert.False(input.WasPressed(GameKey.PitchUp));
	}

	[Fact]
	public void WindowKeysMapToGameKeys()
	{
		Assert.True(GameWindow.TryGetGameKey(Keys.Down, out GameKey pull));
		Assert.Equal(GameKey.PitchUp, pull); //kaip vairalazdė: į save - nosis aukštyn
		Assert.True(GameWindow.TryGetGameKey(Keys.Left, out GameKey roll));
		Assert.Equal(GameKey.RollLeft, roll);
		Assert.True(GameWindow.TryGetGameKey(Keys.W, out GameKey throttle));
		Assert.Equal(GameKey.ThrottleUp, throttle);
		Assert.True(GameWindow.TryGetGameKey(Keys.P, out GameKey pause));
		Assert.Equal(GameKey.Pause, pause);
		Assert.False(GameWindow.TryGetGameKey(Keys.F12, out _));
	}

}
