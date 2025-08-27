using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PerfectPattern.Models
{
    public class Design
    {
        [Key]
        public int DesignId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [StringLength(20)]
        public string Size { get; set; }

        public string DesignData { get; set; } // JSON for design details

        [StringLength(256)]
        public string ExternalDesignUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserId")]
        public User User { get; set; }

        [ForeignKey("ProductId")]
        public Product Product { get; set; }
    }
}
