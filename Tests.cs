using System;
using System.Drawing;

class Tests
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Assertion failed");
    }

    static void Main()
    {
        Check(Desktop.InputSize == (IntPtr.Size == 8 ? 40 : 28));
        using (var image = new Bitmap(9, 5))
        {
            Color target = Color.FromArgb(255, 2, 70);
            Check(Scanner.Find(image, target, 0) == null);
            image.SetPixel(8, 4, target);
            Check(Scanner.Find(image, target, 0) == new Point(8, 4));
            image.SetPixel(4, 2, Color.FromArgb(250, 7, 65));
            Check(Scanner.Find(image, target, 4) == new Point(8, 4));
            Check(Scanner.Find(image, target, 5) == new Point(4, 2));
        }
        Check(Desktop.Step(0)==0 && Desktop.Step(-1)==-1 && Desktop.Step(600)==96);
        for(int i=0;i<3840;i++)
            Check(Desktop.Normalise(i,3840)*3840/65536==i);
        var start = new Point(100, -80);
        var end = new Point(-100, 40);
        Check(Desktop.Interpolate(start,end,0,300)==start);
        Check(Desktop.Interpolate(start,end,150,300)==new Point(0,-20));
        Check(Desktop.Interpolate(start,end,335,300)==end);
        var t = new Trigger();
        Check(t.Ready(true, false, 0, 500));
        Check(!t.Ready(true, false, 600, 500));
        Check(!t.Ready(false, false, 700, 500));
        Check(t.Ready(true, false, 800, 500));
        Check(!t.Ready(true, true, 900, 500));
        Check(t.Ready(true, true, 1300, 500));
        t.Completed(1800,500);
        Check(!t.Ready(true,true,2200,500));
        var fast = new Trigger();
        Check(fast.Ready(true,true,0,0));
        fast.Completed(10,0);
        Check(fast.Ready(true,true,10,0));
        fast.Completed(10,25);
        Check(!fast.Ready(true,true,34,25));
        Check(fast.Ready(true,true,35,25));
        Console.WriteLine("Pixel matching and trigger tests passed.");
    }
}
