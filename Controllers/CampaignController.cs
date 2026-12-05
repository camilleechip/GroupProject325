using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GroupProject325.Data;
using GroupProject325.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;


namespace GroupProject325.Controllers;

public class CampaignController : Controller
{
    private readonly LedgerContext _context;

    public CampaignController(LedgerContext context)
    {
        _context = context;
    }

    // ---------- Helpers ----------

    private async Task<User?> GetCurrentUserAsync()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim == null) return null;

        return await _context.Users.FirstOrDefaultAsync(u =>
            u.OAuthProvider == claim.Issuer &&
            u.OAuthSubject == claim.Value);
    }

    private Task<bool> IsGmAsync(int campaignId, Guid userId) =>
        _context.CampaignMembers.AnyAsync(m =>
            m.CampaignId == campaignId &&
            m.UserId == userId &&
            m.Role == CampaignRole.GM);

    // GET: /Campaign or /Campaign/Index
    public async Task<IActionResult> Index()
    {
        var campaigns = await _context.Campaigns
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var gmCampaignIds = new HashSet<int>();
        var me = await GetCurrentUserAsync();
        if (me != null)
        {
            var ids = await _context.CampaignMembers
                .Where(m => m.UserId == me.Id && m.Role == CampaignRole.GM)
                .Select(m => m.CampaignId)
                .ToListAsync();
            gmCampaignIds = ids.ToHashSet();
        }

        ViewBag.GmCampaignIds = gmCampaignIds;
        return View(campaigns);
    }

    // GET: /Campaign/Details/{id}
    public async Task<IActionResult> Details(int? id)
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

        return View(campaign);
    }

    // GET: /Campaign/Create
    [Authorize]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /Campaign/Create
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Title,Description,GameMaster,System")] Campaign campaign)
    {
        if (ModelState.IsValid)
        {
            var user = await GetCurrentUserAsync();

            if (user == null)
                return Challenge();

            campaign.CreatedAt = DateTime.UtcNow;

            _context.Campaigns.Add(campaign);

            _context.CampaignMembers.Add(new CampaignMember
            {
                Campaign = campaign,
                UserId = user.Id,
                Role = CampaignRole.GM
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(campaign);
    }

    // GET: /Campaign/Edit/{id}
    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var me = await GetCurrentUserAsync();
        if (me == null) return Challenge();
        if (!await IsGmAsync(id.Value, me.Id)) return Forbid();

        var campaign = await _context.Campaigns.FindAsync(id);
        if (campaign == null)
        {
            return NotFound();
        }

        return View(campaign);
    }

    // POST: /Campaign/Edit/{id}
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,GameMaster,System")] Campaign campaign)
    {
        if (id != campaign.Id)
        {
            return NotFound();
        }

        var me = await GetCurrentUserAsync();
        if (me == null) return Challenge();
        if (!await IsGmAsync(id, me.Id)) return Forbid();

        if (ModelState.IsValid)
        {
            var existing = await _context.Campaigns.FindAsync(id);
            if (existing == null)
            {
                return NotFound();
            }

            existing.Title = campaign.Title;
            existing.Description = campaign.Description;
            existing.GameMaster = campaign.GameMaster;
            existing.System = campaign.System;
            existing.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        return View(campaign);
    }

    // GET: /Campaign/Delete/{id}
    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var me = await GetCurrentUserAsync();
        if (me == null) return Challenge();
        if (!await IsGmAsync(id.Value, me.Id)) return Forbid();

        var campaign = await _context.Campaigns
            .FirstOrDefaultAsync(c => c.Id == id);
        if (campaign == null)
        {
            return NotFound();
        }

        return View(campaign);
    }

    // POST: /Campaign/Delete/{id}
    [Authorize]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var me = await GetCurrentUserAsync();
        if (me == null) return Challenge();
        if (!await IsGmAsync(id, me.Id)) return Forbid();

        var campaign = await _context.Campaigns.FindAsync(id);
        if (campaign != null)
        {
            _context.Campaigns.Remove(campaign);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // ---------- Member management ----------

    // GET: /Campaign/Members/{id}
    [Authorize]
    public async Task<IActionResult> Members(int? id)
    {
        if (id == null) return NotFound();

        var campaign = await _context.Campaigns.FindAsync(id);
        if (campaign == null) return NotFound();

        var members = await _context.CampaignMembers
            .Include(m => m.User)
            .Where(m => m.CampaignId == id)
            .ToListAsync();

        var me = await GetCurrentUserAsync();
        ViewBag.IsGm = me != null && await IsGmAsync(campaign.Id, me.Id);

        return View(new CampaignMembersViewModel
        {
            Campaign = campaign,
            Members = members
        });
    }

    // POST: /Campaign/AddMember
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(int campaignId, string username, CampaignRole role)
    {
        var me = await GetCurrentUserAsync();
        if (me == null) return Challenge();

        if (!await IsGmAsync(campaignId, me.Id))
            return Forbid();

        if (role == CampaignRole.GM)
        {
            TempData["Error"] = "A campaign can only have one GM.";
            return RedirectToAction(nameof(Members), new { id = campaignId });
        }

        var userToAdd = await _context.Users
            .FirstOrDefaultAsync(u => u.UserName == username);   // change to Email, etc. if needed

        if (userToAdd == null)
        {
            TempData["Error"] = "No user found with that name.";
            return RedirectToAction(nameof(Members), new { id = campaignId });
        }

        var alreadyMember = await _context.CampaignMembers.AnyAsync(m =>
            m.CampaignId == campaignId && m.UserId == userToAdd.Id);

        if (alreadyMember)
        {
            TempData["Error"] = "That user is already in this campaign.";
            return RedirectToAction(nameof(Members), new { id = campaignId });
        }

        _context.CampaignMembers.Add(new CampaignMember
        {
            CampaignId = campaignId,
            UserId = userToAdd.Id,
            Role = role
        });
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{userToAdd.UserName} added.";
        return RedirectToAction(nameof(Members), new { id = campaignId });
    }

    // POST: /Campaign/RemoveMember
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveMember(int campaignId, Guid userId)
    {
        var me = await GetCurrentUserAsync();
        if (me == null) return Challenge();

        if (!await IsGmAsync(campaignId, me.Id))
            return Forbid();

        var member = await _context.CampaignMembers.FirstOrDefaultAsync(m =>
            m.CampaignId == campaignId && m.UserId == userId);

        if (member != null)
        {
            // Don't let the GM remove themselves and orphan the campaign
            if (member.UserId == me.Id)
            {
                TempData["Error"] = "The GM can't be removed.";
            }
            else
            {
                _context.CampaignMembers.Remove(member);
                await _context.SaveChangesAsync();
            }
        }

        return RedirectToAction(nameof(Members), new { id = campaignId });
    }
}