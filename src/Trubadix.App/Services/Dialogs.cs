namespace Trubadix.App.Services;

public static class Dialogs
{
    public static XamlRoot? Root { get; set; }

    public static async Task<ContentDialogResult> AskAsync(string title, string message, string primary, string? secondary, string close)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Root,
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = primary,
            SecondaryButtonText = secondary ?? string.Empty,
            CloseButtonText = close,
            DefaultButton = ContentDialogButton.Primary,
        };
        return await dialog.ShowAsync();
    }

    public static async Task<bool> ConfirmAsync(string title, string message, string confirm) =>
        await AskAsync(title, message, confirm, null, Strings.Get("Cancel")) == ContentDialogResult.Primary;

    public static async Task ShowAsync(string title, string message) =>
        await AskAsync(title, message, Strings.Get("Ok"), null, string.Empty);
}
