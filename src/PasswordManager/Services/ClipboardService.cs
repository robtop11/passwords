using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace PasswordManager.Services;

internal sealed class ClipboardService : IDisposable
{
    private readonly DispatcherTimer _timer = new();
    private DataObject? _copiedData;

    public ClipboardService()
    {
        _timer.Tick += (_, _) => Clear();
    }

    public void Copy(string text, int seconds)
    {
        var data = new DataObject(DataFormats.UnicodeText, text);
        data.SetData("ExcludeClipboardContentFromMonitorProcessing", new MemoryStream([1, 0, 0, 0]));
        Clipboard.SetDataObject(data, copy: false);
        _copiedData = data;
        _timer.Stop();
        _timer.Interval = TimeSpan.FromSeconds(seconds);
        _timer.Start();
    }

    public void Clear()
    {
        _timer.Stop();
        if (_copiedData is null)
        {
            return;
        }

        try
        {
            var sequence = GetClipboardSequenceNumber();
            // Если пользователь уже скопировал другой текст, оставляем его в буфере.
            if (!Clipboard.IsCurrent(_copiedData))
            {
                _copiedData = null;
                return;
            }
            if (OpenClipboard(IntPtr.Zero))
            {
                try
                {
                    // При смене содержимого после проверки владельца повторяем проверку.
                    if (sequence == GetClipboardSequenceNumber() && EmptyClipboard())
                    {
                        _copiedData = null;
                        return;
                    }
                }
                finally
                {
                    CloseClipboard();
                }
            }
        }
        catch (ExternalException)
        {
            // Буфер может быть временно занят другой программой.
        }

        _timer.Interval = TimeSpan.FromMilliseconds(250);
        _timer.Start();
    }

    public void Dispose()
    {
        Clear();
        _timer.Stop();
        _copiedData = null;
    }

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll")]
    private static extern bool OpenClipboard(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();
}
