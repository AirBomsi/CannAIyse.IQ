using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

class CaptureWindow
{
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, int nFlags);
    struct RECT { public int Left, Top, Right, Bottom; }

    static int Main(string[] args)
    {
        string title = args.Length > 0 ? args[0] : "CannAlyse.io";
        string path = args.Length > 1 ? args[1] : @"C:\Users\ADOLF\Desktop\CannAlyse-Startseite-v0.2.1.png";
        Process proc = null;
        for (int i = 0; i < 20; i++)
        {
            proc = Process.GetProcesses().FirstOrDefault(p =>
                !string.IsNullOrEmpty(p.MainWindowTitle) && p.MainWindowTitle.IndexOf(title, StringComparison.OrdinalIgnoreCase) >= 0);
            if (proc != null) break;
            Thread.Sleep(500);
        }
        if (proc == null) { Console.Error.WriteLine("Window not found"); return 1; }
        IntPtr h = proc.MainWindowHandle;
        SetForegroundWindow(h);
        Thread.Sleep(1000);
        RECT rect;
        GetWindowRect(h, out rect);
        int w = rect.Right - rect.Left;
        int hgt = rect.Bottom - rect.Top;
        if (w <= 0 || hgt <= 0) { Console.Error.WriteLine("Invalid size"); return 2; }
        Bitmap bmp = new Bitmap(w, hgt);
        Graphics g = Graphics.FromImage(bmp);
        IntPtr hdc = g.GetHdc();
        PrintWindow(h, hdc, 2);
        g.ReleaseHdc(hdc);
        g.Dispose();
        bmp.Save(path, ImageFormat.Png);
        bmp.Dispose();
        Console.WriteLine(path);
        return 0;
    }
}