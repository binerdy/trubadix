using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class DayView : UserControl
{
    public DayView(DayViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.Unloaded += (_, _) => viewModel.Dispose();
    }

    public DayViewModel ViewModel { get; }

    private void OnUseClick(object sender, RoutedEventArgs e) =>
        this.ViewModel.UseCommand.Execute((sender as FrameworkElement)?.Tag as SuggestionViewModel);

    private void OnAcceptClick(object sender, RoutedEventArgs e) =>
        this.ViewModel.AcceptCommand.Execute((sender as FrameworkElement)?.Tag as ProposalRow);

    private void OnRejectClick(object sender, RoutedEventArgs e) =>
        this.ViewModel.RejectCommand.Execute((sender as FrameworkElement)?.Tag as ProposalRow);
}
