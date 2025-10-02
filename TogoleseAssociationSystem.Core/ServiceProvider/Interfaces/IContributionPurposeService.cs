using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IContributionPurposeService
{
    Task<IEnumerable<ContributionPurposeReadDto>> GetAllAsync();
    //Task<ContributionPurposeDto?> GetByIdAsync(Guid id);
    Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto);
    //Task CloseAsync(Guid id);
    //Task OpenAsync(Guid id);
}
