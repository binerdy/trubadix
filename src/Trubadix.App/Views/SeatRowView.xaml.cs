using Trubadix.App.ViewModels;

namespace Trubadix.App.Views;

public sealed partial class SeatRowView : UserControl
{
    public SeatRowView()
    {
        this.InitializeComponent();
        this.DataContextChanged += (_, args) =>
        {
            if (args.NewValue is SeatRowViewModel row && !ReferenceEquals(row, this.Row))
            {
                this.Row = row;
                this.Bindings.Update();
            }
        };
    }

    public SeatRowViewModel? Row { get; private set; }
}
