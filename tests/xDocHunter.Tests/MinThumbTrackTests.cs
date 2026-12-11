using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using xDocHunter.Themes;
using Xunit;

namespace xDocHunter.Tests;

public class MinThumbTrackTests
{
    [Fact]
    public void LargeList_EnforcesMinimumThumbHeightWithoutOverlapAndTracksFullRange()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var track = new MinThumbTrack
                {
                    Orientation = Orientation.Vertical,
                    IsDirectionReversed = true,
                    Minimum = 0,
                    Maximum = 2393,
                    ViewportSize = 9,
                    MinThumbLength = 28,
                    Thumb = new Thumb(),
                    DecreaseRepeatButton = new RepeatButton(),
                    IncreaseRepeatButton = new RepeatButton()
                };

                track.Measure(new Size(12, 304));
                track.Arrange(new Rect(0, 0, 12, 304));
                track.UpdateLayout();

                Assert.Equal(28, track.Thumb.ActualHeight, 1);
                Assert.Equal(276, track.IncreaseRepeatButton.ActualHeight, 1);
                Assert.Equal(2393, track.ValueFromDistance(0, 304 - 28), 2);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            throw failure;
    }

    [Fact]
    public void SmallTrack_CapsMinimumThumbProportionally()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var track = new MinThumbTrack
                {
                    Orientation = Orientation.Horizontal,
                    Minimum = 0,
                    Maximum = 1000,
                    ViewportSize = 10,
                    MinThumbLength = 28,
                    Thumb = new Thumb(),
                    DecreaseRepeatButton = new RepeatButton(),
                    IncreaseRepeatButton = new RepeatButton()
                };

                track.Measure(new Size(40, 12));
                track.Arrange(new Rect(0, 0, 40, 12));
                track.UpdateLayout();

                Assert.Equal(18, track.Thumb.ActualWidth, 1); // 45% of 40px
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            throw failure;
    }
}
