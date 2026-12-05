using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GroupProject325.Models
{
    public class MinorItem
    {
        //Decide if we want to have a campaign ID
        public int? CampaignId { get; set; }
        public Campaign? Campaign { get; set; } 
        public int Id { get; set; }
        public int? CharacterId { get; set; }
        public Character? Character { get; set; }
        public ResourceType ResourceType { get; set; }
        
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
        public TransactionType TransactionType { get; set; }
        public string? Description { get; set; }
        public DateTime DateRecorded { get; set; } = DateTime.UtcNow;
        public Guid? UserInventoryId { get; set; }
        public UserInventory? UserInventory { get; set; }
    }

    public enum TransactionType
    {
        Add,
        Subtract
    }

    public enum ResourceType
    {
        Gold,
        Silver,
        Copper,
        XP
    }
}