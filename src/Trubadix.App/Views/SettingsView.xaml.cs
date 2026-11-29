using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class SettingsView : UserControl
{
    public SettingsView(SettingsViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.Unloaded += (_, _) => viewModel.Dispose();
    }

    public SettingsViewModel ViewModel { get; }

    private static object? TagOf(object sender) => (sender as FrameworkElement)?.Tag;

    private void OnGoalUp(object sender, RoutedEventArgs e) => this.ViewModel.MoveGoalUpCommand.Execute(TagOf(sender) as GoalRow);

    private void OnGoalDown(object sender, RoutedEventArgs e) => this.ViewModel.MoveGoalDownCommand.Execute(TagOf(sender) as GoalRow);

    private void OnInstrumentUp(object sender, RoutedEventArgs e) => this.ViewModel.MoveInstrumentUpCommand.Execute(TagOf(sender) as InstrumentRow);

    private void OnInstrumentDown(object sender, RoutedEventArgs e) => this.ViewModel.MoveInstrumentDownCommand.Execute(TagOf(sender) as InstrumentRow);

    private void OnRemoveInstrument(object sender, RoutedEventArgs e) => this.ViewModel.RemoveInstrumentCommand.Execute(TagOf(sender) as InstrumentRow);

    private void OnRemoveNumber(object sender, RoutedEventArgs e) => this.ViewModel.RemoveNumberColorCommand.Execute(TagOf(sender) as NumberColorRow);

    private void OnRemoveExcluded(object sender, RoutedEventArgs e) => this.ViewModel.RemoveExcludedDateCommand.Execute(TagOf(sender) as string);
}
