using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;

namespace Inventory_Management.Models
{
    [Table("ADMIN")]
    public class Admin
    {
        [Key]
        public int AdminID { get; set; }

        [MaxLength(50)]
        public string? FirstName { get; set; }

        [MaxLength(50)]
        public string? LastName { get; set; }

        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        // We map PasswordHash to the existing DB column "Password" so no immediate migration is needed.
        // Consider renaming the DB column to "PasswordHash" and migrating later for clarity.
        [Required]
        [StringLength(255)]
        [Column("Password")]
        public string PasswordHash { get; set; } = string.Empty;

        [NotMapped]
        public string FullName => $"{FirstName} {LastName}".Trim();

        // Navigation
        public ICollection<Assignment>? Assignments { get; set; }
    }
}