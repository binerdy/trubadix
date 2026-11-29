using Trubadix.App.Converters;
using Trubadix.App.Services;
using Trubadix.Core.Colours;
using Trubadix.Core.Projects;

namespace Trubadix.App.Views;

public sealed partial class AssignmentGridView : UserControl
{
    private const double NameWidth = 200;
    private const double CellWidth = 112;
    private const double CellHeight = 34;
    private const double HeaderHeight = 64;

    private readonly AppServices services;
    private readonly ScrollViewer header = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollMode = ScrollMode.Disabled, VerticalScrollMode = ScrollMode.Disabled };
    private readonly ScrollViewer names = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollMode = ScrollMode.Disabled, VerticalScrollMode = ScrollMode.Disabled };
    private readonly ScrollViewer body = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Enabled, VerticalScrollMode = ScrollMode.Enabled };
    private bool updating;

    public AssignmentGridView(AppServices services)
    {
        this.services = services;
        var root = new Grid { Padding = new Thickness(24), RowSpacing = 12 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Children.Add(new TextBlock { Text = Strings.Get("GridTitle"), Style = (Style)Application.Current.Resources["SectionTitleStyle"] });
        var hint = new TextBlock { Text = Strings.Get("GridHint"), Style = (Style)Application.Current.Resources["HintStyle"] };
        Grid.SetRow(hint, 1);
        root.Children.Add(hint);

        var matrix = new Grid();
        matrix.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(NameWidth) });
        matrix.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        matrix.RowDefinitions.Add(new RowDefinition { Height = new GridLength(HeaderHeight) });
        matrix.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(this.header, 1);
        Grid.SetRow(this.names, 1);
        Grid.SetRow(this.body, 1);
        Grid.SetColumn(this.body, 1);
        matrix.Children.Add(this.header);
        matrix.Children.Add(this.names);
        matrix.Children.Add(this.body);
        Grid.SetRow(matrix, 2);
        root.Children.Add(matrix);
        this.Content = root;

        this.body.ViewChanged += (_, _) =>
        {
            this.header.ChangeView(this.body.HorizontalOffset, null, null, disableAnimation: true);
            this.names.ChangeView(null, this.body.VerticalOffset, null, disableAnimation: true);
        };
        services.Session.ProjectChanged += this.OnProjectChanged;
        this.Unloaded += (_, _) => services.Session.ProjectChanged -= this.OnProjectChanged;
        this.Build();
    }

    private void OnProjectChanged(object? sender, EventArgs e)
    {
        if (!this.updating && this.services.Session.Project is not null)
        {
            this.Build();
        }
    }

    private void Build()
    {
        if (this.services.Session.Project is not { } project)
        {
            return;
        }

        var culture = StringComparer.Create(Strings.Culture, ignoreCase: true);
        var players = project.Players.OrderBy(p => p.Name, culture).ToList();
        var pieces = project.Pieces.OrderBy(p => p.Name, culture).ToList();
        var assigned = project.Assignments.Select(a => (a.PlayerId, a.PieceId)).ToHashSet();

        var headerPanel = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var piece in pieces)
        {
            headerPanel.Children.Add(new Border
            {
                Width = CellWidth - 4,
                Margin = new Thickness(2, 4, 2, 4),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6, 2, 6, 2),
                Background = HexBrushConverter.ToBrush(piece.Color),
                Child = new TextBlock
                {
                    Text = piece.Name,
                    TextWrapping = TextWrapping.Wrap,
                    MaxLines = 3,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = HexBrushConverter.ToBrush(Contrast.InkFor(piece.Color)),
                },
            });
        }

        this.header.Content = headerPanel;

        var namePanel = new StackPanel();
        var cells = new Grid();
        for (var c = 0; c < pieces.Count; c++)
        {
            cells.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CellWidth) });
        }

        for (var r = 0; r < players.Count; r++)
        {
            var player = players[r];
            cells.RowDefinitions.Add(new RowDefinition { Height = new GridLength(CellHeight) });
            namePanel.Children.Add(new TextBlock { Text = player.Name, Height = CellHeight, Padding = new Thickness(0, 6, 8, 0), TextTrimming = TextTrimming.CharacterEllipsis });
            for (var c = 0; c < pieces.Count; c++)
            {
                var piece = pieces[c];
                var box = new CheckBox
                {
                    MinWidth = 0,
                    IsChecked = assigned.Contains((player.Id, piece.Id)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Tag = (player.Id, piece.Id),
                };
                box.Click += this.OnToggle;
                var cell = new Border
                {
                    Background = r % 2 == 0 ? (Brush)Application.Current.Resources["PanelBackgroundBrush"] : null,
                    Child = box,
                };
                Grid.SetRow(cell, r);
                Grid.SetColumn(cell, c);
                cells.Children.Add(cell);
            }
        }

        this.names.Content = namePanel;
        this.body.Content = cells;
    }

    private void OnToggle(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { Tag: (string playerId, string pieceId) } box)
        {
            return;
        }

        this.updating = true;
        try
        {
            this.services.Session.Update(p => box.IsChecked == true ? ProjectEditing.Assign(p, playerId, pieceId) : ProjectEditing.Unassign(p, playerId, pieceId));
        }
        finally
        {
            this.updating = false;
        }
    }
}
