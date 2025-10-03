using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IContributionPurposeService
{
    Task<IEnumerable<ContributionPurposeReadDto>> GetAllAsync();
    Task<ContributionPurposeReadDto> GetByIdAsync(Guid id);
    Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto);
    Task ClosePurposeAsync(ContributionPurposeToUpdateDto purpose);
    //Task<ContributionPurposeReadDto> GetContributionPurposeById(Guid id);
    //Task ClosePurposeAsync(Guid id);
    //Task OpenAsync(Guid id);
}
