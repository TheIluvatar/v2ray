using System.IO;
using System.Windows.Media.Imaging;
using FlashCap;

namespace v2rayN.Views;

/// <summary>
/// Webcam QR scanner. Opens the first available camera, shows a live preview and decodes
/// frames (at most ~3 per second) until a QR code is read, then closes with <see cref="Result"/>.
/// </summary>
public partial class CameraScanWindow
{
    private CaptureDevice? _device;
    private long _lastDecodeTicks;
    private int _decoding;
    private volatile bool _done;

    /// <summary>Decoded QR text, or null if cancelled / no camera.</summary>
    public string? Result { get; private set; }

    public CameraScanWindow()
    {
        InitializeComponent();
        btnCancel.Click += (_, _) => Close();
        Loaded += async (_, _) => await StartAsync();
        Closing += async (_, _) => await StopAsync();
    }

    private async Task StartAsync()
    {
        try
        {
            var descriptor = new CaptureDevices().EnumerateDescriptors()
                .FirstOrDefault(d => d.Characteristics.Any(c => c.PixelFormat != PixelFormats.Unknown));
            if (descriptor == null)
            {
                txtStatus.Text = "No camera found. Connect a webcam, or show the QR code on your screen and scan again.";
                return;
            }

            // Prefer about 640x480: plenty for QR codes and fast to decode.
            var ch = descriptor.Characteristics
                .Where(c => c.PixelFormat != PixelFormats.Unknown)
                .OrderBy(c => Math.Abs((c.Width * c.Height) - (640 * 480)))
                .First();

            _device = await descriptor.OpenAsync(ch, OnFrame);
            await _device.StartAsync();
            txtStatus.Text = string.Empty;
            pnlStatus.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("CameraScan", ex);
            txtStatus.Text = "Couldn't open the camera. It may be in use by another app, or blocked in Windows camera privacy settings.";
        }
    }

    private void OnFrame(PixelBufferScope scope)
    {
        if (_done)
        {
            return;
        }
        var image = scope.Buffer.CopyImage();
        var now = DateTime.UtcNow.Ticks;

        // Preview every frame.
        Dispatcher.BeginInvoke(() => ShowPreview(image));

        // Decode at most every 300 ms, one frame at a time.
        if (now - Interlocked.Read(ref _lastDecodeTicks) < TimeSpan.FromMilliseconds(300).Ticks
            || Interlocked.Exchange(ref _decoding, 1) == 1)
        {
            return;
        }
        Interlocked.Exchange(ref _lastDecodeTicks, now);
        Task.Run(() =>
        {
            try
            {
                var text = QRCodeUtils.ParseBarcode(image);
                if (!text.IsNullOrEmpty() && !_done)
                {
                    _done = true;
                    Dispatcher.BeginInvoke(() =>
                    {
                        Result = text;
                        Close();
                    });
                }
            }
            catch
            {
                // a bad frame is fine; try the next one
            }
            finally
            {
                Interlocked.Exchange(ref _decoding, 0);
            }
        });
    }

    private void ShowPreview(byte[] image)
    {
        try
        {
            using var ms = new MemoryStream(image);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();
            imgPreview.Source = bmp;
        }
        catch
        {
            // ignore frames WPF can't decode
        }
    }

    private async Task StopAsync()
    {
        _done = true;
        var device = _device;
        _device = null;
        if (device == null)
        {
            return;
        }
        try
        {
            await device.StopAsync();
            device.Dispose();
        }
        catch (Exception ex)
        {
            Logging.SaveLog("CameraScan", ex);
        }
    }
}
