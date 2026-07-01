using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RequirementsPlatform.Api.Services;

public record ExtractionResult(string Text, int PageCount);

public interface IDocumentExtractionService
{
    Task<ExtractionResult> ExtractAsync(Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default);
}

/// <summary>
/// Calls the Python FastAPI document-extraction microservice (Module 3).
/// </summary>
public class DocumentExtractionService : IDocumentExtractionService
{
    private readonly HttpClient _httpClient;

    public DocumentExtractionService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ExtractionResult> ExtractAsync(Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        }
        content.Add(fileContent, "file", fileName);

        using var response = await _httpClient.PostAsync("/extract", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<ExtractionPayload>(stream, JsonOptions, cancellationToken);

        return new ExtractionResult(payload?.Text ?? string.Empty, payload?.PageCount ?? 0);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class ExtractionPayload
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("pageCount")]
        public int PageCount { get; set; }
    }
}
