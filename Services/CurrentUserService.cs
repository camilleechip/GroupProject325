using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using GroupProject325.Data;
using GroupProject325.Models;

namespace GroupProject325.Services;

public class CurrentUserService(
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
}