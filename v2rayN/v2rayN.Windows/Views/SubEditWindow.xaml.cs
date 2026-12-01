namespace v2rayN.Views;

public partial class SubEditWindow
{
    private static readonly int[] _intervals = [0, 60, 180, 360, 720, 1440];
    private readonly List<int> _options = [.. _intervals];

    public SubEditWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => txtRemarks.Focus();

        this.WhenActivated(disposables =>
        {
            this.Bind(ViewModel, vm => vm.SelectedSource.Remarks, v => v.txtRemarks.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource.Url, v => v.txtUrl.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource.Enabled, v => v.togEnable.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource.UserAgent, v => v.txtUserAgent.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource.Sort, v => v.txtSort.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource.Filter, v => v.txtFilter.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SaveCmd, v => v.btnSave).DisposeWith(disposables);

            var source = ViewModel.SelectedSource;
            txtTitle.Text = source?.Remarks.IsNullOrEmpty() != false ? "New subscription" : source.Remarks;
            var current = source?.AutoUpdateInterval ?? 0;
            if (!_options.Contains(current))
            {
                _options.Add(current);
            }
            var conv = new Converters.IntervalConverter();
            cmbAutoUpdate.ItemsSource = _options.Select(m => conv.Convert(m, typeof(string), null!, CultureInfo.CurrentCulture)).ToList();
            cmbAutoUpdate.SelectedIndex = _options.IndexOf(current);
            cmbAutoUpdate.SelectionChanged += (_, _) =>
            {
                if (cmbAutoUpdate.SelectedIndex >= 0 && ViewModel?.SelectedSource != null)
                {
                    ViewModel.SelectedSource.AutoUpdateInterval = _options[cmbAutoUpdate.SelectedIndex];
                }
            };
        });
    }
}
