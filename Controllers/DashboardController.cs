using GroupProject325.Data;
using GroupProject325.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GroupProject325.Controllers;

// The ledger dashboard: the page a signed-in user lands on to see their campaigns
// and pick one (FR-3). Everything here requires a signed-in user.
[Authorize]
public class DashboardController : LedgerControllerBase
{
    public DashboardController(LedgerContext context) : base(context)
    {
    }

    // GET: /Dashboard
    // Shows one card for each campaign the signed-in user belongs to.
    public async Task<IActionResult> Index()
    {
        var current = await GetCurrentUserAsync();
        if (current == null)
        {
            // Signed in with OAuth but not registered yet: send them to register.
            return RedirectToAction("Create", "Users");
        }

        // The user's memberships, selecting only the fields the cards need. Including
        // Campaign.Members here would loop (Member -> Campaign -> Members -> Member),
        // which EF Core doesn't allow in a no-tracking query, so the member count is
        // worked out in the query instead.
        var memberships = await _context.CampaignMembers
            .AsNoTracking()
            .Where(m => m.UserId == current.Id)
            .Select(m => new
            {
                m.CampaignId,
                m.Role,
                Title = m.Campaign!.Title,
                System = m.Campaign.System,
                MemberCount = m.Campaign.Members.Count
            })
            .ToListAsync();

        var campaignIds = memberships.Select(m => m.CampaignId).ToList();

        // Load the encounters and add them up in memory. SQLite can't sum decimal
        // columns in a query, so GoldReward is totaled here instead of in the database.
        var encounters = await _context.Encounters
            .AsNoTracking()
            .Where(e => campaignIds.Contains(e.CampaignId))
            .Select(e => new { e.CampaignId, e.GoldReward, e.XpReward, e.RewardsApplied })
            .ToListAsync();

        var cards = memberships
            .Select(m =>
            {
                var inCampaign = encounters.Where(e => e.CampaignId == m.CampaignId).ToList();
                var applied = inCampaign.Where(e => e.RewardsApplied).ToList();

                return new CampaignCard
                {
                    CampaignId = m.CampaignId,
                    Title = m.Title,
                    System = m.System,
                    Role = m.Role,
                    MemberCount = m.MemberCount,
                    EncounterCount = inCampaign.Count,
                    GoldEarned = applied.Sum(e => e.GoldReward),
                    XpEarned = applied.Sum(e => e.XpReward)
                };
            })
            .OrderBy(c => c.Role)      // GM campaigns first (GM is 0 in CampaignRole)
            .ThenBy(c => c.Title)
            .ToList();

        return View(new DashboardViewModel
        {
            UserName = current.UserName,
            Campaigns = cards
        });
    }

    // POST: /Dashboard/StartCampaign
    // Creates a campaign and makes the signed-in user its GM (FR-5, FR-6).
    // Only Title and System are bound from the form, to protect from overposting.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartCampaign([Bind("Title,System")] Campaign campaign)
    {
        var current = await GetCurrentUserAsync();
        if (current == null)
        {
            return RedirectToAction("Create", "Users");
        }

        // These are set on the server, not taken from the form.
        campaign.GameMaster = current.UserName;
        if (string.IsNullOrWhiteSpace(campaign.System))
        {
            campaign.System = "System-Agnostic";
        }
        ModelState.Remove("GameMaster");
        ModelState.Remove("System");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please enter a campaign title of 100 characters or fewer.";
            return RedirectToAction(nameof(Index));
        }

        campaign.CreatedAt = DateTime.UtcNow;

        // The creator becomes the GM. Saving the campaign saves this membership too.
        campaign.Members.Add(new CampaignMember
        {
            UserId = current.Id,
            Role = CampaignRole.GM
        });

        _context.Campaigns.Add(campaign);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}