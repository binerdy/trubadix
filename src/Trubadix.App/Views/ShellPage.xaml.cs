using Trubadix.App.Services;
using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class ShellPage : UserControl
{
    private readonly Dictionary<string, Func<UIElement>> sections;

    public ShellPage(ShellViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.sections = new Dictionary<string, Func<UIElement>>(StringComparer.Ordinal)
        {
            ["players"] = () => new PlayersView(new PlayersViewModel(viewModel.Services)),
            ["pieces"] = () => new PiecesView(new PiecesViewModel(viewModel.Services)),
            ["grid"] = () => new AssignmentGridView(viewModel.Services),
            ["day"] = () => new DayView(new DayViewModel(viewModel.Services)),
            ["course"] = () => new CourseView(new CourseViewModel(viewModel.Services)),
            ["changes"] = () => new ChangesView(new ChangesViewModel(viewModel.Services)),
            ["settings"] = () => new SettingsView(new SettingsViewModel(viewModel.Services)),
        };
        this.Loaded += this.OnLoaded;
        viewModel.Session.ProjectChanged += (_, _) => this.EnsureSection();
    }

    public ShellViewModel ViewModel { get; }

    public Task<bool> ConfirmCloseAsync() => this.ViewModel.ConfirmDiscardAsync();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Dialogs.Root = this.XamlRoot;
        this.Splash.Finished += (_, _) => this.ViewModel.ReopenLast();
        if (ReducedMotion.IsRequested())
        {
            this.Splash.Finish();
            return;
        }

        // The window is shown a moment after Loaded; starting on the first rendered frame keeps the whole animation visible.
        void FirstFrame(object? sender, object args)
        {
            Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= FirstFrame;
            this.Splash.Start();
        }

        Microsoft.UI.Xaml.Media.CompositionTarget.Rendering += FirstFrame;
    }

    private void EnsureSection()
    {
        if (this.ViewModel.HasProject && this.Navigation.SelectedItem is null)
        {
            this.Navigation.SelectedItem = this.Navigation.MenuItems[0];
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031", Justification = "A section that fails to open must show its error instead of leaving the old section on screen.")]
    private void OnNavigate(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if ((args.SelectedItem ?? sender.SelectedItem) is NavigationViewItem { Tag: string tag } && this.sections.TryGetValue(tag, out var create))
        {
            try
            {
                this.Section.Content = create();
            }
            catch (Exception e)
            {
                CrashLog.Write(e);
                this.Section.Content = new TextBlock { Text = e.Message, Margin = new Thickness(24), TextWrapping = TextWrapping.Wrap };
            }
        }
    }

    private void OnRecentClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: RecentProject recent })
        {
            this.ViewModel.OpenRecentCommand.Execute(recent);
        }
    }
}
