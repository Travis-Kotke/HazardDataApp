
using System.Collections.ObjectModel;
using HazardDataApp.BusinessLogic.Models;
using HazardDataApp.BusinessLogic.Services;

namespace HazardDataApp.UI.Views;

public partial class ArticlePage : ContentPage
{
    private readonly IReportService reportService;
    private bool busy;
    private bool updatingSelection;
    private bool changingArticle;
    private long? selectedArticleId;
    private string originalTitle = "";
    private string originalBody = "";
    private bool showingPreview;
    private bool loadingPreviewDocument;
    private const string PreviewBaseUrl = "https://preview.hazarddataapp.invalid/";

    public ObservableCollection<Article> Articles { get; } = new();

    public ArticlePage(IReportService reportService)
    {
        InitializeComponent();

        this.reportService = reportService;

        BindingContext = this;
    }

    private void OnFormatClicked(object? sender, EventArgs e)
    {
        if (busy || changingArticle || showingPreview || sender is not Button { CommandParameter: string format }) return;
        var edit = ArticleMarkdown.Format(BodyEditor.Text ?? "", BodyEditor.CursorPosition, BodyEditor.SelectionLength, format);
        BodyEditor.Text = edit.Text;
        BodyEditor.Focus();
        Dispatcher.Dispatch(() =>
        {
            BodyEditor.CursorPosition = Math.Min(edit.Cursor, BodyEditor.Text?.Length ?? 0);
            BodyEditor.SelectionLength = Math.Min(edit.Selection, (BodyEditor.Text?.Length ?? 0) - BodyEditor.CursorPosition);
        });
    }

    private void OnPreviewClicked(object? sender, EventArgs e)
    {
        if (busy || changingArticle) return;
        SetPreview(!showingPreview);
    }

    private void SetPreview(bool preview)
    {
        showingPreview = preview;
        EditorBorder.IsVisible = !preview;
        PreviewBorder.IsVisible = preview;
        FormattingButtons.IsEnabled = !preview && !busy;
        HeaderEntry.IsEnabled = !preview && !busy;
        PreviewButton.Text = preview ? "Edit" : "Preview";
        FormattingHint.Text = preview ? "Preview only. Choose Edit to keep writing. Links are disabled in preview."
            : "Select text, then choose a format. Markdown is saved with your article.";
        loadingPreviewDocument = preview;
        if (preview)
        {
            ArticlePreview.Source = new HtmlWebViewSource
            {
                Html = ArticleMarkdown.Preview(HeaderEntry.Text, BodyEditor.Text),
                BaseUrl = PreviewBaseUrl
            };
        }
        else
            ArticlePreview.Source = null;
    }

    // Keep the preview on its local document; article links must not navigate the editor.
    private void OnPreviewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        // WinUI represents NavigateToString's initial document as a data URI.
        // Allow that one load, then block subsequent data/link navigations.
        if (loadingPreviewDocument && e.Url?.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase) == true)
        {
            loadingPreviewDocument = false;
            return;
        }
        if (e.Url is not ("about:blank" or "about:srcdoc" or PreviewBaseUrl)) e.Cancel = true;
    }

    private void OnPreviewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        if (e.Result == WebNavigationResult.Success) loadingPreviewDocument = false;
        else if (showingPreview)
            FormattingHint.Text = "The preview couldn't load. Choose Edit to return to your article.";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadArticlesAsync();
    }

    private async Task LoadArticlesAsync()
    {
        if (busy) return;

        SetBusy(true);

        try
        {
            var articles = await reportService.GetArticlesAsync();

            ShowArticles(articles);
        }
        catch (Exception)
        {
            await AppDialogs.AlertAsync(this,
                "Couldn't load articles",
                "Check your connection and try again.",
                "OK");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnSaveArticleClicked(object sender, EventArgs e)
    {
        if (busy || changingArticle) return;
        string title = HeaderEntry.Text?.Trim() ?? "";
        string body = BodyEditor.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(title))
        {
            await AppDialogs.AlertAsync(this,
                "Missing title",
                "Please enter an article title.",
                "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            await AppDialogs.AlertAsync(this,
                "Missing content",
                "Please enter the article contents.",
                "OK");
            return;
        }

        var editingId = selectedArticleId;
        try
        {
            SetBusy(true);
            var saved = editingId is { } id
                ? await reportService.UpdateArticleAsync(id, title, body)
                : await reportService.AddArticleAsync(title, body);

            selectedArticleId = saved.Id;
            HeaderEntry.Text = saved.Title;
            BodyEditor.Text = saved.Body;
            // Use the confirmed saved row. A failed list refresh must not turn a
            // successful insert into an apparent failure and invite duplicate inserts.
            ShowArticles(Articles.Where(article => article.Id != saved.Id)
                .Append(saved).OrderByDescending(article => article.CreatedAt).ToList());

            await AppDialogs.AlertAsync(this, "Article saved", "Your article has been saved successfully.");
        }
        catch (Exception ex)
        {
            await AppDialogs.AlertAsync(this, "Couldn't save article",
                ex is ArgumentException ? ex.Message : "Your article couldn't be saved. Check your connection and try again.");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ShowArticles(IReadOnlyList<Article> articles)
    {
        var previousId = selectedArticleId;
        var preserveEdits = HasUnsavedChanges();
        var editedTitle = HeaderEntry.Text;
        var editedBody = BodyEditor.Text;
        // Preserve the selected article when its publish state changes.
        // If it was deleted, return to the creation form rather than showing stale content.
        updatingSelection = true;
        try
        {
            Articles.Clear();
            for (var index = 0; index < articles.Count; index++)
            {
                articles[index].RowColor = index % 2 == 0 ? "#FFFFFF" : "#F3F7FB";
                Articles.Add(articles[index]);
            }
            ArticlesList.SelectedItem = Articles.FirstOrDefault(article => article.Id == selectedArticleId);
        }
        finally { updatingSelection = false; }

        if (ArticlesList.SelectedItem is Article selected)
            ShowArticle(selected);
        else
            ShowNewArticle();

        if (preserveEdits && previousId == selectedArticleId)
        {
            HeaderEntry.Text = editedTitle;
            BodyEditor.Text = editedBody;
        }
    }

    private async void OnArticleSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (updatingSelection) return;
        var article = e.CurrentSelection.FirstOrDefault() as Article;
        if (article?.Id == selectedArticleId) return;
        if (busy || changingArticle) { RestoreSelection(); return; }
        changingArticle = true;
        try
        {
            if (!await CanLeaveEditorAsync()) { RestoreSelection(); return; }
            if (article is not null) ShowArticle(article);
            else ShowNewArticle();
        }
        finally { changingArticle = false; }
    }

    private void ShowArticle(Article article)
    {
        SetPreview(false);
        selectedArticleId = article.Id;
        PanelHeading.Text = "Edit Article";
        HeaderEntry.Text = article.Title;
        BodyEditor.Text = article.Body;
        originalTitle = NormalizeEditorText(HeaderEntry.Text);
        originalBody = NormalizeEditorText(BodyEditor.Text);
        ArticleStatus.Text = article.IsPublished ? "Published" : "Draft";
        ArticleStatus.IsVisible = true;
        SaveArticleButton.Text = "Save changes";
        NewArticleButton.IsVisible = true;
    }

    private async void OnNewArticleClicked(object? sender, EventArgs e)
    {
        if (busy || changingArticle) return;
        changingArticle = true;
        try
        {
            if (await CanLeaveEditorAsync()) ShowNewArticle();
        }
        finally { changingArticle = false; }
    }

    private void ShowNewArticle()
    {
        SetPreview(false);
        selectedArticleId = null;
        RestoreSelection();
        PanelHeading.Text = "Add Article";
        HeaderEntry.Text = "";
        BodyEditor.Text = "";
        originalTitle = "";
        originalBody = "";
        SaveArticleButton.Text = "Add article";
        NewArticleButton.IsVisible = false;
        ArticleStatus.IsVisible = false;
        ArticleStatus.Text = "";
    }

    private void RestoreSelection()
    {
        updatingSelection = true;
        try { ArticlesList.SelectedItem = Articles.FirstOrDefault(article => article.Id == selectedArticleId); }
        finally { updatingSelection = false; }
    }

    private bool HasUnsavedChanges() =>
        NormalizeEditorText(HeaderEntry.Text) != originalTitle
        || NormalizeEditorText(BodyEditor.Text) != originalBody;

    // Windows editors can normalize line breaks without the admin editing anything.
    private static string NormalizeEditorText(string? text) => (text ?? "").ReplaceLineEndings("\n");

    private async Task<bool> CanLeaveEditorAsync() => !HasUnsavedChanges()
        || await AppDialogs.ConfirmAsync(this, "Discard changes?", "This article has unsaved changes.", "Discard", "Keep editing", destructive: true);

    private void SetBusy(bool value)
    {
        busy = value;
        ArticlesList.IsEnabled = !value;
        HeaderEntry.IsEnabled = !value && !showingPreview;
        BodyEditor.IsEnabled = !value;
        FormattingButtons.IsEnabled = !value && !showingPreview;
        PreviewButton.IsEnabled = !value;
        SaveArticleButton.IsEnabled = !value;
        NewArticleButton.IsEnabled = !value;
    }

    private async void OnPublishArticleClicked(object sender, EventArgs e)
    {
        if (busy || changingArticle || sender is not ImageButton button ||
            button.CommandParameter is not Article article)
            return;

        try
        {
            SetBusy(true);
            var updated = await reportService.SetArticlePublishedAsync(
                article.Id, !article.IsPublished);

            ShowArticles(Articles.Select(item => item.Id == updated.Id ? updated : item).ToList());
        }
        catch (Exception)
        {
            await AppDialogs.AlertAsync(this, "Couldn't update article", "The publication status couldn't be changed. Please try again.");
        }
        finally { SetBusy(false); }
    }

    private async void OnDeleteArticleClicked(object sender, EventArgs e)
    {
        if (busy || changingArticle || sender is not ImageButton button ||
            button.CommandParameter is not Article article)
            return;

        bool confirm = await AppDialogs.ConfirmAsync(this,
            "Delete Article",
            $"Are you sure you want to delete '{article.Title}'?",
            "Delete",
            "Cancel", destructive: true);

        if (!confirm) return;

        try
        {
            SetBusy(true);
            await reportService.DeleteArticleAsync(article.Id);

            ShowArticles(Articles.Where(item => item.Id != article.Id).ToList());

            await AppDialogs.AlertAsync(this,
                "Article deleted",
                "Article deleted successfully.",
                "OK");
        }
        catch (Exception)
        {
            await AppDialogs.AlertAsync(this,
                "Couldn't delete article",
                "The article couldn't be deleted. Check your connection and try again.",
                "OK");
        }
        finally { SetBusy(false); }
    }

    private async void OnDownloadArticleClicked(object sender, EventArgs e)
    {
        if (sender is not ImageButton button ||
            button.CommandParameter is not Article article)
            return;

        string fileName = $"Article_{article.Id}.txt";

        string filePath = Path.Combine(
            FileSystem.CacheDirectory, fileName);

        await File.WriteAllTextAsync(
            filePath,
            $"{article.Title}\n\n{article.Body}");

        await Share.Default.RequestAsync(
            new ShareFileRequest
            {
                Title = $"Download {article.Title}",
                File = new ShareFile(filePath)
            });
    }
}
