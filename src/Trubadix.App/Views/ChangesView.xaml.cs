using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class ChangesView : UserControl
{
    public ChangesView(ChangesViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.Unloaded += (_, _) => viewModel.Dispose();
    }

    public ChangesViewModel ViewModel { get; }

    private void OnRemoveClick(object sender, RoutedEventArgs e) =>
        this.ViewModel.RemoveCommand.Execute((sender as FrameworkElement)?.Tag as ChangeRow);
}
