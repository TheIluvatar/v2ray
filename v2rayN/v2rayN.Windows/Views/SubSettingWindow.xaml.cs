namespace v2rayN.Views;

public partial class SubSettingWindow
{
    public SubSettingWindow()
    {
        InitializeComponent();

        Closing += SubSettingWindow_Closing;
        lstSubscription.SelectionChanged += LstSubscription_SelectionChanged;
        menuClose.Click += (_, _) => CloseWindow();
        btnDone.Click += (_, _) => CloseWindow();
        btnUpdateAll.Click += (_, _) => AppEvents.UpdateAllSubscriptionsRequested.Publish(false);

        this.WhenActivated(disposables =>
        {
            this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.lstSubscription.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSource, v => v.lstSubscription.SelectedItem).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubAddCmd, v => v.menuSubAdd).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SubShareCmd, v => v.menuSubShare).DisposeWith(disposables);

            ViewModel.SubItems.CollectionChanged += (_, _) => UpdateCount();
            UpdateCount();

            ViewModel.ShowYesNoInteraction.RegisterHandler(interaction =>
            {
                interaction.SetOutput(UI.ShowYesNo(interaction.Input) != MessageBoxResult.No);
            }).DisposeWith(disposables);

            ViewModel.ShareSubInteraction.RegisterHandler(interaction =>
            {
                var url = interaction.Input;
                if (url.IsNotEmpty())
                {
                    new ShareWindow(ViewModel.SelectedSource?.Remarks ?? "Subscription", url) { Owner = this }.ShowDialog();
                }
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);
        });
    }

    private void UpdateCount()
    {
        var n = ViewModel?.SubItems.Count ?? 0;
        txtCount.Text = n == 1 ? "1 group" : $"{n} groups";
    }

    private void SelectRowOf(object sender)
    {
        if (sender is FrameworkElement { DataContext: SubItem item })
        {
            lstSubscription.SelectedItem = item;
        }
    }

    private void RowEdit_Click(object sender, RoutedEventArgs e)
    {
        SelectRowOf(sender);
        ViewModel?.SubEditCmd.Execute().Subscribe();
    }

    private void RowDelete_Click(object sender, RoutedEventArgs e)
    {
        SelectRowOf(sender);
        ViewModel?.SubDeleteCmd.Execute().Subscribe();
    }

    private void Row_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ViewModel?.EditSubAsync(false);
    }

    private void SubSettingWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (ViewModel?.IsModified == true && IsLoaded)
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

    private void CloseWindow()
    {
        if (ViewModel?.IsModified == true)
        {
            DialogResult = true;
        }
        else
        {
            Close();
        }
    }

    private void LstSubscription_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ViewModel != null)
        {
            ViewModel.SelectedSources = lstSubscription.SelectedItems.Cast<SubItem>().ToList();
        }
    }
}
