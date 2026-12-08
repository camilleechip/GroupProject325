using GroupProject325.Data;
using GroupProject325.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Gives us [Authorize], which makes users log in before using these pages
using Microsoft.AspNetCore.Authorization;

// Lets us build dropdown lists (SelectList)
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GroupProject325.Controllers;

// Handles creating encounters and giving their rewards to the campaign
// The GM makes an encounter, adds items to it, then applies it.
// Once applied, items can't be changed and the encounter can't be deleted or applied again.
// The GM can still fix the gold and xp, and only the difference goes to the campaign.

// [Authorize] = you must be logged in to use any encounter page
[Authorize]
public class EncounterController : LedgerControllerBase
{
    // ASP.NET passes in the database, and we hand it to LedgerControllerBase,
    // which stores it as _context and gives us GetCurrentUserAsync()
    public EncounterController(LedgerContext context) : base(context)
    {
    }
    // GET: /Encounter
    // Shows a list of all the encounters
    public async Task<IActionResult> Index()
    {
        // TODO: permission check, only show encounters for the user's campaign
        // Get every encounter, newest first
        var encounters = await _context.Encounters
            // Sort by the date it was made, newest at the top
            .OrderByDescending(e => e.CreatedAt)
            // Run the query and turn the results into a list
            .ToListAsync();
        // Send the list to the Index page to show it
        return View(encounters);
    }
    // GET: /Encounter/Details/{id}
    // Shows one encounter and the items it gives out
    public async Task<IActionResult> Details(Guid id)
    {
        // TODO: permission check, make sure the user is in this encounter's campaign

        // Find the encounter with this id
        var encounter = await _context.Encounters
            // Also load the items attached to this encounter
            .Include(e => e.Items)
            // Also load the campaign this encounter is in, so we can check permissions
            .Include(e => e.Campaign)
            // Get the first match, or null if there isn't one
            .FirstOrDefaultAsync(e => e.Id == id);

        // If no encounter has that id, show a 404 not found page
        if (encounter == null) return NotFound();

        // Send the encounter (with its items) to the Details page
        return View(encounter);

    }

    // GET: /Encounter/Create
    // Shows the empty form, with a dropdown of campaigns you're the GM of
    public async Task<IActionResult> Create()
    {
        // Get the campaigns this user is the GM of
        var campaigns = await GetGmCampaignsAsync();

        // Can't make an encounter without a campaign to put it in
        if (campaigns.Count == 0)
        {
            TempData["Error"] = "You need to be the GM of a campaign before you can create encounters.";
            return RedirectToAction("Index");
        }

        // Fill the dropdown: show each campaign's Title, but send its Id
        ViewBag.CampaignId = new SelectList(campaigns, "Id", "Title");

        // Show the blank Create page
        return View();
    }

    // POST: /Encounter/Create
    // Runs when the GM submits the Create form
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Description,GoldReward,XpReward,CampaignId")] Encounter encounter)
    {
        // Who is logged in?
        var user = await GetCurrentUserAsync();

        // Logged in with Google but never registered? Send them to the register page first
        if (user == null) return Redirect("/users/create");

        // The campaign comes from the form, so double-check this user really is its GM
        if (!await IsGmAsync(encounter.CampaignId)) return NotGm();

        // Check the rules on the model ([Required], [Range], etc.)
        if (!ModelState.IsValid)
        {
            // The dropdown needs filling again when the form is shown a second time,
            // and the last number keeps their chosen campaign selected
            ViewBag.CampaignId = new SelectList(await GetGmCampaignsAsync(), "Id", "Title", encounter.CampaignId);
            return View(encounter);
        }

        // The GM who made this encounter is whoever is logged in
        encounter.CreatedByUserId = user.Id;

        // Add the new encounter and save it
        _context.Encounters.Add(encounter);
        await _context.SaveChangesAsync();

        // Go to the new encounter's Details page so the GM can add items
        return RedirectToAction("Details", new { id = encounter.Id });
    }

    // GET: /Encounter/Edit/{id}
    // Shows the Edit form filled in with the encounter's current values
    public async Task<IActionResult> Edit(Guid id)
    {
        // TODO: permission check, only the GM can edit encounters

        // Look up the encounter by its id
        var encounter = await _context.Encounters.FindAsync(id);

        // If it doesn't exist, show a 404 not found page
        if (encounter == null) return NotFound();

        // Show the Edit page with the current values filled in
        return View(encounter);
    }

    // POST: /Encounter/Edit/{id}
    // Runs when the GM submits the Edit form
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Title,Description,GoldReward,XpReward")] Encounter form)
    {
        // TODO: permission check, only the GM can edit encounters

        // Check the rules on the model
        // If something is wrong, show the form again with the error messages
        if (!ModelState.IsValid) return View(form);

        // Load the saved version of the encounter from the database
        var encounter = await _context.Encounters.FindAsync(id);

        // If it doesn't exist, show a 404 not found page
        if (encounter == null) return NotFound();

        // If the rewards were already given out, the campaign needs to be corrected too
        if (encounter.RewardsApplied)
        {
            // Work out how much the rewards changed
            // positive = the GM gave more, negative = the GM gave less
            var goldDifference = form.GoldReward - encounter.GoldReward;
            var xpDifference = form.XpReward - encounter.XpReward;
            // TODO: once Campaign has Gold and Experience, apply the difference:
            // var campaign = await _context.Campaigns.FindAsync(encounter.CampaignId);
            // if (campaign == null) return NotFound();
            //
            // Don't let a correction take the campaign below zero
            // if (campaign.Gold + goldDifference < 0)
            // {
            //     TempData["Error"] = "The campaign doesn't have enough gold left to take that much back.";
            //     return RedirectToAction("Details", new { id });
            // }
            //
            // campaign.Gold += goldDifference;
            // campaign.Experience += xpDifference;
        }

        // Copy the form values onto the saved encounter
        // (fields not on the form, like CampaignId and CreatedAt, stay the same)
        encounter.Title = form.Title;
        encounter.Description = form.Description;
        encounter.GoldReward = form.GoldReward;
        encounter.XpReward = form.XpReward;

        // Record when it was changed
        encounter.UpdatedAt = DateTime.UtcNow;

        // Save the changes (and the campaign correction, once that's added)
        await _context.SaveChangesAsync();

        // Go back to the Details page to see the updated encounter
        return RedirectToAction("Details", new { id });
    }

    // POST: /Encounter/AddItem
    // Adds a reward item like a sword or potions to an encounter.
    // The form for this sits on the encounter's Details page.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddItem(Guid encounterId, [Bind("Name,Description,Value,Weight,Quantity")] Item item)
    {
        // Find the encounter, and load its current items too
        var encounter = await _context.Encounters
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == encounterId);

        // If no encounter has that id, show a 404 not found page
        if (encounter == null) return NotFound();

        // Only this campaign's GM can do this
        if (!await IsGmAsync(encounter.CampaignId)) return NotGm();

        // Items can't be added after the rewards were given out,
        // because the campaign already received this encounter's items
        if (encounter.RewardsApplied) return Locked(encounterId);

        // Check the item's rules from Item.cs (name required, no negative value, etc.)
        // If something is wrong, go back to Details and show an error message
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "That item has invalid values. Check the name, value, weight, and quantity.";
            return RedirectToAction("Details", new { id = encounterId });
        }

        // Attach the new item to this encounter
        // EF Core will save the item and set its hidden EncounterId for us
        encounter.Items.Add(item);

        // Record when the encounter was last changed
        encounter.UpdatedAt = DateTime.UtcNow;

        // Save the new item (nothing is saved until this runs)
        await _context.SaveChangesAsync();

        // Go back to the Details page so the GM sees the item in the list
        return RedirectToAction("Details", new { id = encounterId });
    }

    // POST: /Encounter/Delete/{id}
    // Deletes an encounter and its items.
    // Only allowed before the rewards are given out, so the ledger history stays correct.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Find the encounter, and load its items too so they can be deleted with it
        var encounter = await _context.Encounters
            .Include(e => e.Items)
            .FirstOrDefaultAsync(e => e.Id == id);

        // If no encounter has that id, show a 404 not found page
        if (encounter == null) return NotFound();

        // Only this campaign's GM can do this
        if (!await IsGmAsync(encounter.CampaignId)) return NotGm();

        // Can't delete after the rewards were given out.
        // The campaign already got the gold, xp, and items, so deleting this
        // would erase where they came from and break the ledger history.
        if (encounter.RewardsApplied) return Locked(id);

        // The items were never given to anyone (rewards weren't applied),
        // so delete them along with the encounter instead of leaving them behind
        _context.Items.RemoveRange(encounter.Items);

        // Delete the encounter itself
        _context.Encounters.Remove(encounter);

        // Actually delete everything (nothing is removed until this runs)
        await _context.SaveChangesAsync();

        // The encounter is gone, so go back to the list of encounters
        return RedirectToAction("Index");
    }

    // POST: /Encounter/ApplyRewards/{id}
    // Gives the encounter's gold, xp, and items to its campaign, then locks the encounter.
    // This can only happen once, so nothing is ever given out twice.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyRewards(Guid id)
    {
        // Find the encounter, and load its items and its campaign too,
        // because the rewards are going from the encounter to the campaign
        var encounter = await _context.Encounters
            .Include(e => e.Items)
            .Include(e => e.Campaign)
            .FirstOrDefaultAsync(e => e.Id == id);

        // If no encounter has that id, show a 404 not found page
        if (encounter == null) return NotFound();

        // Only this campaign's GM can hand out its rewards.
        // (This comes after loading the encounter, because we need it to know which campaign it's in.)
        if (!await IsGmAsync(encounter.CampaignId)) return NotGm();

        // Rewards can only be given out once.
        // If they were already applied, stop here so nothing is given twice.
        if (encounter.RewardsApplied) return Locked(id);

        // The rewards need somewhere to go. If the campaign is missing
        // (for example, it was deleted), show an error instead of crashing.
        if (encounter.Campaign == null)
        {
            TempData["Error"] = "This encounter isn't linked to a campaign, so the rewards have nowhere to go.";
            return RedirectToAction("Details", new { id });
        }

        // Campaign inventory page adds up every Gold MinorItem row for a campaign,
        // so adding one row here makes the reward show up in the party's gold.
        // UserInventoryId is left empty because the gold belongs to the whole party, not one person.
        // MinorItem quantity has to be at least 1, so skip this if there's no gold reward.
        if (encounter.GoldReward > 0)
        {
            _context.MinorItem.Add(new MinorItem
            {
                CampaignId = encounter.CampaignId,
                ResourceType = ResourceType.Gold,
                TransactionType = TransactionType.Add,
                Quantity = encounter.GoldReward,
                // The description doubles as a history record of where the gold came from
                Description = $"Encounter reward: {encounter.Title}"
            });
        }

        // XP is personal (it's counted per person's inventory),
        // so every player in the campaign gets their own XP row.
        if (encounter.XpReward > 0)
        {
            // Find the user ids of every player in this campaign (Members only, not the GM)
            var playerIds = await _context.CampaignMembers
                .Where(m => m.CampaignId == encounter.CampaignId && m.Role == CampaignRole.Member)
                .Select(m => m.UserId)
                .ToListAsync();

            // Load those players' personal inventories.
            // Every user gets one when they register, so each player should have one.
            var playerInventories = await _context.UserInventories
                .Where(i => playerIds.Contains(i.UserId))
                .ToListAsync();

            // Give each player their own XP row
            foreach (var inventory in playerInventories)
            {
                _context.MinorItem.Add(new MinorItem
                {
                    CampaignId = encounter.CampaignId,
                    UserInventoryId = inventory.Id,
                    ResourceType = ResourceType.XP,
                    TransactionType = TransactionType.Add,
                    Quantity = encounter.XpReward,
                    Description = $"Encounter reward: {encounter.Title}"
                });
            }
        }

        // Find this campaign's shared (party) inventory
        var campaignInventory = await _context.CampaignInventories
            .FirstOrDefaultAsync(ci => ci.CampaignId == encounter.CampaignId);

        // If the campaign doesn't have one yet, make it (same as Camille's ItemController does)
        if (campaignInventory == null)
        {
            campaignInventory = new CampaignInventory
            {
                CampaignId = encounter.CampaignId,
                Campaign = encounter.Campaign
            };
            _context.CampaignInventories.Add(campaignInventory);
        }

        // Put each reward item into the party inventory.
        // EF Core fills in the hidden CampaignInventoryId link for us when we save.
        foreach (var item in encounter.Items)
        {
            campaignInventory.Items.Add(item);
        }

        // Lock the encounter so the same rewards can never be given out again
        encounter.RewardsApplied = true;

        // Record when it was last changed (this is when the rewards were given)
        encounter.UpdatedAt = DateTime.UtcNow;

        // Save everything at once: the lock, the gold, the xp, and the items.
        // If anything fails, nothing is saved, so the campaign and encounter can't get out of sync.
        await _context.SaveChangesAsync();

        // Go back to the Details page, which will now show the encounter as applied
        return RedirectToAction("Details", new { id });
    }

    // Finds every campaign where the logged-in user is the GM.
    // The Create page uses this list for its campaign dropdown.
    private async Task<List<Campaign>> GetGmCampaignsAsync()
    {
        // Who is logged in?
        var user = await GetCurrentUserAsync();

        // Nobody registered = no campaigns, so return an empty list
        if (user == null) return new List<Campaign>();

        // Get the campaigns that have this user as a GM member, sorted A to Z
        return await _context.Campaigns
            .Where(c => c.Members.Any(m => m.UserId == user.Id && m.Role == CampaignRole.GM))
            .OrderBy(c => c.Title)
            .ToListAsync();
    }

    // Shows "only the GM can do that" and sends the user back to the encounter list.
    private IActionResult NotGm()
    {
        TempData["Error"] = "Only the campaign's GM can do that.";
        return RedirectToAction("Index");
    }

    // Checks whether the logged-in user is the GM of the given campaign.
    // Returns false if nobody is logged in, they haven't registered yet,
    // or they're only a Member of that campaign.
    private async Task<bool> IsGmAsync(int campaignId)
    {
        // Find the User row for whoever is logged in (from LedgerControllerBase)
        var user = await GetCurrentUserAsync();

        // Signed in with Google but never registered on the Users page = no User row
        if (user == null) return false;

        // Look for a CampaignMember row saying this user is the GM of this campaign
        return await _context.CampaignMembers.AnyAsync(m =>
            m.CampaignId == campaignId &&
            m.UserId == user.Id &&
            m.Role == CampaignRole.GM);
    }

    // Shows an error when someone tries to change an encounter whose rewards
    // were already given out, then sends them back to the Details page.
    // It's private because it's a helper, not a page anyone can visit.
    private IActionResult Locked(Guid id)
    {
        // TempData keeps the message through the redirect so the page can show it
        TempData["Error"] = "This encounter's rewards were already given out, so it can't be changed.";
        return RedirectToAction("Details", new { id });
    }
}
