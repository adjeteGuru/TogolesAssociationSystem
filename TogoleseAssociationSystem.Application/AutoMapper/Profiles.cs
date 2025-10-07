using AutoMapper;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.AutoMapper;

public class Profiles : Profile
{
    public Profiles()
    {
        //source --> destination
        CreateMap<Member, MemberRead>();
        CreateMap<MemberRead, Member>();
        CreateMap<MemberToAdd, Member>();
        CreateMap<Member, MemberToAdd>();
        CreateMap<Member, MemberUpdateDto>();
        CreateMap<MemberUpdateDto, Member>();
        CreateMap<MembershipContribution, MembershipContributionReadDto>();
        CreateMap<MembershipContributionReadDto, MembershipContribution>();
        CreateMap<MembershipContribution, MembershipContributionToAdd>();
        CreateMap<Claim, ClaimReadDto>();
        CreateMap<ClaimReadDto, Claim>();
        CreateMap<Claim, ClaimToAdd>();
        CreateMap<ContributionPurpose, ContributionPurposeReadDto>();
        CreateMap<ContributionPurposeReadDto, ContributionPurpose>();
        CreateMap<ContributionPurposeToAddDto, ContributionPurpose>();
    }
}
