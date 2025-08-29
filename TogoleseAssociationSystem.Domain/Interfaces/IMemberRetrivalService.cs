using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMemberRetrievalService
{
    Task<Member?> RetrieveMember(string firstname, string lastname);
}
