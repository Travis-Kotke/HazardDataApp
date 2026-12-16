namespace HazardDataApp.UI.Views;

// One modal presentation for alerts, confirmations, and choices on every platform.
public partial class AppDialogPage : ContentPage
{
    private readonly TaskCompletionSource<string?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly string accept;
    private bool closing;
    private readonly bool showPhoto;

    public Task<string?> Result => completion.Task;

    public AppDialogPage(string title, string message, string accept = "OK", string? cancel = null,
        IReadOnlyList<string>? choices = null, bool destructive = false,
        bool showPhoto = false, string? photoUrl = null)
    {
        InitializeComponent();
        this.accept = accept;
        this.showPhoto = showPhoto;
        if (showPhoto)
        {
            DialogCard.MaximumWidthRequest = 920;
            PhotoPanel.IsVisible = true;
            if (Uri.TryCreate(photoUrl, UriKind.Absolute, out var photoUri)
                && (photoUri.Scheme == Uri.UriSchemeHttps || photoUri.Scheme == Uri.UriSchemeHttp))
            {
                ReportPhoto.Source = ImageSource.FromUri(photoUri);
                ReportPhoto.IsVisible = true;
                NoPhotoLabel.IsVisible = false;
            }
        }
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

    private void OnDialogSizeChanged(object? sender, EventArgs e)
    {
        BodyScroll.MaximumHeightRequest = Math.Min(showPhoto ? 520 : 360, Math.Max(60, Height - 240));
        if (!showPhoto) return;

        // Keep the photo beside the details on desktop and below them on narrow screens.
        var wide = Width >= 720;
        DetailsGrid.ColumnDefinitions.Clear();
        DetailsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        if (wide) DetailsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        DetailsGrid.RowDefinitions.Clear();
        DetailsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        if (!wide) DetailsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Grid.SetColumn(PhotoPanel, wide ? 1 : 0);
        Grid.SetRow(PhotoPanel, wide ? 0 : 1);
    }
}
