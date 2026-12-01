namespace v2rayN.Views;

/// <summary>Figma "Share / QR code": name, QR code, link; Close and Copy link.</summary>
public partial class ShareWindow : Window
{
    public ShareWindow(string name, string url)
    {
        InitializeComponent();
        txtName.Text = name;
        txtLink.Text = url;
        txtLink.ToolTip = url;
        imgQrcode.Source = QRCodeWindowsUtils.GetQRCode(url);
        btnClose.Click += (_, _) => Close();
        btnCopy.Click += (_, _) =>
        {
            WindowsUtils.SetClipboardData(url);
            btnCopy.Content = "Copied";
        };
    }
}
