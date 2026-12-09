using GroupProject325.Data;
using GroupProject325.Models;
using Microsoft.EntityFrameworkCore;

namespace GroupProject325.Services;

// Placeholder: fill in once I see LedgerControllerBase.GetCurrentUserAsync.
public interface ICurrentUserService
{
    Task<User?> GetCurrentUserAsync();
}

public class DashboardService
{
    private readonly IDbContextFactory<LedgerContext> _factory;
    private readonly UserService _currentUser;

    public DashboardService(IDbContextFactory<LedgerContext> factory, UserService currentUser)
    {
        _factory = factory;
        _currentUser = currentUser;
    }

    // Returns null when the user is signed in but not registered yet.
    public async Task<DashboardViewModel?> GetDashboardAsync()
    {
        var current = await _currentUser.GetCurrentUserAsync();
        if (current == null) return null;

        await using var context = await _factory.CreateDbContextAsync();

        var memberships = await context.CampaignMembers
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

        // SQLite can't sum decimals in a query, so total GoldReward in memory.
        var encounters = await context.Encounters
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
            .OrderBy(c => c.Role)   // GM (0) first
            .ThenBy(c => c.Title)
            .ToList();

        return new DashboardViewModel { UserName = current.UserName, Campaigns = cards };
    }

    // Returns false if the user isn't registered.
    public async Task<bool> StartCampaignAsync(string title, string? system)
    {
        var current = await _currentUser.GetCurrentUserAsync();
        if (current == null) return false;

        var campaign = new Campaign
        {
            Title = title.Trim(),
            System = string.IsNullOrWhiteSpace(system) ? "System-Agnostic" : system.Trim(),
            GameMaster = current.UserName,
            CreatedAt = DateTime.UtcNow
        };

        campaign.Members.Add(new CampaignMember { UserId = current.Id, Role = CampaignRole.GM });

        await using var context = await _factory.CreateDbContextAsync();
        context.Campaigns.Add(campaign);
        await context.SaveChangesAsync();
        return true;
    }
}