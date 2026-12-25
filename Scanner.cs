using System;
using System.Drawing;
using System.Drawing.Imaging;

// Reuse the capture surface across scans. Choose a real matching pixel
// nearest the centre, even when the target is hollow or disconnected.
sealed class Scanner : IDisposable
{
    readonly Bitmap frame;
    readonly Graphics graphics;
    readonly Rectangle area;

    public Scanner(Rectangle area)
    {
        this.area = area;
        frame = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
        graphics = Graphics.FromImage(frame);
    }

    public Point? Scan(Color target, int tolerance)
    {
        graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
        Point? hit = Find(frame, target, tolerance);
        return hit.HasValue ? Point.Add(hit.Value, new Size(area.Location)) : hit;
    }

    public static unsafe Point? Find(Bitmap image, Color target, int tolerance)
    {
        int w = image.Width, h = image.Height;
        int r = target.R, g = target.G, b = target.B;
        int range = tolerance * 2;
        var data = image.LockBits(new Rectangle(0, 0, w, h),
            ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        try
        {
            Point? result = null;
            long best = long.MaxValue;
            for (int y = 0; y < h; y++)
            {
                long dy = 2*y - h + 1;
                if (dy*dy >= best) continue;
                byte* pixel = (byte*)data.Scan0 + y * data.Stride;
                for (int x = 0; x < w; x++, pixel += 4)
                {
                    if ((uint)(pixel[2] - r + tolerance) > range ||
                        (uint)(pixel[1] - g + tolerance) > range ||
                        (uint)(pixel[0] - b + tolerance) > range) continue;
                    long dx = 2*x - w + 1;
                    long distance = dx*dx + dy*dy;
                    if (distance >= best) continue;
                    best = distance;
                    result = new Point(x, y);
                }
            }
            return result;
        }
        finally { image.UnlockBits(data); }
    }

    public void Dispose()
    {
        graphics.Dispose();
        frame.Dispose();
    }
}

sealed class Trigger
{
    bool latched;
    long next;
    public void Completed(long now, int delay) { next = now + delay; }

    public bool Ready(bool found, bool repeat, long now, int delay)
    {
        if (!found) latched = false;
        if (!found || (!repeat && latched) || now < next) return false;
        latched = true;
        next = now + delay;
        return true;
    }
}
