namespace GroupProject325.Models;

public class CampaignMembersViewModel
{
    public Campaign Campaign { get; set; } = null!;
    public List<CampaignMember> Members { get; set; } = new();
}