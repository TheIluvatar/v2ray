namespace v2rayN.Views;

public partial class DNSSettingWindow
{
    public DNSSettingWindow()
    {
        InitializeComponent();

        cmbDirectDNS.ItemsSource = Global.DomainDirectDNSAddress;
        cmbRemoteDNS.ItemsSource = Global.DomainRemoteDNSAddress;
        cmbBootstrapDNS.ItemsSource = Global.DomainPureIPDNSAddress;

        togCustomDns.Checked += (_, _) => SetCustom(true);
        togCustomDns.Unchecked += (_, _) => SetCustom(false);

        this.WhenActivated(disposables =>
        {
            this.Bind(ViewModel, vm => vm.UseSystemHosts, v => v.togUseSystemHosts.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.FakeIP, v => v.togFakeIP.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.BlockBindingQuery, v => v.togBlockBindingQuery.IsChecked).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DirectDNS, v => v.cmbDirectDNS.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.RemoteDNS, v => v.cmbRemoteDNS.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.BootstrapDNS, v => v.cmbBootstrapDNS.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.NormalDNSCompatible, v => v.txtnormalDNSCompatible.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.NormalDNS2Compatible, v => v.txtnormalDNS2Compatible.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SaveCmd, v => v.btnSave).DisposeWith(disposables);

            togCustomDns.IsChecked = ViewModel.RayCustomDNSEnableCompatible || ViewModel.SBCustomDNSEnableCompatible;
            SetCustom(togCustomDns.IsChecked == true);
        });
    }

    private void SetCustom(bool on)
    {
        if (ViewModel != null)
        {
            ViewModel.RayCustomDNSEnableCompatible = on;
            ViewModel.SBCustomDNSEnableCompatible = on;
        }
        infoCustom.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        pnlCustom.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        pnlSimple.IsEnabled = !on;
        pnlSimple.Opacity = on ? 0.4 : 1;
    }
}
