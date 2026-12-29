using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace AutoArchiveNext.Games;

public sealed partial class GameServices
{
    private Task<byte[]?>? capturing;

    public bool IsRunning(string exe)
    {
        using var game = FindGame(exe);
        return game != null;
    }

    private static Process? FindGame(string exe)
    {
        if (!Path.IsPathFullyQualified(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            return null;

        var path = Path.GetFullPath(exe);
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path)))
        {
            try
            {
                if (string.Equals(process.MainModule?.FileName, path, StringComparison.OrdinalIgnoreCase))
                    return process;
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                // 无法读取完整路径的进程不参与匹配。
            }
            process.Dispose();
        }
        return null;
    }

    public byte[]? Capture(string exe)
    {
        // PrintWindow 由游戏处理。游戏无响应时让备份继续，避免堆积截图请求。
        if (capturing is { IsCompleted: false })
            return null;
        var shot = capturing = Task.Run(() => CaptureClient(exe));
        try
        {
            return shot.Wait(800) ? shot.Result : null;
        }
        catch (AggregateException ex)
        {
            Trace.TraceWarning("获取游戏窗口画面失败，已跳过截图。{0}", ex.GetBaseException().Message);
            return null;
        }
    }

    private static byte[]? CaptureClient(string exe)
    {
        using var game = FindGame(exe);
        var window = game?.MainWindowHandle ?? 0;
        if (window == 0 || IsIconic(window) || !GetClientRect(window, out var bounds)
            || bounds.Width <= 0 || bounds.Height <= 0)
            return null;

        using var frame = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(frame))
        {
            var dc = graphics.GetHdc();
            try
            {
                const uint PW_CLIENTONLY = 1, PW_RENDERFULLCONTENT = 2;
                if (!PrintWindow(window, dc, PW_CLIENTONLY | PW_RENDERFULLCONTENT))
                    return null;
            }
            finally
            {
                graphics.ReleaseHdc(dc);
            }
        }
        if (IsBlack(frame))
            return null;

        // 回放只需要预览图，避免每次定时备份都保存一张原尺寸的高分屏截图。
        double scale = Math.Min(1600d / frame.Width, 900d / frame.Height);
        using var preview = scale < 1
            ? new Bitmap(frame, Math.Max(1, (int)(frame.Width * scale)), Math.Max(1, (int)(frame.Height * scale)))
            : null;
        using var stream = new MemoryStream();
        (preview ?? frame).Save(stream, ImageFormat.Jpeg);
        return stream.ToArray();
    }

    private static bool IsBlack(Bitmap frame)
    {
        for (int y = 1; y < 18; y += 2)
            for (int x = 1; x < 32; x += 2)
            {
                var pixel = frame.GetPixel(x * frame.Width / 32, y * frame.Height / 18);
                if (pixel.R > 8 || pixel.G > 8 || pixel.B > 8)
                    return false;
            }
        return true;
    }

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(nint window, out Rectangle bounds);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(nint window, nint dc, uint flags);
}
