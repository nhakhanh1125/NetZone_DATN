using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;

public interface ICourtService
{
    Task<List<Court>> GetCourtsAsync();
    Task<Court> CreateCourtAsync(Court newCourt);
    Task<bool> UpdateCourtAsync(int id, Court courtToUpdate);
    Task<bool> DeleteCourtAsync(int id);
}