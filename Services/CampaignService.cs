using GroupProject325.Data;
using GroupProject325.Models;
using Microsoft.EntityFrameworkCore;

namespace GroupProject325.Services;

public enum CampaignResult { Ok, NotFound, Forbidden, Failed }

public record MemberOutcome(bool Ok, string Message);

public record GmCampaignInfo(
    Campaign Campaign,
    List<CampaignMember> Members);

/// <summary>
/// All campaign reads/writes. Methods take the acting user's Id so GM checks are enforced
/// here, not only in the UI. Each call uses its own short-lived DbContext (safe for Blazor Server).
/// </summary>
public class CampaignService(IDbContextFactory<LedgerContext> factory)
{
    public async Task<List<Campaign>> GetAllAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Campaigns.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<HashSet<int>> GetGmCampaignIdsAsync(Guid userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var ids = await db.CampaignMembers
            .Where(m => m.UserId == userId && m.Role == CampaignRole.GM)
            .Select(m => m.CampaignId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task<Campaign?> GetAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Campaigns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<bool> IsGmAsync(int campaignId, Guid userId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await IsGmAsync(db, campaignId, userId);
    }

    private static Task<bool> IsGmAsync(LedgerContext db, int campaignId, Guid userId) =>
        db.CampaignMembers.AnyAsync(m =>
            m.CampaignId == campaignId &&
            m.UserId == userId &&
            m.Role == CampaignRole.GM);

    // Transfers GM ownership to another existing campaign member.
    public async Task<MemberOutcome> TransferGmAsync(
        int campaignId,
        Guid currentGmId,
        Guid newGmId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Confirm the acting user is the current GM.
        var currentGm = await db.CampaignMembers.FirstOrDefaultAsync(m =>
            m.CampaignId == campaignId &&
            m.UserId == currentGmId &&
            m.Role == CampaignRole.GM);

        if (currentGm == null)
            return new(false, "Only the current GM can transfer ownership.");

        if (currentGmId == newGmId)
            return new(false, "You are already the GM.");

        // The new GM must already belong to this campaign.
        var newGm = await db.CampaignMembers
            .Include(m => m.User)
            .FirstOrDefaultAsync(m =>
                m.CampaignId == campaignId &&
                m.UserId == newGmId);

        if (newGm == null || newGm.User == null)
            return new(false, "The new GM must already be a campaign member.");

        var campaign = await db.Campaigns.FindAsync(campaignId);

        if (campaign == null)
            return new(false, "Campaign not found.");

        // Transfer the role and update the displayed GM name.
        currentGm.Role = CampaignRole.Member;
        newGm.Role = CampaignRole.GM;
        campaign.GameMaster = newGm.User.UserName;
        campaign.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new(true, $"GM ownership transferred to {newGm.User.UserName}.");
    }

    // Gets campaigns managed by a user and their eligible replacement GMs.
    public async Task<List<GmCampaignInfo>> GetGmCampaignsAsync(Guid userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        var campaigns = await db.CampaignMembers
            .Where(m => m.UserId == userId && m.Role == CampaignRole.GM)
            .Select(m => m.CampaignId)
            .ToListAsync();

        var result = new List<GmCampaignInfo>();

        foreach (var campaignId in campaigns)
        {
            var campaign = await db.Campaigns
                .FirstOrDefaultAsync(c => c.Id == campaignId);

            if (campaign == null)
                continue;

            var members = await db.CampaignMembers
                .Include(m => m.User)
                .Where(m => m.CampaignId == campaignId && m.UserId != userId)
                .ToListAsync();

            result.Add(new GmCampaignInfo(campaign, members));
        }

        return result;
    }

    // Only the four editable fields are copied, so callers can't set CreatedAt or MemberPermissions.
    public async Task<Campaign> CreateAsync(Campaign input, Guid userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        var campaign = new Campaign
        {
            Title = input.Title,
            Description = input.Description,
            GameMaster = input.GameMaster,
            System = input.System,
            CreatedAt = DateTime.UtcNow
        };

        db.Campaigns.Add(campaign);
        db.CampaignMembers.Add(new CampaignMember
        {
            Campaign = campaign,
            UserId = userId,
            Role = CampaignRole.GM
        });

        await db.SaveChangesAsync();
        return campaign;
    }

    public async Task<CampaignResult> UpdateAsync(int id, Campaign input, Guid userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        if (!await IsGmAsync(db, id, userId)) return CampaignResult.Forbidden;

        var existing = await db.Campaigns.FindAsync(id);
        if (existing == null) return CampaignResult.NotFound;

        existing.Title = input.Title;
        existing.Description = input.Description;
        existing.GameMaster = input.GameMaster;
        existing.System = input.System;
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return CampaignResult.Ok;
    }


    public async Task<CampaignResult> DeleteAsync(int id, Guid userId)
    {
        // Create a separate DbContext for this database operation.
        await using var db = await factory.CreateDbContextAsync();

        // Verify that the user is the GM before allowing campaign deletion.
        if (!await IsGmAsync(db, id, userId))
            return CampaignResult.Forbidden;

        var campaign = await db.Campaigns.FindAsync(id);

        // Return NotFound if the campaign no longer exists.
        if (campaign == null)
            return CampaignResult.NotFound;

        try
        {
            // Mark the campaign for deletion.
            db.Campaigns.Remove(campaign);

            // Apply the deletion to the database.
            await db.SaveChangesAsync();

            return CampaignResult.Ok;
        }
        catch (DbUpdateException ex)
        {
            // Log database errors, such as foreign key constraint violations.
            Console.WriteLine($"Campaign delete database error: {ex}");

            return CampaignResult.Failed;
        }
    }


    // ---------- Members ----------

    public async Task<List<CampaignMember>> GetMembersAsync(int campaignId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.CampaignMembers.AsNoTracking()
            .Include(m => m.User)
            .Where(m => m.CampaignId == campaignId)
            .ToListAsync();
    }

    public async Task<MemberOutcome> AddMemberAsync(int campaignId, Guid actingUserId, string username, CampaignRole role)
    {
        await using var db = await factory.CreateDbContextAsync();

        if (!await IsGmAsync(db, campaignId, actingUserId))
            return new(false, "Only the GM can add members.");

        if (role == CampaignRole.GM)
            return new(false, "A campaign can only have one GM.");

        var userToAdd = await db.Users.FirstOrDefaultAsync(u => u.UserName == username);
        if (userToAdd == null)
            return new(false, "No user found with that name.");

        var alreadyMember = await db.CampaignMembers.AnyAsync(m =>
            m.CampaignId == campaignId && m.UserId == userToAdd.Id);
        if (alreadyMember)
            return new(false, "That user is already in this campaign.");

        db.CampaignMembers.Add(new CampaignMember
        {
            CampaignId = campaignId,
            UserId = userToAdd.Id,
            Role = role
        });
        await db.SaveChangesAsync();

        return new(true, $"{userToAdd.UserName} added.");
    }

    public async Task<MemberOutcome> RemoveMemberAsync(int campaignId, Guid actingUserId, Guid userId)
    {
        await using var db = await factory.CreateDbContextAsync();

        if (!await IsGmAsync(db, campaignId, actingUserId))
            return new(false, "Only the GM can remove members.");

        var member = await db.CampaignMembers.FirstOrDefaultAsync(m =>
            m.CampaignId == campaignId && m.UserId == userId);
        if (member == null)
            return new(true, "");

        // Don't let the GM be removed and orphan the campaign
        if (member.Role == CampaignRole.GM || member.UserId == actingUserId)
            return new(false, "The GM can't be removed.");

        db.CampaignMembers.Remove(member);
        await db.SaveChangesAsync();
        return new(true, "Member removed.");
    }
}