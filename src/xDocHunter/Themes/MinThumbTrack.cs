using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace xDocHunter.Themes;

/// <summary>
/// A WPF <see cref="Track"/> whose thumb never shrinks below <see cref="MinThumbLength"/>
/// (capped to 45% of available track length), preventing WPF's default ~8.5px floor
/// from clipping rounded scrollbar thumbs in half on large tables or trees.
/// </summary>
public sealed class MinThumbTrack : Track
{
    public double MinThumbLength
    {
        get => (double)GetValue(MinThumbLengthProperty);
        set => SetValue(MinThumbLengthProperty, value);
    }

    public static readonly DependencyProperty MinThumbLengthProperty =
        DependencyProperty.Register(
            nameof(MinThumbLength),
            typeof(double),
            typeof(MinThumbTrack),
            new FrameworkPropertyMetadata(
                28.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange,
                OnLayoutConstraintChanged));

    private double _lastTrackLength;

    static MinThumbTrack()
    {
        ViewportSizeProperty.OverrideMetadata(
            typeof(MinThumbTrack),
            new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsArrange, null, CoerceViewportSize));

        MinimumProperty.OverrideMetadata(
            typeof(MinThumbTrack),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsArrange, OnLayoutConstraintChanged));

        MaximumProperty.OverrideMetadata(
            typeof(MinThumbTrack),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsArrange, OnLayoutConstraintChanged));
    }

    private static void OnLayoutConstraintChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(ViewportSizeProperty);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        UpdateTrackLength(availableSize);
        return base.MeasureOverride(availableSize);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        UpdateTrackLength(arrangeSize);
        return base.ArrangeOverride(arrangeSize);
    }

    private void UpdateTrackLength(Size size)
    {
        var len = Orientation == Orientation.Vertical ? size.Height : size.Width;
        if (!double.IsNaN(len) && !double.IsInfinity(len) && len > 0 && Math.Abs(len - _lastTrackLength) > 0.5)
        {
            _lastTrackLength = len;
            CoerceValue(ViewportSizeProperty);
        }
    }

    private static object CoerceViewportSize(DependencyObject d, object baseValue)
    {
        var track = (MinThumbTrack)d;
        var viewport = (double)baseValue;
        if (double.IsNaN(viewport) || viewport <= 0)
            return baseValue;

        var trackLen = track._lastTrackLength;
        if (trackLen <= 2)
            return baseValue;

        var range = track.Maximum - track.Minimum;
        if (range <= 0)
            return baseValue;

        var targetMin = Math.Min(track.MinThumbLength, trackLen * 0.45);
        if (targetMin <= 0 || targetMin >= trackLen)
            return baseValue;

        var naturalThumbLen = trackLen * viewport / (range + viewport);
        if (naturalThumbLen >= targetMin)
            return baseValue;

        return range * targetMin / (trackLen - targetMin);
    }
}
