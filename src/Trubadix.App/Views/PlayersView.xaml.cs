using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class PlayersView : UserControl
{
    public PlayersView(PlayersViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.Unloaded += (_, _) => viewModel.Dispose();
    }

    public PlayersViewModel ViewModel { get; }

    private void OnNameLostFocus(object sender, RoutedEventArgs e) => this.ViewModel.RenameCommand.Execute(null);
}
