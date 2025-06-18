namespace NETZONE_Shared.DTOs
{
    public class MembershipPackageDetailsDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }
        public int? BonusPoints { get; set; }
        public bool IsActive { get; set; }


        public List<MembershipBenefitDto> Benefits { get; set; } = new();
    }


}
