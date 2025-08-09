using TogoleseSolidarity.Domain.Models;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMemberRetrievalService
{
    Task<Member?> RetrieveMember(string firstname, string lastname);
}
