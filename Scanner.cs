using System;
using System.Drawing;
using System.Drawing.Imaging;

// Use a one-pixel empty border so neighbouring rows never wrap into one another.
sealed class Targets
{
    readonly int stride, height;
    readonly byte[] mask;
    readonly int[] offsets;
    int[] queue = new int[1024];
    int last = -1, selected;

    public Targets(Size size)
    {
        stride = size.Width + 2;
        height = size.Height;
        mask = new byte[checked(stride*(height+2))];
        offsets = new int[]{-stride-1,-stride,-stride+1,-1,1,stride-1,stride,stride+1};
    }

    unsafe void Load(Bitmap image, Color target, int tolerance)
    {
        int w = stride-2;
        int r = target.R, g = target.G, b = target.B, range = tolerance*2;
        var data = image.LockBits(new Rectangle(0,0,w,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
        try
        {
            for (int y=0; y<height; y++)
            {
                byte* pixel = (byte*)data.Scan0 + y*data.Stride;
                int pos = (y+1)*stride+1;
                for (int x=0; x<w; x++, pixel+=4)
                    mask[pos+x] = (byte)(((uint)(pixel[2]-r+tolerance)<=range &&
                        (uint)(pixel[1]-g+tolerance)<=range &&
                        (uint)(pixel[0]-b+tolerance)<=range) ? 1 : 0);
            }
        }
        finally { image.UnlockBits(data); }
    }

    // Flood-fill a single connected patch and aim at its own centre.
    // For hollow or irregular patches, keep the click on an actual match.
    Point Centre(int seed)
    {
        int n=1, left=stride, right=0, top=seed/stride, bottom=top;
        mask[seed]=0;
        queue[0]=seed;
        for (int i=0; i<n; i++)
        {
            int index=queue[i], y=index/stride, x=index-y*stride;
            left=Math.Min(left,x);
            right=Math.Max(right,x);
            bottom=Math.Max(bottom,y);
            foreach (int offset in offsets)
            {
                int next=index+offset;
                if (mask[next]==0) continue;
                mask[next]=0;
                if (n==queue.Length) Array.Resize(ref queue, n*2);
                queue[n++]=next;
            }
        }
        Point result=Point.Empty;
        long best=long.MaxValue;
        for (int i=0; i<n; i++)
        {
            int y=queue[i]/stride, x=queue[i]-y*stride;
            long dx=2*x-left-right, dy=2*y-top-bottom;
            long distance=dx*dx+dy*dy;
            if (distance>=best) continue;
            best=distance;
            result=new Point(x-1,y-1);
            if (best==0) break;
        }
        return result;
    }

    public Point? Find(Bitmap image, Color target, int tolerance, Action<Point> preview=null)
    {
        Load(image,target,tolerance);
        Point? first=null, choice=null;
        int firstSeed=-1;
        for (int i=stride+1; i<mask.Length-stride; i++)
        {
            if (mask[i]==0) continue;
            Point centre=Centre(i);
            if (preview!=null) preview(centre);
            if (!first.HasValue) { first=centre; firstSeed=i; }
            if (i>last && !choice.HasValue)
            {
                selected=i;
                choice=centre;
                if (preview==null) break;
            }
        }
        if (!choice.HasValue) selected=firstSeed;
        return choice ?? first;
    }

    // Scans during cooldown must not skip targets.
    public void Completed() { last=selected; }
}

sealed class Scanner : IDisposable
{
    readonly Bitmap frame;
    readonly Graphics graphics;
    readonly Rectangle area;
    readonly Targets targets;

    public Scanner(Rectangle area)
    {
        this.area = area;
        targets=new Targets(area.Size);
        frame = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
        graphics = Graphics.FromImage(frame);
    }

    public Point? Scan(Color target, int tolerance)
    {
        graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
        Point? hit = targets.Find(frame, target, tolerance);
        return hit.HasValue ? Point.Add(hit.Value, new Size(area.Location)) : hit;
    }

    public void Completed() { targets.Completed(); }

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
