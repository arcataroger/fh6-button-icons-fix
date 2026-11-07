using Fh6ButtonIconsFix.Core.Builder;

namespace Fh6ButtonIconsFix.Core.Tests.Builder;

public class InputCaptureTests
{
    private static InputState Buttons(params int[] numbers) => new(new HashSet<int>(numbers), PovDirection.None);

    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void Hold_CapturesAfterTheStableTime()
    {
        var capture = new InputCapture();
        Assert.Null(capture.Update(Buttons(3), Ms(0)));
        Assert.Null(capture.Update(Buttons(3), Ms(100)));
        Assert.Equal(new ButtonInput(3), capture.Update(Buttons(3), Ms(150)));
    }

    [Fact]
    public void Hold_IsCapturedOncePerPress()
    {
        var capture = new InputCapture();
        capture.Update(Buttons(3), Ms(0));
        Assert.NotNull(capture.Update(Buttons(3), Ms(200)));
        Assert.Null(capture.Update(Buttons(3), Ms(400)));
        Assert.Null(capture.Update(Buttons(), Ms(500)));
        capture.Update(Buttons(3), Ms(600));
        Assert.Equal(new ButtonInput(3), capture.Update(Buttons(3), Ms(800)));
    }

    [Fact]
    public void Tap_CapturesOnReleaseWhenShorterThanStableTime()
    {
        var capture = new InputCapture();
        Assert.Null(capture.Update(Buttons(20), Ms(0)));
        Assert.Null(capture.Update(Buttons(20), Ms(40)));
        Assert.Equal(new ButtonInput(20), capture.Update(Buttons(), Ms(80)));
        Assert.Null(capture.Update(Buttons(), Ms(120)));
    }

    [Fact]
    public void Pov_IsCapturedLikeAButton()
    {
        var capture = new InputCapture();
        var up = new InputState(new HashSet<int>(), PovDirection.Up);
        capture.Update(up, Ms(0));
        Assert.Equal(new PovInput(PovDirection.Up), capture.Update(up, Ms(160)));
    }

    [Fact]
    public void TwoInputsAtOnce_AreNotCaptured()
    {
        var capture = new InputCapture();
        Assert.Null(capture.Update(Buttons(1, 2), Ms(0)));
        Assert.Null(capture.Update(Buttons(1, 2), Ms(300)));
        Assert.Null(capture.Update(Buttons(), Ms(350)));
    }

    [Fact]
    public void ShifterBounce_CapturesOnlyTheFinalStableGear()
    {
        var capture = new InputCapture();
        var captured = new List<CapturedInput>();

        void Feed(int ms, params int[] buttons)
        {
            if (capture.Update(Buttons(buttons), Ms(ms)) is { } input)
                captured.Add(input);
        }

        // Gear 13 settles and is captured.
        Feed(0, 13);
        Feed(200, 13);
        Assert.Equal([new ButtonInput(13)], captured);

        // The shifter moves: 13 up, 15 down, 13 down, 15 up, 13 up, then 14 stays.
        Feed(300);
        Feed(310, 15);
        Feed(320, 13, 15);
        Feed(330, 13);
        Feed(340);
        Feed(350, 14);
        Assert.Single(captured);
        Feed(520, 14);

        Assert.Equal([new ButtonInput(13), new ButtonInput(14)], captured);
    }

    [Fact]
    public void ABriefBounceInputIsNotATap()
    {
        var capture = new InputCapture();
        Assert.Null(capture.Update(Buttons(13), Ms(0)));
        Assert.Null(capture.Update(Buttons(13, 15), Ms(10)));
        Assert.Null(capture.Update(Buttons(15), Ms(20)));
        Assert.Null(capture.Update(Buttons(), Ms(30)));
        Assert.Null(capture.Update(Buttons(), Ms(300)));
    }

    [Fact]
    public void CapturedInputStillHeld_IsIgnoredWhenDecidingTheOnlyInput()
    {
        var capture = new InputCapture();
        capture.Update(Buttons(13), Ms(0));
        Assert.NotNull(capture.Update(Buttons(13), Ms(200)));
        Assert.Null(capture.Update(Buttons(13, 14), Ms(300)));
        Assert.Equal(new ButtonInput(14), capture.Update(Buttons(13, 14), Ms(450)));
    }

    [Fact]
    public void InputHeldAtReset_IsNotCaptured_UntilReleasedAndPressedAgain()
    {
        var capture = new InputCapture();
        capture.Reset(Buttons(13));
        Assert.Null(capture.Update(Buttons(13), Ms(0)));
        Assert.Null(capture.Update(Buttons(13), Ms(500)));
        Assert.Null(capture.Update(Buttons(), Ms(600)));
        capture.Update(Buttons(13), Ms(700));
        Assert.Equal(new ButtonInput(13), capture.Update(Buttons(13), Ms(900)));
    }

    [Fact]
    public void Reset_ForgetsAPartialPress()
    {
        var capture = new InputCapture();
        capture.Update(Buttons(5), Ms(0));
        capture.Reset(Buttons(5));
        Assert.Null(capture.Update(Buttons(5), Ms(10)));
        Assert.Null(capture.Update(Buttons(), Ms(20)));
    }
}
