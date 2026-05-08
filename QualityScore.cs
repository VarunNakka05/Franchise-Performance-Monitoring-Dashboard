using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FranchiseMonitoring.Models
{
    public class QualityScore
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int FranchiseId { get; set; }
        
        [ForeignKey("FranchiseId")]
        public Franchise? Franchise { get; set; }
        
        [Range(0, 100)]
        public double Score { get; set; } = 0;

        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }
}
