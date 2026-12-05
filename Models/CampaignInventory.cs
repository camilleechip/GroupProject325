namespace GroupProject325.Models
{
    public class CampaignInventory
    {
        public int Id { get; set; }
        public int CampaignId { get; set; }
        public Campaign? Campaign { get; set; }
        public ICollection<Item> Items { get; set; } = new List<Item>();
    }
}