using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.Models
{
    public class MembershipContribution : BaseEntity
    {
        [Required(ErrorMessage = "ContributionName is required.")]
        public string? ContributionName { get; set; }
        public decimal Amount { get; set; }
        public DateTime? DateOfContribution { get; set; }
        public bool? IsAnnualContribution { get; set; }
        public Guid MemberId { get; set; }       
    }
}
