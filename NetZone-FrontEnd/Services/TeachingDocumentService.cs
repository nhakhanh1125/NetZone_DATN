// ITeachingDocumentService.cs
using NETZONE_Shared.DTOs;
using System.Net.Http.Json;

public interface ITeachingDocumentService
{
    Task<List<TeachingDocumentDto>> GetDocumentsForClassAsync(int classId);
    Task<HttpResponseMessage> UploadDocumentAsync(MultipartFormDataContent content);
    Task<HttpResponseMessage> DeleteDocumentAsync(int documentId);
}

// TeachingDocumentService.cs
public class TeachingDocumentService : ITeachingDocumentService
{
    private readonly HttpClient _http;
    public TeachingDocumentService(HttpClient http) { _http = http; }

    public async Task<List<TeachingDocumentDto>> GetDocumentsForClassAsync(int classId)
    {
        return await _http.GetFromJsonAsync<List<TeachingDocumentDto>>($"api/documents/class/{classId}");
    }

    public async Task<HttpResponseMessage> UploadDocumentAsync(MultipartFormDataContent content)
    {
        return await _http.PostAsync("api/documents/upload", content);
    }

    public async Task<HttpResponseMessage> DeleteDocumentAsync(int documentId)
    {
        return await _http.DeleteAsync($"api/documents/{documentId}");
    }
}