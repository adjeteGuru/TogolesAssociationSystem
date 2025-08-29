using AutoMapper;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.AutoMapper;

public static class MapperSettings
{
    public static MapperConfiguration GetMapperConfiguration()
    {
        //source --> destination
        var mapperConfig = new MapperConfiguration(x =>
        {
            x.CreateMap<Member, MemberRead>()
           .ForMember(des => des.Memberships, act => act.MapFrom(src => src.Memberships))
           .ForMember(des => des.Claims, act => act.MapFrom(src => src.Claims));

            x.CreateMap<MemberRead, Member>()
           .ForMember(des => des.Memberships, act => act.MapFrom(src => src.Memberships))
           .ForMember(des => des.Claims, act => act.MapFrom(src => src.Claims));


            x.CreateMap<MemberToAdd, Member>()
            .ForMember(des => des.Memberships, act => act.MapFrom(src => src.Memberships))
            .ForMember(des => des.Claims, act => act.MapFrom(src => src.Claims));

            x.CreateMap<Member, MemberToAdd>()
           .ForMember(des => des.Memberships, act => act.MapFrom(src => src.Memberships))
           .ForMember(des => des.Claims, act => act.MapFrom(src => src.Claims));

            x.CreateMap<MembershipContribution, MembershipContributionToAdd>()
              .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            x.CreateMap<MembershipContributionToAdd, MembershipContribution>()
             .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            x.CreateMap<MembershipContribution, MembershipContributionReadDto>()
             .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            x.CreateMap<MembershipContributionReadDto, MembershipContribution>()
            .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            x.CreateMap<Claim, ClaimToAdd>()
            .ForMember(des => des.Name, act => act.MapFrom(src => src.Name));
        });

        return mapperConfig;
    }
}
