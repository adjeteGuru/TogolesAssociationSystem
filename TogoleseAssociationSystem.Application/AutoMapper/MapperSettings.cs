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


            // In your AutoMapper profile configuration
            x.CreateMap<MemberToAdd, Member>()
                .ForMember(dest => dest.Memberships, opt => opt.Ignore())
                .ForMember(dest => dest.Claims, opt => opt.Ignore())
                .ForMember(dest => dest.Id, opt => opt.Ignore()); // Also ignore ID to prevent overwrite

            x.CreateMap<Member, MemberToAdd>()
           .ForMember(des => des.Memberships, act => act.MapFrom(src => src.Memberships))
           .ForMember(des => des.Claims, act => act.MapFrom(src => src.Claims));

            //x.CreateMap<MembershipContributionReadDto, MembershipContribution>()
// Pseudocode plan:
// 1. Identify the correct property to map instead of 'ContributionName' in MembershipContribution and MembershipContributionReadDto/ToAdd types.
// 2. Replace all instances of .ForMember(des => des.ContributionName, ...) with the correct property name that exists in the source and destination types.
// 3. If the property is actually named differently (e.g., 'Name', 'Title', etc.), use that property for mapping.
// 4. If the property does not exist, remove the explicit ForMember mapping and rely on convention-based mapping if possible.


            //x.CreateMap<MembershipContribution, MembershipContributionToAdd>()
            //  .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            //x.CreateMap<MembershipContributionToAdd, MembershipContribution>()
            // .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            //x.CreateMap<MembershipContribution, MembershipContributionReadDto>()
            // .ForMember(des => des.ContributionName, act => act.MapFrom(src => src.ContributionName));

            x.CreateMap<Claim, ClaimToAdd>()
            .ForMember(des => des.Name, act => act.MapFrom(src => src.Name));
        });

        return mapperConfig;
    }
}
