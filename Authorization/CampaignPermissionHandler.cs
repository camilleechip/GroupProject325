using System.Security.Claims;
using GroupProject325.Data;
using GroupProject325.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GroupProject325.Authorization;

/// <summary>
/// A GM can do anything in their campaign. A Member can only do what the campaign's
/// MemberPermissions allow.
/// </summary>
public class CampaignPermissionHandler(IDbContextFactory<LedgerContext> factory)
    : AuthorizationHandler<CampaignPermissionRequirement, Campaign>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CampaignPermissionRequirement requirement,
        Campaign campaign)
    {
        var claim = context.User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim == null)
        {
            return;
        }

        await using var db = await factory.CreateDbContextAsync();
        var member = await db.CampaignMembers.AsNoTracking().FirstOrDefaultAsync(m =>
            m.CampaignId == campaign.Id &&
            m.User!.OAuthProvider == claim.Issuer &&
            m.User.OAuthSubject == claim.Value);
        if (member == null)
        {
            return;
        }

        if (member.Role == CampaignRole.GM || campaign.MemberPermissions.HasFlag(requirement.Permission))
        {
            context.Succeed(requirement);
        }
    }
}