using System.Windows;
using PingTray.Presentation.ViewModels;

namespace PingTray.App;

public partial class PreferencesWindow : Window
{
    private PreferencesViewModel? _viewModel;

    public PreferencesWindow()
    {
        InitializeComponent();
    }

    public PreferencesViewModel? ViewModel
    {
        get => _viewModel;
        set
        {
            _viewModel = value;
            DataContext = value;
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var error = _viewModel?.Save();
        if (error is { } err)
        {
            MessageBox.Show(err.Message, err.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        // On success, the App's Saved handler reloads settings and closes the window.
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => Close();
}
