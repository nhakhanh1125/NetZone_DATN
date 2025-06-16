// File: Services/ICourtService.cs
using NetZone_FrontEnd.Models; // Sửa lại namespace model nếu cần

public interface ICourtService
{
    Task<List<Court>> GetCourtsAsync();
    Task<Court> CreateCourtAsync(Court newCourt);
    Task<bool> UpdateCourtAsync(int id, Court courtToUpdate);
    Task<bool> DeleteCourtAsync(int id);
}