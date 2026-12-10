using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System.Security.Claims;
using TogoleseSolidarity.API.Controllers;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Mapping;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Tests.ControllersTests;

public class MemberControllerTests
{
    private readonly Mock<IMemberService> _memberService = new();
    private readonly Mock<IMembershipService> _membershipService = new();
    private readonly Mock<IClaimService> _claimService = new();
    private readonly Mock<ICampaignService> _campaignService = new();
    private readonly Mock<ILogger<MemberController>> _logger = new();

    private MemberController CreateAdminController()
    {
        MemberController controller = new(
            _memberService.Object,
            _membershipService.Object,
            _claimService.Object,
            _campaignService.Object,
            _logger.Object);

        ClaimsPrincipal principal = new(new ClaimsIdentity(
            [new Claim("isAdmin", "true")], "Test"));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
        return controller;
    }

    [Fact]
    public async Task GetAll_ReturnsMemberDtos()
    {
        Member member = new() { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
        _memberService.Setup(service => service.GetAllExistingMembersAsync()).ReturnsAsync([member]);

        MemberController controller = CreateAdminController();
        ActionResult<IEnumerable<MemberRead>> result = await controller.GetAll();

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        IEnumerable<MemberRead> dtos = Assert.IsAssignableFrom<IEnumerable<MemberRead>>(ok.Value);
        MemberRead dto = Assert.Single(dtos);
        Assert.Equal(member.Id, dto.Id);
    }

    [Fact]
    public async Task GetMemberById_ReturnsMemberDto()
    {
        Member member = new() { Id = Guid.NewGuid(), FirstName = "Jane", LastName = "Doe" };
        _memberService.Setup(service => service.GetMemberByIdAsync(member.Id)).ReturnsAsync(member);

        MemberController controller = CreateAdminController();
        ActionResult<MemberRead> result = await controller.GetMemberById(member.Id);

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        MemberRead dto = Assert.IsType<MemberRead>(ok.Value);
        Assert.Equal(member.Id, dto.Id);
    }

    [Fact]
    public void DtoMapper_CreatesMemberWithoutIdentityOrNavigationData()
    {
        MemberToAdd source = new() { FirstName = "John", LastName = "Doe", Email = "john@example.com" };
        Member member = DtoMapper.ToMember(source);

        Assert.Equal(source.FirstName, member.FirstName);
        Assert.Equal(source.LastName, member.LastName);
        Assert.Equal(source.Email, member.Email);
        Assert.Equal(Guid.Empty, member.Id);
        Assert.Empty(member.Memberships);
        Assert.Empty(member.Claims);
    }
}
