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
        var t = new Trigger();
        Check(t.Ready(true, false, 0, 500));
        Check(!t.Ready(true, false, 600, 500));
        Check(!t.Ready(false, false, 700, 500));
        Check(t.Ready(true, false, 800, 500));
        Check(!t.Ready(true, true, 900, 500));
        Check(t.Ready(true, true, 1300, 500));
        Console.WriteLine("Pixel matching and trigger tests passed.");
    }
}

