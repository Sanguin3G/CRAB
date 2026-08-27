using Crab.Contracts.Knowledge;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class Knowledge : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private readonly CancellationTokenSource lifetimeCts = new();
    private IReadOnlyList<KnowledgeDocumentCatalogItem>? documents;
    private string searchText = string.Empty;
    private string selectedCategory = string.Empty;
    private IReadOnlyList<string> knownCategories = [];
    private Guid? expandedDocumentId;
    private bool isLoading;
    private string? errorMessage;

    private IReadOnlyList<string> Categories => knownCategories;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        errorMessage = null;
        try
        {
            documents = await CrabApiClient.GetKnowledgeAsync(
                searchText,
                string.IsNullOrWhiteSpace(selectedCategory) ? null : selectedCategory,
                lifetimeCts.Token);
            knownCategories = knownCategories
                .Concat(documents.Select(item => item.Category).Where(item => !string.IsNullOrWhiteSpace(item)).Cast<string>())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item)
                .ToArray();
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "The approved knowledge catalog could not be loaded. Check the AI data store, then try again.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private async Task ApplySearchAsync() => await LoadAsync();

    private async Task SelectCategoryAsync(string category)
    {
        selectedCategory = category;
        await LoadAsync();
    }

    private void ToggleDetails(Guid documentId) =>
        expandedDocumentId = expandedDocumentId == documentId ? null : documentId;

    private void AskCrab(KnowledgeDocumentCatalogItem document)
    {
        var prompt = $"Summarize the approved guidance in {document.Title} for a relationship manager.";
        Navigation.NavigateTo($"/assistant?prompt={Uri.EscapeDataString(prompt)}");
    }

    private static string CategoryLabel(string? category) => category?.Trim().ToLowerInvariant() switch
    {
        "insurance" => "Insurance",
        "insurance-guidance" => "Suitability",
        "term-deposit" => "Term Deposits",
        "rm-guidance" => "RM Guidance",
        "campaign" => "Campaign Follow-up",
        "communication" => "Customer Communication",
        "lending" => "Lending",
        "savings" => "Savings",
        _ when string.IsNullOrWhiteSpace(category) => "Approved guidance",
        _ => category!
    };

    private static string ConcisePreview(string title, string preview)
    {
        const int maximumLength = 210;
        var paragraph = preview
            .Split(["\r\n\r\n", "\n\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(candidate =>
            {
                var trimmed = candidate.Trim();
                return !string.Equals(trimmed, title, StringComparison.OrdinalIgnoreCase) &&
                       !trimmed.StartsWith('#') &&
                       !trimmed.StartsWith('>') &&
                       !trimmed.Contains("synthetic", StringComparison.OrdinalIgnoreCase) &&
                       !trimmed.Contains("not real", StringComparison.OrdinalIgnoreCase);
            });

        var normalized = string.Join(' ', (paragraph ?? preview).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= maximumLength ? normalized : $"{normalized[..(maximumLength - 3)]}...";
    }

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }
}
