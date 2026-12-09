using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using GroupProject325.Data;
using GroupProject325.Models;

namespace GroupProject325.Services;

public record AccountDeleteOutcome(bool Success, string Message);

public class UserService(
    AuthenticationStateProvider authProvider,
    IDbContextFactory<LedgerContext> factory)
{
    private async Task<ClaimsPrincipal> GetPrincipalAsync()
        => (await authProvider.GetAuthenticationStateAsync()).User;

    // Reads the provider name and provider user ID from the 
    // signed-in OAuth identity.
    // Same logic as LedgerControllerBase.GetOAuthIdentity().
    public async Task<(string? Provider, string? Subject)> GetOAuthIdentityAsync()
    {
        var principal = await GetPrincipalAsync();
        var claim = principal.FindFirst(ClaimTypes.NameIdentifier);
        return (claim?.Issuer, claim?.Value);
    }

    // The email claim, used when registering a new user.
    public async Task<string?> GetEmailAsync()
        => (await GetPrincipalAsync()).FindFirstValue(ClaimTypes.Email);

    // Finds the User row that matches the signed-in OAuth identity.
    // Same logic as LedgerControllerBase.GetCurrentUserAsync().
    public async Task<User?> GetCurrentUserAsync()
    {
        var (provider, subject) = await GetOAuthIdentityAsync();
        if (string.IsNullOrWhiteSpace(provider) || string.IsNullOrWhiteSpace(subject))
            return null;

        await using var db = await factory.CreateDbContextAsync();
        return await db.Users.FirstOrDefaultAsync(u =>
            u.OAuthProvider == provider && u.OAuthSubject == subject);
    }

    public async Task<bool> SharesCampaignAsync(Guid userId, Guid otherUserId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.CampaignMembers.AnyAsync(m =>
            m.UserId == otherUserId &&
            db.CampaignMembers.Any(c => c.UserId == userId && c.CampaignId == m.CampaignId));
    }

    // Deletes the currently signed-in user's account and personal data.
    public async Task<AccountDeleteOutcome> DeleteAccountAsync()
    {
        // Get the signed-in user's OAuth identity.
        var (provider, subject) = await GetOAuthIdentityAsync();

        if (string.IsNullOrWhiteSpace(provider) ||
            string.IsNullOrWhiteSpace(subject))
        {
            return new(false, "Unable to verify your account.");
        }

        await using var db = await factory.CreateDbContextAsync();

        var user = await db.Users.FirstOrDefaultAsync(u =>
            u.OAuthProvider == provider &&
            u.OAuthSubject == subject);

        if (user == null)
            return new(false, "Your account could not be found.");

        // The user must transfer or delete every campaign they manage first.
        var managesCampaigns = await db.CampaignMembers.AnyAsync(m =>
            m.UserId == user.Id &&
            m.Role == CampaignRole.GM);

        if (managesCampaigns)
        {
            return new(false,
                "You must transfer or delete your GM campaigns before deleting your account.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            // Find the user's personal inventory.
            var inventory = await db.UserInventories
                .FirstOrDefaultAsync(i => i.UserId == user.Id);

            if (inventory != null)
            {
                // Find all personal inventory items.
                var itemIds = await db.Items
                    .Where(i => i.UserInventoryId == inventory.Id)
                    .Select(i => i.Id)
                    .ToListAsync();

                // Remove property values before deleting their items.
                var propertyValues = await db.ItemPropertyValues
                    .Where(v => itemIds.Contains(v.ItemId))
                    .ToListAsync();

                db.ItemPropertyValues.RemoveRange(propertyValues);

                var items = await db.Items
                    .Where(i => i.UserInventoryId == inventory.Id)
                    .ToListAsync();

                db.Items.RemoveRange(items);

                // Remove the user's personal resource history.
                var minorItems = await db.MinorItem
                    .Where(i => i.UserInventoryId == inventory.Id)
                    .ToListAsync();

                db.MinorItem.RemoveRange(minorItems);

                db.UserInventories.Remove(inventory);
            }

            // Remove the user's campaign memberships.
            var memberships = await db.CampaignMembers
                .Where(m => m.UserId == user.Id)
                .ToListAsync();

            db.CampaignMembers.RemoveRange(memberships);

            // Delete the user. Characters are configured to cascade,
            // and encounter creator references are configured to become null.
            db.Users.Remove(user);

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new(true, "Your account was deleted.");
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();

            return new(false,
                "Something went wrong while deleting your account. Please try again.");
        }
    }
}