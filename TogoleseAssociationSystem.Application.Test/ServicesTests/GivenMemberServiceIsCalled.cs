using FluentAssertions;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Domain.Models;
namespace TogoleseSolidarity.Application.Test.ServicesTests;

public class GivenMemberServiceIsCalled
{
    private Member expectedResult;
    private List<Member> members;
    private Mock<IMemberRepository> mockMemberRepository;
    private MemberService systemUnderTest;

    [SetUp]
    public void Setup()
    {
        expectedResult = new Member
        {
            Id = Guid.Parse("a703c95e-1807-437e-b947-9d7b33cb9b1f"),
            FirstName = "John",
            LastName = "Doe",
            DateOfBirth = new DateTime(2000, 01, 31),
            IsActive = true,
            IsEligibleToClaim = false,
            MembershipDate = DateTime.Today,
            //PhotoUrl = Array.Empty<byte>()
        };

        members = new List<Member>
        {
            new Member
            {
                Id = Guid.Parse("b4bf30e0-8f69-48c4-a7cd-c9a8019b1807"),
                FirstName ="John",
                LastName ="Doe",
                DateOfBirth = new DateTime(2000,01,31),
                IsActive=true,
                IsEligibleToClaim = false,
                MembershipDate = DateTime.Today,
                //PhotoUrl = Array.Empty<byte>()
            },
            new Member
            {
               Id = Guid.Parse("cba764d4-883e-4731-aa29-74e2fae8cc11"),
                FirstName ="Brenda",
                LastName ="Love",
                DateOfBirth = new DateTime(1980,11,20),
                IsActive=true,
                IsEligibleToClaim = true,
                MembershipDate = DateTime.Today,
                //PhotoUrl = Array.Empty<byte>()
            },
            new Member
            {
                Id = Guid.Parse("9c86fb1c-0941-4d5a-96ff-f6eb919f8b99"),
                FirstName ="Smith",
                LastName ="Joe",
                DateOfBirth = new DateTime(1970,07,30),
                IsActive=true,
                IsEligibleToClaim = false,
                MembershipDate = DateTime.Today,
                //PhotoUrl = Array.Empty<byte>()
            },
        };

        mockMemberRepository = new Mock<IMemberRepository>();
        mockMemberRepository.Setup(m => m.GetMembersAsync(It.IsAny<string>())).ReturnsAsync(members);
        mockMemberRepository.Setup(m => m.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync(expectedResult);

        systemUnderTest = new MemberService(mockMemberRepository.Object);
    }

    [Test]
    public async Task GetMembersAsync_WhenIsInvoked_ThenNoExceptionIsThrown()
    {
        Func<Task> func = async () => await systemUnderTest.GetMembersAsync(null);
        await func.Should().NotThrowAsync();
    }

    [Test]
    public async Task GetMembersAsync_WhenIsInvokedWithNoFilter_ThenTheExpectedCountIsReturned()
    {
        var result = await systemUnderTest.GetMembersAsync(null);
        result.Should().NotBeNull();
        result.Should().HaveCount(3);
    }

    [Test]
    public async Task GetMembersAsync_WhenIsInvokedWithNoFilter_ThenTheExpectedResultIsReturned()
    {
        var result = await systemUnderTest.GetMembersAsync(null);
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(members);
    }

    [Test]
    public async Task CreateMember_CallsRepositoryCreateMember()
    {
        // Arrange
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var memberService = new MemberService(memberRepositoryMock.Object);
        var member = new Member();

        // Act
        await memberService.CreateMember(member);

        // Assert
        memberRepositoryMock.Verify(r => r.CreateMember(member), Times.Once);
    }

    [Test]
    public async Task CreateMembership_CallsRepositoryCreateMembership()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var memberService = new MemberService(memberRepositoryMock.Object);
        var membership = new MembershipContribution();

        await memberService.CreateMembership(membership);

        memberRepositoryMock.Verify(r => r.CreateMembership(membership), Times.Once);
    }

    [Test]
    public async Task GetContributionsAsync_ReturnsRepositoryContributions()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = new List<MembershipContribution> { new MembershipContribution() };
        memberRepositoryMock.Setup(r => r.GetContributionsAsync()).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetContributionsAsync();

        result.Should().BeEquivalentTo(expected);
    }

    [Test]
    public async Task GetMemberByIdAsync_ReturnsRepositoryMember()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var memberId = Guid.NewGuid();
        var expected = new Member { Id = memberId };
        memberRepositoryMock.Setup(r => r.GetMemberByIdAsync(memberId)).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetMemberByIdAsync(memberId);

        result.Should().Be(expected);
    }

    [Test]
    public async Task RetrieveMember_ReturnsRepositoryMember()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = new Member();
        memberRepositoryMock.Setup(r => r.RetrieveMember("John", "Doe")).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.RetrieveMember("John", "Doe");

        result.Should().Be(expected);
    }

    [Test]
    public async Task GetMembersAsync_WithFilter_ReturnsFilteredMembers()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var members = new List<Member>
        {
            new Member { LastName = "Smith" },
            new Member { LastName = "Doe" }
        };
        memberRepositoryMock.Setup(r => r.GetMembersAsync("Doe")).ReturnsAsync(members);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetMembersAsync("Doe");

        result.Should().HaveCount(1);
        result.Should().ContainSingle(m => m.LastName == "Doe");
    }

    [Test]
    public async Task GetMembersAsync_WithoutFilter_ReturnsAllMembers()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var members = new List<Member>
        {
            new Member { LastName = "Smith" },
            new Member { LastName = "Doe" }
        };
        memberRepositoryMock.Setup(r => r.GetMembersAsync(null)).ReturnsAsync(members);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetMembersAsync();

       result.Should().HaveCount(2);
        result.Should().Contain(members);
    }

    [Test]
    public async Task GetMembershipByIdAsync_ReturnsRepositoryMembership()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var membershipId = Guid.NewGuid();
        var expected = new MembershipContribution { Id = membershipId };
        memberRepositoryMock.Setup(r => r.GetMembershipByIdAsync(membershipId)).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetMembershipByIdAsync(membershipId);

        result.Should().Be(expected);
    }

    [Test]
    public void UpdateMember_CallsRepositoryUpdateMember()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var memberService = new MemberService(memberRepositoryMock.Object);
        var member = new Member();

        memberService.UpdateMember(member);

        memberRepositoryMock.Verify(r => r.UpdateMember(member), Times.Once);
    }

    [Test]
    public async Task GetAllExisitingMembersAsync_ReturnsRepositoryMembers()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = new List<Member> { new Member() };
        memberRepositoryMock.Setup(r => r.GetAllExisitingMembersAsync()).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetAllExisitingMembersAsync();

        result.Should().BeEquivalentTo(expected);
    }

    [Test]
    public async Task GetClaimByIdAsync_ReturnsRepositoryClaim()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var claimId = Guid.NewGuid();
        var expected = new Claim { Id = claimId };
        memberRepositoryMock.Setup(r => r.GetClaimByIdAsync(claimId)).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetClaimByIdAsync(claimId);

        result.Should().Be(expected);
    }

    [Test]
    public async Task GetClaimsAsync_ReturnsRepositoryClaims()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = new List<Claim> { new Claim() };
        memberRepositoryMock.Setup(r => r.GetClaimsAsync()).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetClaimsAsync();

       result.Should().BeEquivalentTo(expected);
    }

    [Test]
    public async Task CreateClaimAsync_CallsRepositoryCreateClaimAsync()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var memberService = new MemberService(memberRepositoryMock.Object);
        var claim = new Claim();

        await memberService.CreateClaimAsync(claim);

        memberRepositoryMock.Verify(r => r.CreateClaimAsync(claim), Times.Once);
    }

    [Test]
    public async Task GetClaimsByMemberIdAsync_ReturnsRepositoryClaims()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var memberId = Guid.NewGuid();
        var expected = new List<Claim> { new Claim { MemberId = memberId } };
        memberRepositoryMock.Setup(r => r.GetClaimsByMemberIdAsync(memberId)).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetClaimsByMemberIdAsync(memberId);

        result.Should().BeEquivalentTo(expected);
    }

    [Test]
    public async Task CheckExistMember_ReturnsRepositoryResult()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = Guid.NewGuid();
        memberRepositoryMock.Setup(r => r.CheckExistMember("John", "Doe")).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.CheckExistMember("John", "Doe");

        result.Should().Be(expected);
    }

    [Test]
    public async Task CheckExistMemberByDetails_ReturnsRepositoryResult()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = Guid.NewGuid();
        memberRepositoryMock.Setup(r => r.CheckExistMemberByDetails("test@email.com", "John", "Doe")).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.CheckExistMemberByDetails("test@email.com", "John", "Doe");

        result.Should().Be(expected);
    }

    [Test]
    public async Task GetMemberByEmail_ReturnsRepositoryMember()
    {
        var memberRepositoryMock = new Mock<IMemberRepository>();
        var expected = new Member { Email = "test@email.com" };
        memberRepositoryMock.Setup(r => r.GetMemberByEmail("test@email.com")).ReturnsAsync(expected);
        var memberService = new MemberService(memberRepositoryMock.Object);

        var result = await memberService.GetMemberByEmail("test@email.com");

        result.Should().Be(expected);
    }

    [Test]
    public async Task GetMembersAsync_WhenIsInvokedWithFilterSupplied_ThenTheExpectedResultIsReturned()
    {
        var searchMembers = new List<Member>
        {
            expectedResult
        };
        mockMemberRepository.Setup(m => m.GetMembersAsync(It.IsAny<string>())).ReturnsAsync(searchMembers);

        var result = await systemUnderTest.GetMembersAsync("Doe");
        result.Should().BeEquivalentTo(
            new List<Member>
            {
                new Member
                {
                    Id = searchMembers[0].Id,
                    FirstName = searchMembers[0].FirstName,
                    LastName = searchMembers[0].LastName,
                    DateOfBirth = searchMembers[0].DateOfBirth,
                    IsActive = searchMembers[0].IsActive,
                    IsEligibleToClaim = searchMembers[0].IsEligibleToClaim,
                    MembershipDate = searchMembers[0].MembershipDate,
                    //PhotoUrl = searchMembers[0].PhotoUrl,
                    NextOfKin = searchMembers[0].NextOfKin,
                    Claims = searchMembers[0].Claims,
                    Memberships = searchMembers[0].Memberships
                }
            });
    }

    [Test]
    public async Task GetMembersAsync_WhenIsInvokedWithFilterSuppliedAndTheListIsEmpty_ThenTheExpectedResultIsReturned()
    {
        var emptyMembers = new List<Member>();
        var exception = new Exception("There is no match members found in the db!");
        mockMemberRepository.Setup(m => m.GetMembersAsync(It.IsAny<string>())).ReturnsAsync(emptyMembers);
        var result = await systemUnderTest.GetMembersAsync("wrongName");

        result.Should().BeEquivalentTo(new List<Member>());
    }

    [Test]
    public async Task GetMemberByIdAsync_WhenIsInvoked_ThenNoExceptionIsThrown()
    {
        Func<Task> func = async () => await systemUnderTest.GetMemberByIdAsync(Guid.Empty);
        await func.Should().NotThrowAsync();
    }

    [Test]
    public async Task GetMemberByIdAsync_WhenIsInvokedWithAValidId_ThenTheExpectedResultIsReturned()
    {
        var result = await systemUnderTest.GetMemberByIdAsync(Guid.Empty);
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(expectedResult);
    }

    //[Test]
    //public async Task GetMemberByIdAsync_WhenIsInvokedWithAnInvalidId_ThenTheExpectedErrorIsReturned()
    //{
    //    var id = Guid.Empty;
    //    var exception = new Exception($"member with id:{id} is not found!");
    //    mockMemberRepository.Setup(m => m.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Member)null);

    //    Func<Task> func = async () => await systemUnderTest.GetMemberByIdAsync(id);
    //    await func.Should().ThrowAsync<Exception>(exception.Message);
    //}
}
