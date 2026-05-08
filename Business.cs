using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FranchiseMonitoring.Models
{
    public class Business
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string Type { get; set; } = string.Empty; // e.g., Fast Food, Retail
        
        public int OwnerId { get; set; }
        
        [ForeignKey("OwnerId")]
        public User? Owner { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        public ICollection<Franchise> Franchises { get; set; } = new List<Franchise>();
    }
}
