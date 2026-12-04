namespace GroupProject325.Models;

/// <summary>
/// Everything the ledger dashboard page needs. It is not a database table: the
/// DashboardController fills it in and the view only displays it.
/// </summary>
public class DashboardViewModel
{
    // The signed-in user's display name, shown in the greeting.
    public string UserName { get; set; } = string.Empty;

    // One card for each campaign the user belongs to.
    public List<CampaignCard> Campaigns { get; set; } = new();
}

/// <summary>
/// The summary shown on one campaign card.
/// </summary>
public class CampaignCard
{
    public int CampaignId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string System { get; set; } = string.Empty;

    // The signed-in user's role in this campaign (GM or Member).
    public CampaignRole Role { get; set; }

    public int MemberCount { get; set; }
    public int EncounterCount { get; set; }

    // Gold and XP from encounters whose rewards have been applied. Campaign has no
    // Gold or Experience column yet, so these are added up from the encounters.
    public decimal GoldEarned { get; set; }
    public int XpEarned { get; set; }
}