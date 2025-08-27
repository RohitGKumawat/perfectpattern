using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PerfectPattern.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(256)]
        public string PasswordHash { get; set; }

        [StringLength(20)]
        public string PhoneNumber { get; set; }

        [StringLength(50)]
        public string Country { get; set; } = "UK";

        [StringLength(256)]
        public string Photo { get; set; } = "/images/defaultuser.png";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<Comment>? Comments { get; set; }
        public List<Cart>? Carts { get; set; }
        public List<Wishlist>? Wishlists { get; set; }
        public List<Order>? Orders { get; set; }
        public List<Design>? Designs { get; set; }
    }
}
