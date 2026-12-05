namespace GroupProject325.Models
{
    public class CampaignInventoryView
    {
        public string CampaignName { get; set; } = string.Empty;
        public int CampaignId { get; set; }
        public int Gold { get; set; }
        public int Silver { get; set; }
        public int Copper { get; set; }
        public ICollection<Item> Items { get; set; } = new List<Item>();
       
        public int PersonalGold { get; set; }
        public int PersonalSilver { get; set; }
        public int PersonalCopper { get; set; }
        public int XP { get; set; }
        public ICollection<Item> PersonalItems { get; set; } = new List<Item>();
    }
}