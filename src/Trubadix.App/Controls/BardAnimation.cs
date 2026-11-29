using Microsoft.UI;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace Trubadix.App.Controls;

public sealed partial class BardAnimation : Grid
{
    private const int PixelSize = 9;
    private static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(220);
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(2000);

    private readonly Rectangle[][] pixels = [.. Enumerable.Range(0, BardFrames.Size).Select(_ => new Rectangle[BardFrames.Size])];
    private readonly Dictionary<char, SolidColorBrush> brushes;
    private readonly DispatcherTimer timer = new() { Interval = FrameTime };
    private int frame;
    private TimeSpan elapsed;

    public BardAnimation()
    {
        this.brushes = BardFrames.Palette.ToDictionary(p => p.Key, p => new SolidColorBrush(Parse(p.Value)));
        this.Background = new SolidColorBrush(Parse("#f6f1e7"));
        var canvas = new Canvas
        {
            Width = BardFrames.Size * PixelSize,
            Height = BardFrames.Size * PixelSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        for (var y = 0; y < BardFrames.Size; y++)
        {
            for (var x = 0; x < BardFrames.Size; x++)
            {
                var pixel = new Rectangle { Width = PixelSize, Height = PixelSize };
                Canvas.SetLeft(pixel, x * PixelSize);
                Canvas.SetTop(pixel, y * PixelSize);
                this.pixels[y][x] = pixel;
                canvas.Children.Add(pixel);
            }
        }

        this.Children.Add(canvas);
        this.ShowFrame(0);
        this.timer.Tick += (_, _) => this.Advance();
        this.Tapped += (_, _) => this.Finish();
    }

    public event EventHandler? Finished;

    public void Start()
    {
        this.elapsed = TimeSpan.Zero;
        this.timer.Start();
    }

    public void Finish()
    {
        this.timer.Stop();
        this.Visibility = Visibility.Collapsed;
        this.Finished?.Invoke(this, EventArgs.Empty);
    }

    private static Color Parse(string hex)
    {
        var value = Convert.ToInt32(hex[1..], 16);
        return ColorHelper.FromArgb(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    private void Advance()
    {
        this.elapsed += FrameTime;
        if (this.elapsed >= Duration)
        {
            this.Finish();
            return;
        }

        this.frame = (this.frame + 1) % BardFrames.Frames.Count;
        this.ShowFrame(this.frame);
    }

    private void ShowFrame(int index)
    {
        var rows = BardFrames.Frames[index];
        for (var y = 0; y < BardFrames.Size; y++)
        {
            for (var x = 0; x < BardFrames.Size; x++)
            {
                this.pixels[y][x].Fill = this.brushes.GetValueOrDefault(rows[y][x]);
            }
        }
    }
}
