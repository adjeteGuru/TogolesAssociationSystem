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
[Route("api/v{version:apiVersion}/campaigns")]

public class CampaignController(ICampaignService purposeService, IMapper mapper, ILogger<CampaignController> logger) : ControllerBase
{
    [HttpPost("create-campaign")]
    public async Task<IActionResult> Post(ContributionPurposeToAddDto contributionPurposeToAdd)
    {
        if (contributionPurposeToAdd == null || string.IsNullOrWhiteSpace(contributionPurposeToAdd.PurposeName))
        {
            return BadRequest("Invalid campaign data.");
        }

        var contributionPurpose = mapper.Map<ContributionPurpose>(contributionPurposeToAdd);

        await purposeService.OpenNewCampaignAsync(contributionPurpose);

        return Ok();
    }

    [HttpGet("opened-campaigns")]
    public async Task<IActionResult> GetAllOpenedCampaignsAsync()
    {
        logger.LogInformation("Request received to retrieve all campaigns.");
        try
        {
            var openedCampaigns = await purposeService.GetAllOpenedCampaignsAsync();

            if (openedCampaigns == null || !openedCampaigns.Any())
            {
                logger.LogWarning("No campaigns found.");
                return NotFound();
            }
            logger.LogInformation("Successfully retrieved all campaigns.");
            return Ok(openedCampaigns);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving campaigns.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpGet("closed-campaigns")]
    public async Task<IActionResult> GetAllClosedCampaignsAsync()
    {
        logger.LogInformation("Request received to retrieve all closed campaigns.");
        try
        {
            var closedCampaigns = await purposeService.GetAllClosedCampaignsAsync();

            if (closedCampaigns == null || !closedCampaigns.Any())
            {
                logger.LogWarning("No closed campaigns found.");
                return NotFound();
            }
            logger.LogInformation("Successfully retrieved all closed campaigns.");
            return Ok(closedCampaigns);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaigns.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetCampaignByIdAsync(Guid id)
    {
        logger.LogInformation("Request receieved to retrieve campaign.");
        try
        {
            var campaign = await purposeService.GetCampaignByIdAsync(id);
            if (campaign == null)
            {
                logger.LogWarning("No campaign found with ID: {Id}", id);
                return NotFound();
            }

            logger.LogInformation("Successfully retrieved campaign with ID: {Id}", id);
            return Ok(campaign);
        }
        catch (Exception)
        {
            logger.LogError("Error retrieving campaign with ID: {Id}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> CloseCampaign(Guid id, ContributionPurposeToUpdateDto purposeToUpdateDto)
    {
        logger.LogInformation("Request received to close campaign with ID: {Id}", purposeToUpdateDto.Id);
        try
        {
            var canClose = await purposeService.CanCloseCampaignAsync(purposeToUpdateDto.Id);
            if (!canClose)
            {
                logger.LogWarning("Cannot close campaign with ID: {Id} because it does not exists.", purposeToUpdateDto.Id);
                return BadRequest();
            }
            await purposeService.CloseCampaignByIdAsync(purposeToUpdateDto.Id);
            logger.LogInformation("Successfully closed campaign with ID: {Id}", purposeToUpdateDto.Id);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error closing campaign with ID: {Id}", purposeToUpdateDto.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }

    [HttpGet("unpaid-contributions")]
    public async Task<IActionResult> GetUnpaidContributionLogs()
    {
        logger.LogInformation("Request received to retrieve unpaid contribution logs.");
        try
        {
            var unpaidLogs = await purposeService.FetchUnpaidContributionLogs();

            if (unpaidLogs == null || !unpaidLogs.Any())
            {
                logger.LogWarning("No unpaid contribution logs found.");
                return NotFound();
            }

            logger.LogInformation("Successfully retrieved unpaid contribution logs.");

            return Ok(unpaidLogs);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving unpaid contribution logs.");
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request."); throw;
        }
    }

    [HttpDelete("remove-unpaid-log")]
    public async Task<IActionResult> RemoveUnpaidContributionLog(UnpaidToRemoveDto unpaidToRemove)
    {
        logger.LogInformation("Request received to remove unpaid contribution log for MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove.MemberId, unpaidToRemove.ContributionPurposeId);
        if (unpaidToRemove == null || unpaidToRemove.MemberId == Guid.Empty || unpaidToRemove.ContributionPurposeId == Guid.Empty)
        {
            return BadRequest("Invalid data provided.");
        }
        try
        {
            await purposeService.RemoveUnpaidContributionLogAsync(unpaidToRemove.MemberId, unpaidToRemove.ContributionPurposeId);
            logger.LogInformation("Successfully removed unpaid contribution log for MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove.MemberId, unpaidToRemove.ContributionPurposeId);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing unpaid contribution log for MemberId: {MemberId}, ContributionPurposeId: {ContributionPurposeId}", unpaidToRemove.MemberId, unpaidToRemove.ContributionPurposeId);
            return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while processing your request.");
        }
    }
}
