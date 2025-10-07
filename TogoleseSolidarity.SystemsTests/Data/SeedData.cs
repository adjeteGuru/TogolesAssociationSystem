using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.SystemsTests.Data;

public static class SeedData
{
    public static List<Member> Members()
    {
        return new List<Member>
        {
            new Member
            {
                Id = Guid.Parse("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                Title = "Mr",
                FirstName = "John",
                LastName = "Doe",
                DateOfBirth = new DateTime(2000, 01, 31),
                IsActive = true,
                IsEligibleToClaim = true,
                MembershipDate = DateTime.Today,
                NextOfKin = "Brenda",
                Email = "brandan@mail.com",
                NextOfKinContact = "07459999999",
                Relationship = "sister",
                TotalClaimRemain = 2,
                Address = "34 Bentley road",
                Postcode = "BR3 1AS",
                City = "Birmingham",
                Telephone = "07458893212",
                IsAdmin = true,
            },
            new Member
            {
                Id = Guid.Parse("6451870a-f428-48b4-a839-1635b8cfd98a"),
                Title = "Miss",
                FirstName = "Brenda",
                LastName = "Love",
                DateOfBirth = new DateTime(1980, 11, 20),
                IsActive = true,
                IsEligibleToClaim = true,
                MembershipDate = DateTime.Today,
                NextOfKin = "John",
                Email = "john@mail.com",
                NextOfKinContact = "07459999999",
                TotalClaimRemain = 2,
                Relationship = "brother",
                Address = "34 Bentley road",
                Postcode = "BR3 1AS",
                City = "Birmingham",
                Telephone = "07126678342",
            },
            new Member
            {
                Id = Guid.Parse("d050288a-90f0-4066-a266-aff20730d1c9"),
                Title = "Mr",
                FirstName = "Smith",
                LastName = "Joe",
                DateOfBirth = new DateTime(1970, 07, 30),
                IsActive = true,
                IsEligibleToClaim = true,
                MembershipDate = DateTime.Today,
                NextOfKin = "Jenny",
                Email = "jenny@mail.com",
                NextOfKinContact = "07459999999",
                Relationship = "wife",
                TotalClaimRemain = 2,
                Address = "5 Batman garden",
                Postcode = "NG5 9AQ",
                City = "Nottingham",
                Telephone = "07894432123",
                 Memberships = [],
                Claims = []
            }
        };
    }

    public static List<MembershipContribution> Memberships()
    {
        return new List<MembershipContribution>
        {
             new MembershipContribution()
                {
                    Id = Guid.Parse("0d32dd18-4be0-4a8d-9187-741f6e98ade7"),
                    //ContributionName = "Mr Brown funeral",
                    Amount = 10,
                    DateOfContribution = new DateTime(2023, 01, 15),
                    MemberId = Guid.Parse("f854fea5-35bd-4db4-9dc7-175b92e0cdc8")
                },
                new MembershipContribution()
                {
                    Id = Guid.Parse("d61ff624-9498-4d9c-a008-8863e1fe540b"),
                    //ContributionName = "Bartelemy Stroke",
                    Amount = 10,
                    DateOfContribution = new DateTime(2024, 12, 12),
                    MemberId = Guid.Parse("6451870a-f428-48b4-a839-1635b8cfd98a")
                },
                new MembershipContribution()
                {
                    Id = Guid.Parse("c38aae83-415a-4817-a364-a0af9491a5dd"),
                    //ContributionName = "John Illness",
                    Amount = 10,
                    DateOfContribution = new DateTime(2025, 06, 25),
                    MemberId = Guid.Parse("d050288a-90f0-4066-a266-aff20730d1c9")
                }
        };
    }

    public static List<Claim> Claims()
    {
        return new List<Claim>
        {
            new Claim
            {
                Id = Guid.Parse("a1e5f6b7-8c9d-4e0f-9a1b-2c3d4e5f6a7b"),
                Name = "Medical Assistance",
                Description = "Assistance for medical expenses",
                ClaimType = ClaimType.Disability,
                NextOfKinContact = "07459999999",
                NextOfKinName = "Brenda",
                ClaimDate = new DateTime(2023, 03, 10),
                MemberId = Guid.Parse("f854fea5-35bd-4db4-9dc7-175b92e0cdc8")
            }

        };
    }
}