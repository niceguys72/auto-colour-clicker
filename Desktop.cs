using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Desktop
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] events, int size);

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint type;
        public Mouse mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Mouse
    {
        public int x, y;
        public uint data, flags, time;
        public UIntPtr extra;
    }

    public static void EnableScaling()
    {
        try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; }
        catch (EntryPointNotFoundException) { }
        SetProcessDPIAware();
    }

    internal static int InputSize { get { return Marshal.SizeOf(typeof(Input)); } }

    public static Point Interpolate(Point start, Point end, long elapsed, int duration)
    {
        double t = Math.Min(1.0, Math.Max(0.0, (double)elapsed / duration));
        double eased = t * t * (3 - 2 * t);
        return new Point(start.X + (int)Math.Round((end.X - start.X) * eased),
                         start.Y + (int)Math.Round((end.Y - start.Y) * eased));
    }

    // Windows can scale relative input according to pointer speed and acceleration.
    // Recompute the remaining distance from the live cursor on each timer tick.
    internal static int Step(int distance)
    {
        return Math.Sign(distance) * Math.Min(96, (Math.Abs(distance)+1)/2);
    }

    internal static int Normalise(int pixel, int extent)
    {
        return (int)(((long)pixel*65536 + 32768) / extent);
    }

    public static void SendMovement(Point point, bool exact)
    {
        const uint MoveFlag = 1, NoCoalesce = 0x2000, VirtualDesk = 0x4000, Absolute = 0x8000;
        var input = new Input();
        input.mouse.flags = MoveFlag | NoCoalesce;
        if (exact)
        {
            Rectangle screen = SystemInformation.VirtualScreen;
            input.mouse.flags |= VirtualDesk | Absolute;
            input.mouse.x = Normalise(point.X-screen.Left,screen.Width);
            input.mouse.y = Normalise(point.Y-screen.Top,screen.Height);
        }
        else
        {
            Point current = Cursor.Position;
            input.mouse.x = Step(point.X-current.X);
            input.mouse.y = Step(point.Y-current.Y);
            if (input.mouse.x==0 && input.mouse.y==0) return;
        }
        if (SendInput(1,new Input[]{input},InputSize)!=1)
            throw new Exception("Windows blocked mouse movement.");
    }

    public static void Move(Point point)
    {
        if (!SetCursorPos(point.X, point.Y))
            throw new Exception("Cannot move the pointer.");
    }

    public static void Act(Point p, int action, bool arrived)
    {
        if (action == 4) return;
        if (!arrived) Move(p);
        if (Cursor.Position != p)
            throw new Exception("Cannot reach target.");
        if (action == 3) return;
        uint down = action == 1 ? 8u : 2u;
        var events = new Input[action == 2 ? 4 : 2];
        for (int i = 0; i < events.Length; i++)
            events[i].mouse.flags = down << (i % 2);
        if (SendInput((uint)events.Length, events, InputSize) != events.Length)
            throw new Exception("Windows blocked the click.");
    }
}

sealed class Selector : Form
{
    readonly Bitmap snapshot;
    readonly bool picking;
    Point start, current;
    bool dragging;
    bool preview;
    readonly System.Collections.Generic.List<Point> marks=new System.Collections.Generic.List<Point>();

    public void Preview(Rectangle bounds, Color target, int tolerance)
    {
        preview=true;
        bounds.Offset(-Left,-Top);
        Area=bounds;
        using (var crop=snapshot.Clone(bounds,System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            new Targets(bounds.Size).Find(crop,target,tolerance,delegate(Point p) {
                if (marks.Count<1000) marks.Add(Point.Add(p,new Size(bounds.Location)));
            });
    }
    public Rectangle Area;
    public Color Sample;

    public Selector(bool picking)
    {
        this.picking = picking;
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        Bounds = SystemInformation.VirtualScreen;
        snapshot = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(snapshot))
            g.CopyFromScreen(Location, Point.Empty, Size);
        current = PointToClient(Cursor.Position);
        Font = new Font("Segoe UI", 11);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && snapshot != null) snapshot.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
    }

    Rectangle Selection()
    {
        return Rectangle.FromLTRB(Math.Min(start.X,current.X), Math.Min(start.Y,current.Y),
            Math.Max(start.X,current.X)+1, Math.Max(start.Y,current.Y)+1);
    }

    Point Limit(Point p)
    {
        return new Point(Math.Max(0, Math.Min(Width-1,p.X)), Math.Max(0, Math.Min(Height-1,p.Y)));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        current = Limit(e.Location);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (preview || e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; return; }
        if (e.Button != MouseButtons.Left) return;
        dragging = true;
        Capture = true;
        start = current = Limit(e.Location);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!dragging || e.Button != MouseButtons.Left) return;
        current = Limit(e.Location);
        Sample = snapshot.GetPixel(current.X,current.Y);
        Area = Selection();
        Area.Offset(Location);
        DialogResult = DialogResult.OK;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.DrawImageUnscaled(snapshot, 0, 0);
        string label = "Drag to select    ·    Esc cancels";
        if (!picking)
        {
            using (var shade = new SolidBrush(Color.FromArgb(105, 12, 18, 30)))
                g.FillRectangle(shade, ClientRectangle);
            if (preview)
            {
                Rectangle box=Area;
                g.DrawImage(snapshot,box,box,GraphicsUnit.Pixel);
                g.DrawRectangle(Pens.Aquamarine,box.X,box.Y,box.Width-1,box.Height-1);
                using (var outline=new Pen(Color.Black,4))
                using (var ring=new Pen(Color.Yellow,2))
                    foreach (Point p in marks)
                    {
                        g.DrawEllipse(outline,p.X-9,p.Y-9,18,18);
                        g.DrawEllipse(ring,p.X-9,p.Y-9,18,18);
                        g.FillRectangle(Brushes.Yellow,p.X-1,p.Y-1,3,3);
                    }
                label=(marks.Count==1000 ? "1000+" : marks.Count.ToString())+" targets   ·   Esc to close";
            }
            else if (dragging)
            {
                Rectangle r = Selection();
                g.DrawImage(snapshot,r,r,GraphicsUnit.Pixel);
                g.DrawRectangle(Pens.Aquamarine,r);
                label = r.Width + " × " + r.Height + " px    ·    Esc cancels";
            }
        }
        int w = 272, h = picking ? 126 : 42;
        var screen = RectangleToClient(Screen.FromPoint(PointToScreen(current)).Bounds);
        int x = current.X + w + 20 < screen.Right ? current.X + 18 : current.X - w - 18;
        int y = current.Y + h + 20 < screen.Bottom ? current.Y + 18 : current.Y - h - 18;
        using (var dark = new SolidBrush(Color.FromArgb(20,29,45)))
            g.FillRectangle(dark,x,y,w,h);
        if (picking)
        {
            Color c = snapshot.GetPixel(current.X,current.Y);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(snapshot,new Rectangle(x+11,y+11,104,104),
                new Rectangle(current.X-6,current.Y-6,13,13),GraphicsUnit.Pixel);
            g.DrawRectangle(Pens.Black,x+58,y+58,9,9);
            g.DrawRectangle(Pens.White,x+59,y+59,7,7);
            using (var sample = new SolidBrush(c)) g.FillRectangle(sample,x+130,y+16,116,24);
            label = "#" + (c.ToArgb() & 0xffffff).ToString("X6") + "\nClick to pick\nEsc cancels";
            x += 118;
            y += 36;
        }
        g.DrawString(label,Font,Brushes.White,x+12,y+10);
    }
}
