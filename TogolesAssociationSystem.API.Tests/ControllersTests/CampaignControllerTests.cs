        OkObjectResult ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<CampaignReadDto>(ok.Value);
        Assert.Equal(campaign.Id, dto.Id);
        Assert.Equal(campaign.CampaignName, dto.CampaignName);
