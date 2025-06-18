namespace NETZONE_Shared.DTOs
{
    public class MembershipBenefitDto
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal? Value { get; set; }
    }
}
