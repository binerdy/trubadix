using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class CourseView : UserControl
{
    public CourseView(CourseViewModel viewModel)
    {
        this.ViewModel = viewModel;
        this.InitializeComponent();
        this.Unloaded += (_, _) => viewModel.Dispose();
    }

    public CourseViewModel ViewModel { get; }
}
