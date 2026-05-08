using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace FranchiseMonitoring.Models
{
    public class Metric
    {
        [Key]
        public int Id { get; set; }
        
        public int FranchiseId { get; set; }
        
        [ForeignKey("FranchiseId")]
        public Franchise? Franchise { get; set; }
        
        [Precision(18, 2)]
        public decimal Sales { get; set; }
        [Precision(18, 2)]
        public decimal Revenue { get; set; }
        [Precision(18, 2)]
        public decimal Profit { get; set; }
        public int Orders { get; set; }
        public int Stock { get; set; }
        public double Quality { get; set; } // 0-100 or 0-5
        public int Employees { get; set; }
        public double Rating { get; set; } // 0-5
        
        // New fields for detailed reporting
        public string? ProductName { get; set; }
        public int QuantitySold { get; set; }
        [Precision(18, 2)]
        public decimal UnitPrice { get; set; }
        public int MinStockLevel { get; set; }
        public int SuccessfulOrders { get; set; }
        
        public DateTime DateRecorded { get; set; } = DateTime.Now;
    }
}
