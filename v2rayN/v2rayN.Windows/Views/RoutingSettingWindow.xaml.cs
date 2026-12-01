namespace v2rayN.Views;

public partial class RoutingSettingWindow
{
    public RoutingSettingWindow()
    {
        InitializeComponent();

        Closing += RoutingSettingWindow_Closing;
        PreviewKeyDown += RoutingSettingWindow_PreviewKeyDown;
        lstRoutings.SelectionChanged += lstRoutings_SelectionChanged;
        btnSave.Click += (_, _) => Close();
        btnCancel.Click += (_, _) => Close();

        cmbdomainStrategy.ItemsSource = Global.DomainStrategies;
        cmbdomainStrategy4Singbox.ItemsSource = Global.DomainStrategies4Sbox;

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.RoutingItems, v => v.lstRoutings.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource, v => v.lstRoutings.SelectedItem).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DomainStrategy, v => v.cmbdomainStrategy.Text).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.DomainStrategy4Singbox, v => v.cmbdomainStrategy4Singbox.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RoutingAdvancedAddCmd, v => v.menuRoutingAdvancedAdd).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RoutingAdvancedImportRulesCmd, v => v.menuRoutingAdvancedImportRules).DisposeWith(disposables);

            ViewModel.ShowYesNoInteraction.RegisterHandler(interaction =>
            {
                interaction.SetOutput(UI.ShowYesNo(interaction.Input) != MessageBoxResult.No);
            }).DisposeWith(disposables);
        });
    }

    private void RoutingSettingWindow_Closing(object? sender, CancelEventArgs e)
    {
        // Changes save as they happen; tell the caller to reload when something changed.
        if (ViewModel?.IsModified == true)
        {
            try
            {
                DialogResult = true;
            }
            catch (InvalidOperationException)
            {
            }
        }
    }

    private void SelectRowOf(object sender)
    {
        if (sender is FrameworkElement { DataContext: RoutingItemModel item })
        {
            lstRoutings.SelectedItem = item;
        }
    }

    private void RowSetActive_Click(object sender, RoutedEventArgs e)
    {
        SelectRowOf(sender);
        ViewModel?.RoutingAdvancedSetDefault();
    }

    private void RowEdit_Click(object sender, RoutedEventArgs e)
    {
        SelectRowOf(sender);
        ViewModel?.RoutingAdvancedEditAsync(false);
    }

    private void RowDelete_Click(object sender, RoutedEventArgs e)
    {
        SelectRowOf(sender);
        ViewModel?.RoutingAdvancedRemoveAsync();
    }

    private void Row_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ViewModel?.RoutingAdvancedEditAsync(false);
    }

    private void RoutingSettingWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.A)
        {
            lstRoutings.SelectAll();
        }
        else if (Keyboard.Modifiers == ModifierKeys.None && e.Key == Key.Delete && lstRoutings.IsKeyboardFocusWithin)
        {
            ViewModel?.RoutingAdvancedRemoveAsync();
        }
    }

    private void lstRoutings_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ViewModel != null)
        {
            ViewModel.SelectedSources = lstRoutings.SelectedItems.Cast<RoutingItemModel>().ToList();
        }
    }
}
