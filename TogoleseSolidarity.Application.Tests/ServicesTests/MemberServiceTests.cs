//using FluentAssertions;
//using Microsoft.Extensions.Caching.Memory;
//using Moq;
//using TogoleseSolidarity.Application.Services;
//using TogoleseSolidarity.Domain.Entities;
//using TogoleseSolidarity.Domain.Interfaces;

//namespace TogoleseSolidarity.Application.Tests.ServicesTests;

//public class MemberServiceTests
//{
//    private readonly Mock<IMemberRepository> memberRepositoryMock = new();
//    private readonly Mock<IMemoryCache> memoryCacheMock = new();
//    private readonly MemberService memberService;

//    public MemberServiceTests()
//    {
//        memberService = new MemberService(memberRepositoryMock.Object, memoryCacheMock.Object);
//    }

//    [Fact]
//    public async Task CreateMember_CallsRepositoryCreateMember()
//    {
//        var member = new Member();

//        // Act
//        await memberService.CreateMember(member);

//        // Assert
//        memberRepositoryMock.Verify(r => r.CreateMember(member), Times.Once);
//    }

//    [Fact]
//    public async Task CreateMembership_CallsRepositoryCreateMembership()
//    {
//        var membership = new MembershipContribution();

//        await memberService.CreateMembership(membership);

//        memberRepositoryMock.Verify(r => r.CreateMembership(membership), Times.Once);
//    }

//    [Fact]
//    public async Task GetContributionsAsync_ReturnsRepositoryContributions()
//    {
//        var expected = new List<MembershipContribution> { new MembershipContribution() };
//        memberRepositoryMock.Setup(r => r.GetContributionsAsync()).ReturnsAsync(expected);

//        var result = await memberService.GetContributionsAsync();

//        Assert.Equal(expected, result);
//    }

//    //[Fact]
//    //public async Task GetMemberByIdAsync_ReturnsFromCache_IfExists()
//    //{
//    //    var member = new Member { Id = Guid.NewGuid() };
//    //    memoryCacheMock.Setup(m => m.GetCache<Member>($"member_{member.Id}")).Returns(member);

//    //    var result = await memberService.GetMemberByIdAsync(member.Id);

//    //    Assert.Equal(member, result);
//    //    memberRepositoryMock.Verify(r => r.GetMemberByIdAsync(It.IsAny<Guid>()), Times.Never);
//    //}

//    //[Fact]
//    //public async Task GetMemberByIdAsync_CachesResult_IfNotInCache()
//    //{
//    //    var memberId = Guid.NewGuid();
//    //    var member = new Member { Id = memberId };
//    //    memoryCacheMock.Setup(m => m.GetCache<Member>($"member_{memberId}")).Returns((Member)null);
//    //    memberRepositoryMock.Setup(r => r.GetMemberByIdAsync(memberId)).ReturnsAsync(member);

//    //    var result = await memberService.GetMemberByIdAsync(memberId);

//    //    Assert.Equal(member, result);
//    //    memoryCacheMock.Verify(m => m.SetCache($"member_{memberId}", member, TimeSpan.FromMinutes(1)), Times.Once);
//    //}

//    //[Fact]
//    //public async Task RetrieveMember_ReturnsFromCache_IfExists()
//    //{
//    //    var member = new Member { Id = Guid.NewGuid() };
//    //    memoryCacheMock.Setup(m => m.GetCache<Member>("member_John_Doe")).Returns(member);

//    //    var result = await memberService.RetrieveMember("John", "Doe");

//    //    Assert.Equal(member, result);
//    //    memberRepositoryMock.Verify(r => r.RetrieveMember(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
//    //}

//    //[Fact]
//    //public async Task RetrieveMember_CachesResult_IfNotInCache()
//    //{
//    //    var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
//    //    memberRepositoryMock.Setup(r => r.RetrieveMember("John", "Doe")).ReturnsAsync(member);

//    //    memoryCacheMock
//    //        .Setup(m => m.SetCache(It.IsAny<string>(), It.IsAny<Member>(), It.IsAny<TimeSpan>()))
//    //        .Verifiable();
//    //    var result = await memberService.RetrieveMember("John", "Doe");

//    //    Assert.Equal(member, result);
//    //    memoryCacheMock.Verify(m => m.SetCache("member_John_Doe", member, TimeSpan.FromMinutes(1)), Times.Once);
//    //}

//    [Fact]
//    public async Task GetMembersAsync_FiltersByLastName_IfFilterProvided()
//    {
//        var firstMember = new Member { FirstName = "John", LastName = "Doe" };
//        var members = new List<Member>
//        {
//            new Member { FirstName = "Brice", LastName = "Smith" },
//            firstMember
//        };
//        memberRepositoryMock.Setup(r => r.GetMembersAsync(It.IsAny<string>(),0,0)).ReturnsAsync([firstMember]);

//        var result = await memberService.GetMembersAsync("Doe",0,0);

//        result.Single().Should().BeEquivalentTo(firstMember);
//    }

//    [Fact]
//    public async Task GetMembershipByIdAsync_ReturnsMembership()
//    {
//        var membership = new MembershipContribution() { Id = Guid.NewGuid() };
//        memberRepositoryMock.Setup(r => r.GetMembershipByIdAsync(membership.Id)).ReturnsAsync(membership);

//        var result = await memberService.GetMembershipByIdAsync(membership.Id);

//        Assert.Equal(membership, result);
//    }

//    [Fact]
//    public void UpdateMember_CallsRepositoryUpdateMember()
//    {
//        var member = new Member();
//        var memberService = new MemberService(memberRepositoryMock.Object, memoryCacheMock.Object);

//        memberService.UpdateMember(member);

//        memberRepositoryMock.Verify(r => r.UpdateMember(member), Times.Once);
//    }

//    [Fact]
//    public async Task GetAllExisitingMembersAsync_ReturnsMembers()
//    {
//        var members = new List<Member> { new Member() };
//        memberRepositoryMock.Setup(r => r.GetAllExisitingMembersAsync()).ReturnsAsync(members);

//        var result = await memberService.GetAllExistingMembersAsync();

//        Assert.Equal(members, result);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ReturnsClaim()
//    {
//        var claim = new Claim() { Id = Guid.NewGuid() };
//        memberRepositoryMock.Setup(r => r.GetClaimByIdAsync(claim.Id)).ReturnsAsync(claim);

//        var result = await memberService.GetClaimByIdAsync(claim.Id);

//        Assert.Equal(claim, result);
//    }

//    [Fact]
//    public async Task GetClaimsAsync_ReturnsClaims()
//    {
//        var claims = new List<Claim> { new Claim() };
//        memberRepositoryMock.Setup(r => r.GetClaimsAsync()).ReturnsAsync(claims);

//        var result = await memberService.GetClaimsAsync();

//        Assert.Equal(claims, result);
//    }

//    [Fact]
//    public async Task CreateClaimAsync_CallsRepositoryCreateClaimAsync()
//    {
//        var claim = new Claim();
//        memberRepositoryMock.Setup(r => r.CreateClaimAsync(claim)).Returns(Task.CompletedTask).Verifiable();

//        await memberService.CreateClaimAsync(claim);

//        memberRepositoryMock.Verify(r => r.CreateClaimAsync(claim), Times.Once);
//    }

//    [Fact]
//    public async Task GetClaimsByMemberIdAsync_ReturnsClaims()
//    {
//        var memberId = Guid.NewGuid();
//        var claims = new List<Claim> { new Claim() };
//        memberRepositoryMock.Setup(r => r.GetClaimsByMemberIdAsync(memberId)).ReturnsAsync(claims);

//        var result = await memberService.GetClaimsByMemberIdAsync(memberId);

//        Assert.Equal(claims, result);
//    }

//    //[Fact]
//    //public async Task CheckExistMember_ReturnsFromCache_IfExists()
//    //{
//    //    var memberId = Guid.NewGuid();
//    //    memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_John_Doe")).Returns(memberId);

//    //    var result = await memberService.CheckExistMemberByDetailsAsync("John", "Doe");

//    //    Assert.Equal(memberId, result);
//    //    memberRepositoryMock.Verify(r => r.GetMemberIdByDetailsAsync(null, It.IsAny<string>(), It.IsAny<string>()), Times.Never);
//    //}

//    //[Fact]
//    //public async Task CheckExistMember_CachesResult_IfNotInCache()
//    //{
//    //    var memberId = Guid.NewGuid();
//    //    memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_John_Doe")).Returns((Guid?)null);
//    //    memberRepositoryMock.Setup(r => r.GetMemberIdByDetailsAsync(null, "John", "Doe")).ReturnsAsync(memberId);

//    //    var result = await memberService.CheckExistMemberByDetailsAsync("John", "Doe");

//    //    Assert.Equal(memberId, result);
//    //    memoryCacheMock.Verify(m => m.SetCache("memberId_John_Doe", memberId, TimeSpan.FromMinutes(1)), Times.Once);
//    //}

//    //[Fact]
//    //public async Task CheckExistMemberByDetails_ReturnsFromCache_IfExists()
//    //{
//    //    var memberId = Guid.NewGuid();
//    //    memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_test@email.com_John_Doe")).Returns(memberId);

//    //    var result = await memberService.CheckExistMemberByDetailsAsync("test@email.com", "John", "Doe");

//    //    Assert.Equal(memberId, result);
//    //    memberRepositoryMock.Verify(r => r.GetMemberIdByDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
//    //}

//    //[Fact]
//    //public async Task CheckExistMemberByDetails_CachesResult_IfNotInCache()
//    //{
//    //    var memberId = Guid.NewGuid();
//    //    memoryCacheMock.Setup(m => m.GetCache<Guid?>("memberId_test@email.com_John_Doe")).Returns((Guid?)null);
//    //    memberRepositoryMock.Setup(r => r.GetMemberIdByDetailsAsync("test@email.com", "John", "Doe")).ReturnsAsync(memberId);

//    //    var result = await memberService.CheckExistMemberByDetailsAsync("test@email.com", "John", "Doe");

//    //    Assert.Equal(memberId, result);
//    //    memoryCacheMock.Verify(m => m.SetCache("memberId_test@email.com_John_Doe", memberId, TimeSpan.FromMinutes(1)), Times.Once);
//    //}

//    //[Fact]
//    //public async Task GetMemberByEmail_ReturnsFromCache_IfExists()
//    //{
//    //    var member = new Member { Email = "test@email.com" };
//    //    memoryCacheMock.Setup(m => m.GetCache<Member>("member_email_test@email.com")).Returns(member);

//    //    var result = await memberService.GetMemberByEmail("test@email.com");

//    //    Assert.Equal(member, result);
//    //    memberRepositoryMock.Verify(r => r.GetMemberByEmail(It.IsAny<string>()), Times.Never);
//    //}

//    //[Fact]
//    //public async Task GetMemberByEmail_CachesResult_IfNotInCache()
//    //{
//    //    var member = new Member { Email = "test@email.com" };
//    //    memoryCacheMock.Setup(m => m.GetCache<Member>("member_email_test@email.com")).Returns((Member)null);
//    //    memberRepositoryMock.Setup(r => r.GetMemberByEmail("test@email.com")).ReturnsAsync(member);

//    //    var result = await memberService.GetMemberByEmail("test@email.com");

//    //    Assert.Equal(member, result);
//    //    memoryCacheMock.Verify(m => m.SetCache("member_email_test@email.com", member, TimeSpan.FromMinutes(1)), Times.Once);
//    //}
//}