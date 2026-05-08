using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FranchiseMonitoring.Models
{
    public class Franchise
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string Location { get; set; } = string.Empty;
        
        public int BusinessId { get; set; }
        
        [ForeignKey("BusinessId")]
        public Business? Business { get; set; }
        
        public int OwnerId { get; set; } // The Franchise Owner
        
        [ForeignKey("OwnerId")]
        public User? Owner { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        [Range(0, 100)]
        public double QualityScore { get; set; } = 0; // Assigned by Business Owner

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        public QualityScore? ScoreRecord { get; set; }

        public ICollection<Metric> Metrics { get; set; } = new List<Metric>();
    }
}
