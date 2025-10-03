using Asp.Versioning;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Controllers;

[Authorize]
[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/contributionpurposes")]

public class ContributionPuposeController(IContributionPurposeService purposeService, IMapper mapper, ILogger<ContributionPuposeController> logger) : ControllerBase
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
       logger.LogInformation("Request received to retrieve all campaigns.");
        try
        {
            var purposes = await purposeService.GetAllContributionPurposes();

            if (purposes == null || !purposes.Any())
            {
                logger.LogWarning("No campaigns found.");
                return NotFound();
            }
            logger.LogInformation("Successfully retrieved all campaigns.");
            return Ok(purposes);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaigns.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        logger.LogInformation("Request receieved to retrieve campaign.");
        try
        {
            var purpose = await purposeService.GetPurpose(id);
            if (purpose == null)
            {
                logger.LogWarning("No campaign found with ID: {Id}", id);
                return NotFound();
            }

            logger.LogInformation("Successfully retrieved campaign with ID: {Id}", id);
            return Ok(purpose);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaign with ID: {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }       
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> ClosePurpose(Guid id, ContributionPurposeToUpdateDto purposeToUpdateDto)
    {
        logger.LogInformation("Request received to close campaign with ID: {Id}", purposeToUpdateDto.Id);
        try
        {
            var canClose = await purposeService.CanClosePurpose(purposeToUpdateDto.Id);
            if (!canClose)
            {
                logger.LogWarning("Cannot close campaign with ID: {Id} because it does not exists.", purposeToUpdateDto.Id);
                return BadRequest();
            }
            await purposeService.ClosePurpose(purposeToUpdateDto.Id);
            logger.LogInformation("Successfully closed campaign with ID: {Id}", purposeToUpdateDto.Id);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error closing campaign with ID: {Id}", purposeToUpdateDto.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}
