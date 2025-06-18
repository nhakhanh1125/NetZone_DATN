using System.Net.Http.Json;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;

public class CourtService : ICourtService
{
    private readonly HttpClient _httpClient;

    public CourtService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Court>> GetCourtsAsync()
    {
        return await _httpClient.GetFromJsonAsync<List<Court>>("api/courts");
    }

    public async Task<Court> CreateCourtAsync(Court newCourt)
    {
        var response = await _httpClient.PostAsJsonAsync("api/courts", newCourt);
        response.EnsureSuccessStatusCode(); // Ném lỗi nếu API trả về mã lỗi
        return await response.Content.ReadFromJsonAsync<Court>();
    }

    public async Task<bool> UpdateCourtAsync(int id, Court courtToUpdate)
    {
        var response = await _httpClient.PutAsJsonAsync($"api/courts/{id}", courtToUpdate);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteCourtAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"api/courts/{id}");
        return response.IsSuccessStatusCode;
    }
}