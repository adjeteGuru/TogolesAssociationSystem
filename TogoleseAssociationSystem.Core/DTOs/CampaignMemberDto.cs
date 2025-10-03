using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.DTOs;

public class CampaignMemberDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Telephone { get; set; }
    public string? ContributionPurposeName { get; set; }
    public long Amount { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
}
