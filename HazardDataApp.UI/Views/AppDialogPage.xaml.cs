namespace HazardDataApp.UI.Views;

// One modal presentation for alerts, confirmations, and choices on every platform.
public partial class AppDialogPage : ContentPage
{
    private readonly TaskCompletionSource<string?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly string accept;
    private bool closing;

    public Task<string?> Result => completion.Task;

    public AppDialogPage(string title, string message, string accept = "OK", string? cancel = null,
        IReadOnlyList<string>? choices = null, bool destructive = false)
    {
        InitializeComponent();
        this.accept = accept;
        HeadingLabel.Text = title;
        MessageLabel.Text = message;
        MessageLabel.IsVisible = !string.IsNullOrEmpty(message);
        AcceptButton.Text = accept;
        CancelButton.Text = cancel;
        CancelButton.IsVisible = cancel is not null;
        if (destructive)
        {
            AcceptButton.BackgroundColor = Color.FromArgb("#B42318");
            AcceptButton.BorderColor = Color.FromArgb("#B42318");
        }
        if (choices is { Count: > 0 })
        {
            AcceptButton.IsVisible = false;
            ChoicesLayout.IsVisible = true;
            foreach (var choice in choices)
            {
                var button = new Button
                {
                    Text = choice,
                    Style = (Style)Application.Current!.Resources["AdminSecondaryButtonStyle"]
                };
                button.Clicked += async (_, _) => await DismissAsync(choice);
                ChoicesLayout.Children.Add(button);
            }
        }
    }

    private async void OnAcceptClicked(object? sender, EventArgs e) => await DismissAsync(accept);
    private async void OnCancelClicked(object? sender, EventArgs e) => await DismissAsync(null);

    private async Task DismissAsync(string? result)
    {
        if (closing) return;
        closing = true;
        try
        {
            await Navigation.PopModalAsync(animated: false);
            completion.TrySetResult(result);
        }
        catch (Exception ex) { completion.TrySetException(ex); }
    }

    protected override bool OnBackButtonPressed()
    {
        _ = DismissAsync(null);
        return true;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // External dismissal must cancel, never approve a destructive action.
        if (!closing) completion.TrySetResult(null);
    }

    private void OnDialogSizeChanged(object? sender, EventArgs e) =>
        BodyScroll.MaximumHeightRequest = Math.Min(360, Math.Max(60, Height - 240));
}
