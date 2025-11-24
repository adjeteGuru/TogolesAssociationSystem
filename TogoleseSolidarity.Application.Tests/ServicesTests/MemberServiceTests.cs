using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Internal;
using Microsoft.Extensions.Options;
using Moq;
using TogoleseSolidarity.Application.Extensions;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Tests.ServicesTests;

public class MemberServiceTests
{
    private readonly Mock<IMemberRepository> memberRepositoryMock = new();
    private readonly Mock<IMemoryCache> memoryCacheMock = new();
    private IMemoryCache? memoryCache;
    private readonly MemberService memberService;

    public MemberServiceTests()
    {
        var services = new ServiceCollection();
        services.AddMemoryCache();
        var serviceProvider = services.BuildServiceProvider();

        memoryCache = serviceProvider.GetService<IMemoryCache>();
        memberService = new MemberService(memberRepositoryMock.Object, memoryCache);
    }

    [Fact]
    public async Task GetMemberByIdAsync_ReturnsNull_WhenMemberNotFound()
    {
        var memberId = Guid.NewGuid();
        memberRepositoryMock.Setup(r => r.GetMemberByIdAsync(memberId)).ReturnsAsync((Member?)null);
        //memoryCacheMock.Setup(m => m.GetCache<Member?>($"member_{memberId}")).Returns((Member?)null);

        var result = await memberService.GetMemberByIdAsync(memberId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetMembersAsync_ReturnsEmpty_WhenNoMembers()
    {
        memberRepositoryMock.Setup(r => r.GetMembersAsync(null, 1, 10)).ReturnsAsync(Enumerable.Empty<Member>());

        var result = await memberService.GetMembersAsync(null, 1, 10);

        Assert.Empty(result);
    }

    [Fact]
    public async Task UpdateMember_UpdatesMemberInRepository()
    {
        var member = new Member();
        await memberService.UpdateMember(member);

        memberRepositoryMock.Verify(r => r.UpdateMember(member), Times.Once);
    }

    [Fact]
    public async Task GetAllExistingMembersAsync_ReturnsEmpty_WhenNoMembers()
    {
        memberRepositoryMock.Setup(r => r.GetAllExisitingMembersAsync()).ReturnsAsync(Enumerable.Empty<Member>());

        var result = await memberService.GetAllExistingMembersAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task CheckExistMemberByDetailsAsync_ReturnsNull_WhenNotFound()
    {
        //memoryCacheMock.Setup(m => m.GetCache<Guid?>("member_John_Doe")).Returns((Guid?)null);
        memberRepositoryMock.Setup(r => r.GetMemberIdByDetailsAsync("John", "Doe", null)).ReturnsAsync((Guid?)null);

        var result = await memberService.CheckExistMemberByDetailsAsync("John", "Doe");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsNull_WhenNotFound()
    {
       // memoryCacheMock.Setup(m => m.GetCache<Member?>("member_email_test@email.com")).Returns((Member?)null);
        memberRepositoryMock.Setup(r => r.GetMemberByEmail("test@email.com")).ReturnsAsync((Member?)null);

        var result = await memberService.GetMemberByEmail("test@email.com");

        Assert.Null(result);
    }

    [Fact]
    public async Task RetrieveMember_ReturnsNull_WhenNotFound()
    {
       // memoryCacheMock.Setup(m => m.GetCache<Member?>("member_John_Doe")).Returns((Member?)null);
        memberRepositoryMock.Setup(r => r.RetrieveMember("John", "Doe")).ReturnsAsync((Member?)null);

        var result = await memberService.RetrieveMember("John", "Doe");

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateMember_CallsRepositoryCreateMember()
    {
        var member = new Member();

        //Act
        await memberService.CreateMember(member);

        //Assert
        memberRepositoryMock.Verify(r => r.CreateMember(member), Times.Once);
    }

    [Fact]
    public async Task GetMemberByIdAsync_ReturnIfExists()
    {
        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe", Email = "john@doe.com" };
        memberRepositoryMock.Setup(r => r.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync(member);

        var result = await memberService.GetMemberByIdAsync(member.Id);

        Assert.Equal(member, result);
        memberRepositoryMock.Verify(r => r.GetMemberByIdAsync(It.IsAny<Guid>()), Times.Once);
    }

    [Fact]
    public async Task RetrieveMember_ReturnsFromCache_IfExists()
    {
        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe", Email = "john@doe.com" };
       
        memoryCache.Set("member_John_Doe", member);
        var result = await memberService.RetrieveMember("John", "Doe");

        Assert.Equal(member, result);
        memberRepositoryMock.Verify(r => r.RetrieveMember(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RetrieveMember_CachesResult_IfNotInCache()
    {
        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
        memberRepositoryMock.Setup(r => r.RetrieveMember("John", "Doe")).ReturnsAsync(member);

        //memoryCacheMock
        //    .Setup(m => m.SetCache(It.IsAny<string>(), It.IsAny<Member>(), It.IsAny<TimeSpan>()))
        //    .Verifiable();
        var result = await memberService.RetrieveMember("John", "Doe");

        Assert.Equal(member, result);
        //memoryCacheMock.Verify(m => m.SetCache("member_John_Doe", member, TimeSpan.FromMinutes(1)), Times.Once);
    }

    [Fact]
    public async Task GetMembersAsync_FiltersByLastName_IfFilterProvided()
    {
        var firstMember = new Member { FirstName = "John", LastName = "Doe" };
        var members = new List<Member>
        {
            new Member { FirstName = "Brice", LastName = "Smith" },
            firstMember
        };
        memberRepositoryMock.Setup(r => r.GetMembersAsync(It.IsAny<string>(), 0, 0)).ReturnsAsync([firstMember]);

        var result = await memberService.GetMembersAsync("Doe", 0, 0);

        result.Single().Should().BeEquivalentTo(firstMember);
    }

    [Fact]
    public async Task UpdateMember_CallsRepositoryUpdateMember()
    {
        var member = new Member();
       // var memberService = new MemberService(memberRepositoryMock.Object, memoryCacheMock.Object);

        await memberService.UpdateMember(member);

        memberRepositoryMock.Verify(r => r.UpdateMember(member), Times.Once);
    }

    [Fact]
    public async Task GetAllExisitingMembersAsync_ReturnsMembers()
    {
        var members = new List<Member> { new Member() };
        memberRepositoryMock.Setup(r => r.GetAllExisitingMembersAsync()).ReturnsAsync(members);

        var result = await memberService.GetAllExistingMembersAsync();

        Assert.Equal(members, result);
    }

    [Fact]
    public async Task CheckExistMember_ReturnsFromCache_IfExists()
    {
        var memberId = Guid.NewGuid();
        //memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_John_Doe")).Returns(memberId);
        memoryCache.Set("member_John_Doe", memberId);
        var result = await memberService.CheckExistMemberByDetailsAsync("John", "Doe");

        Assert.Equal(memberId, result);
        memberRepositoryMock.Verify(r => r.GetMemberIdByDetailsAsync(null, It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CheckExistMember_CachesResult_IfNotInCache()
    {
        var memberId = Guid.NewGuid();
      //  memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_John_Doe")).Returns((Guid?)null);
        memberRepositoryMock.Setup(r => r.GetMemberIdByDetailsAsync(null, "John", "Doe")).ReturnsAsync(memberId);
          memoryCache.Set("member_John_Doe", memberId);
        var result = await memberService.CheckExistMemberByDetailsAsync("John", "Doe");

        Assert.Equal(memberId, result);
       // memoryCacheMock.Verify(m => m.SetCache("memberId_John_Doe", memberId, TimeSpan.FromMinutes(1)), Times.Once);
    }

    [Fact]
    public async Task CheckExistMemberByDetails_ReturnsFromCache_IfExists()
    {
        var memberId = Guid.NewGuid();
        //memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_test@email.com_John_Doe")).Returns(memberId);
        memoryCache.Set("member_John_Doe", memberId);
        var result = await memberService.CheckExistMemberByDetailsAsync("John", "Doe", "test@email.com");

        Assert.Equal(memberId, result);
        memberRepositoryMock.Verify(r => r.GetMemberIdByDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CheckExistMemberByDetails_CachesResult_IfNotInCache()
    {
        var memberId = Guid.NewGuid();
       // memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_test@email.com_John_Doe")).Returns((Guid?)null);
        memberRepositoryMock.Setup(r => r.GetMemberIdByDetailsAsync("test@email.com", "John", "Doe")).ReturnsAsync(memberId);

        var result = await memberService.CheckExistMemberByDetailsAsync("test@email.com", "John", "Doe");

        Assert.Equal(memberId, result);
        //memoryCacheMock.Verify(m => m.SetCache("memberId_test@email.com_John_Doe", memberId, TimeSpan.FromMinutes(1)), Times.Once);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsFromCache_IfExists()
    {
        var member = new Member { Email = "test@email.com" };
        // memoryCacheMock.Setup(m => m.GetCache<Member?>("member_email_test@email.com")).Returns(member);
        memoryCache.Set("member_email_test@email.com", member);
        var result = await memberService.GetMemberByEmail("test@email.com");

        Assert.Equal(member, result);
        memberRepositoryMock.Verify(r => r.GetMemberByEmail(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateMember_CallsRepositoryWithCorrectMember()
    {
        var member = new Member { FirstName = "Jane", LastName = "Doe" };
        await memberService.CreateMember(member);
        memberRepositoryMock.Verify(r => r.CreateMember(member), Times.Once);
    }

    [Fact]
    public async Task GetMemberByIdAsync_ReturnsMember_WhenFound()
    {
        var memberId = Guid.NewGuid();
        var member = new Member { Id = memberId };
        memberRepositoryMock.Setup(r => r.GetMemberByIdAsync(memberId)).ReturnsAsync(member);
        var result = await memberService.GetMemberByIdAsync(memberId);
        Assert.Equal(member, result);
    }

    [Fact]
    public async Task RetrieveMember_ReturnsMember_WhenFound()
    {
        var member = new Member { FirstName = "Alice", LastName = "Smith" };
        memberRepositoryMock.Setup(r => r.RetrieveMember("Alice", "Smith")).ReturnsAsync(member);
        var result = await memberService.RetrieveMember("Alice", "Smith");
        Assert.Equal(member, result);
    }

    [Fact]
    public async Task GetMembersAsync_ReturnsMembers_WhenFound()
    {
        var members = new List<Member> { new Member { FirstName = "Bob", LastName = "Brown" } };
        memberRepositoryMock.Setup(r => r.GetMembersAsync("Brown", 1, 10)).ReturnsAsync(members);
        var result = await memberService.GetMembersAsync("Brown", 1, 10);
        Assert.Single(result);
    }

    [Fact]
    public async Task UpdateMember_CallsRepositoryUpdate()
    {
        var member = new Member { FirstName = "Eve", LastName = "White" };
        await memberService.UpdateMember(member);
        memberRepositoryMock.Verify(r => r.UpdateMember(member), Times.Once);
    }

    [Fact]
    public async Task GetAllExistingMembersAsync_ReturnsMembers_WhenFound()
    {
        var members = new List<Member> { new Member { FirstName = "Sam", LastName = "Green" } };
        memberRepositoryMock.Setup(r => r.GetAllExisitingMembersAsync()).ReturnsAsync(members);
        var result = await memberService.GetAllExistingMembersAsync();
        Assert.Single(result);
    }

    [Fact]
    public async Task CheckExistMemberByDetailsAsync_ReturnsMemberId_WhenFound()
    {
        var memberId = Guid.NewGuid();
        memberRepositoryMock.Setup(r => r.GetMemberIdByDetailsAsync("Anna", "Lee", null)).ReturnsAsync(memberId);
        var result = await memberService.CheckExistMemberByDetailsAsync("Anna", "Lee");
        Assert.Equal(memberId, result);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsMember_WhenFound()
    {       
        var member = new Member { Id = Guid.NewGuid(), FirstName = "alice", LastName = "test", Email = "alice@example.com" };

        memberRepositoryMock.Setup(r => r.GetMemberByEmail("alice@example.com")).ReturnsAsync(member);

        // Use the real memoryCache here
       // var memberService = new MemberService(memberRepositoryMock.Object, memoryCache);

        var result = await memberService.GetMemberByEmail("alice@example.com");
        Assert.Equal(member, result);
    }
}