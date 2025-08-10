namespace NETZONE_Shared.DTOs.Feedback
{
    public class FeedbackAdminViewDto
    {
        public int Id { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid UserId { get; set; }
        public string SenderFullName { get; set; }
        public string SenderRole { get; set; }
    }
}