using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.Models
{
    public class MembershipContribution : BaseEntity
    {
        [Required(ErrorMessage = "ContributionName is required.")]
        public string? ContributionName { get; set; }
        public long Amount { get; set; }
        public string? Currency { get; set; } = "GBP";
        public DateTime? DateOfContribution { get; set; }
        public bool? IsAnnualContribution { get; set; }
        public Guid MemberId { get; set; }   
        
        public string? ClientSecret { get; set; }
    }
}
