using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Configurations;

public interface IScopeServiceProvider
{
    public IMemberRetrievalService CreateScope();
}