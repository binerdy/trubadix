using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class PiecesView : UserControl
{
    public PiecesView(PiecesViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.Unloaded += (_, _) => viewModel.Dispose();
    }

    public PiecesViewModel ViewModel { get; }

    private void OnNameLostFocus(object sender, RoutedEventArgs e) => this.ViewModel.RenameCommand.Execute(null);

    private void OnSwatchClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string color })
        {
            this.ViewModel.ChooseColor(color);
            this.ColourFlyout.Hide();
        }
    }
}
