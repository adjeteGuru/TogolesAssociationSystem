using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/contributionpurposes")]

public class ContributionPuposeController(IContributionPurposeService purposeService, IMapper mapper) : ControllerBase
{
    [HttpPost("create-purpose")]
    public async Task<IActionResult> Post(ContributionPurposeToAddDto contributionPurposeToAdd)
    {
        if (contributionPurposeToAdd == null || string.IsNullOrWhiteSpace(contributionPurposeToAdd.PurposeName))
        {
            return BadRequest("Invalid purpose data.");
        }

        var contributionPurpose = mapper.Map<ContributionPurpose>(contributionPurposeToAdd);
        // var existingPurpose = await purposeService.GetPurpose(contributionPurposeToAdd.PurposeName);

        //if (existingPurpose != null && existingPurpose.IsOpen)
        //{
        //    return Conflict("A purpose with the same name is already open.");
        //}

        await purposeService.OpenNewPurpose(contributionPurpose);

        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var purposes = await purposeService.GetAllContributionPurposes();
        return Ok(purposes);
    }
}
