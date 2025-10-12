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
        CreateMap<Contribution, ContributionReadDto>();
        CreateMap<ContributionReadDto, Contribution>();
        CreateMap<Contribution, ContributionToAdd>();
        CreateMap<Claim, ClaimReadDto>();
        CreateMap<ClaimReadDto, Claim>();
        CreateMap<Claim, ClaimToAdd>();
        CreateMap<Campaign, CampaignReadDto>();
        CreateMap<CampaignReadDto, Campaign>();
        CreateMap<CampaignToAddDto, Campaign>();
    }
}
