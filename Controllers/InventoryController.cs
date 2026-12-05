using Microsoft.AspNetCore.Mvc;
using GroupProject325.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using GroupProject325.Authorization;
using GroupProject325.Models;

namespace GroupProject325.Controllers;
[Authorize]
public class InventoryController : Controller
{
    private readonly LedgerContext _context;
    private readonly IAuthorizationService _authorizationService;
    public InventoryController(LedgerContext context, IAuthorizationService authorization)
    {
        _context = context;
        _authorizationService = authorization;
    }

    public async Task<IActionResult> Index()
    {
        var campaigns = await _context.Campaigns.ToListAsync();

        var authorizedCampaign = new List<Campaign>();
        foreach (var campaign in campaigns)
        {
            var isAuthorized = await _authorizationService.AuthorizeAsync(User, campaign, new CampaignPermissionRequirement(CampaignPermission.ViewPartyInventory));
            if (isAuthorized.Succeeded)
            {
                authorizedCampaign.Add(campaign);
            }
        }
        return View(authorizedCampaign);
    }
}