using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GroupProject325.Data;
using GroupProject325.Models;
using System.Security.Claims;
using GroupProject325.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace GroupProject325.Controllers;
public class CampaignInventoryController : Controller
{
    private readonly LedgerContext _context;
    private readonly IAuthorizationService _authorizationService;
    public CampaignInventoryController(LedgerContext context, IAuthorizationService authorization)
    {
        _context = context;
        _authorizationService = authorization;
    }

    // GET: /CampaignInventory/Details/{id}
    public async Task<IActionResult> Details(int? id, string? section)
    {
        if (id == null)
        {
            return NotFound();
        }

        var campaign = await _context.Campaigns
            .FirstOrDefaultAsync(c => c.Id == id);

        if (campaign == null)
        {
            return NotFound();
        }

        var claim = User.FindFirst(ClaimTypes.NameIdentifier);

        if (claim == null)
        {
            return Challenge();
        }
        
        var user = await _context.Users.FirstOrDefaultAsync(u =>
            u.OAuthProvider == claim.Issuer &&
            u.OAuthSubject == claim.Value);
        if (user == null)
        {
            return NotFound();
        }

        var result = await _authorizationService.AuthorizeAsync(User, campaign, new CampaignPermissionRequirement(CampaignPermission.ViewPartyInventory));
        if (!result.Succeeded)
        {
            return Forbid();
        }
        var userInventory = await _context.UserInventories
            .FirstOrDefaultAsync(ui => ui.UserId == user.Id);
        
        var campaignInventory = await _context.CampaignInventories
            .Include(ci => ci.Items)
            .FirstOrDefaultAsync(ci => ci.CampaignId == id);
        if (campaignInventory == null)
        {
            campaignInventory = new CampaignInventory
            {
                CampaignId = campaign.Id,
                Campaign = campaign
            };
        }

        var personalItems = campaignInventory.Items
            .Where(i => userInventory != null &&
                i.UserInventoryId == userInventory.Id)
            .ToList();

        var minorItems = await _context.MinorItem
            .Where(mi => mi.CampaignId == id)
            .ToListAsync();
        
        var personalMinorItems = minorItems
            .Where(mi => userInventory != null &&
                mi.UserInventoryId == userInventory.Id)
                .ToList();

        var gold = minorItems
            .Where(mi => mi.ResourceType == ResourceType.Gold)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);

        var silver = minorItems
            .Where(mi => mi.ResourceType == ResourceType.Silver)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);
        
        var copper = minorItems
            .Where(mi => mi.ResourceType == ResourceType.Copper)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);

        var personalGold = personalMinorItems
            .Where(mi => mi.ResourceType == ResourceType.Gold)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);
        
        var personalSilver = personalMinorItems
            .Where(mi => mi.ResourceType == ResourceType.Silver)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);
        
        var personalCopper = personalMinorItems
            .Where(mi => mi.ResourceType == ResourceType.Copper)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);

        var xp = personalMinorItems
            .Where(mi => mi.ResourceType == ResourceType.XP)
            .Sum(mi => mi.TransactionType == TransactionType.Add
                ? mi.Quantity
                : -mi.Quantity);

        var viewModel = new CampaignInventoryView
        {
            CampaignId = campaign.Id,
            CampaignName = campaign.Title,
            Items = campaignInventory.Items,
            PersonalItems = personalItems,
            Gold = gold,
            Silver = silver,
            Copper = copper,
            PersonalGold = personalGold,
            PersonalSilver = personalSilver,
            PersonalCopper = personalCopper,
            XP = xp
        };

        ViewData["Section"] = section;
        return View(viewModel);
    }
}