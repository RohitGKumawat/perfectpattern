using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PerfectPattern.Models
{
    public class ProductImage
    {
        [Key]
        public int ImageId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        [StringLength(256)]
        public string ImageUrl { get; set; }

        [ForeignKey("ProductId")]
        public Product Product { get; set; }
    }
}
