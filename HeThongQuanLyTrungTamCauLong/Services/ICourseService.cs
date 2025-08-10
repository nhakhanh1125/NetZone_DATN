using NETZONE_Shared.DTOs;


namespace NETZONE_BackEnd.Services
{

    public interface ICourseService
    {
        // Giữ nguyên các phương thức đã có
        Task<HttpResponseMessage> RegisterForClass(CourseRegistrationDto registrationDto);

        // THÊM DÒNG NÀY VÀO
        Task<HttpResponseMessage> CreateCoursePaymentLink(int registrationId);
    }
}
