using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Inventory_Management.Models
{
    [Table("ASSET")]
    public class Asset
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AssetID { get; set; }

        [MaxLength(100)]
        public string? AssetName { get; set; }

        [MaxLength(50)]
        public string? Type { get; set; }

        [MaxLength(100)]
        public string? Domain { get; set; }

        [MaxLength(50)]
        public string? OSType { get; set; }

        [MaxLength(100)]
        public string? OS { get; set; }

        [MaxLength(100)]
        public string? Model { get; set; }

        [MaxLength(100)]
        public string? Manufacturer { get; set; }

        [MaxLength(45)]
        [Column(TypeName = "VARCHAR(45)")]
        public string? IPAddress { get; set; }

        [MaxLength(50)]
        public string? Area { get; set; }

        [MaxLength(17)]
        [Column(TypeName = "VARCHAR(17)")]
        public string? MACAddress { get; set; }

        [Column(TypeName = "DATE")]
        public DateTime? PurchaseDate { get; set; }

        [Column(TypeName = "DATE")]
        public DateTime? WarrantyDate { get; set; }

        [MaxLength(100)]
        public string? Age { get; set; }

        [MaxLength(100)]
        public string? SerialNumber { get; set; }

        [MaxLength(50)]
        public string? AssetTag { get; set; }

        [MaxLength(100)]
        public string? FortiEDR { get; set; }

        [MaxLength(100)]
        public string? Location { get; set; }

        [Column(TypeName = "NVARCHAR(MAX)")]
        public string? Remarks { get; set; }

        public ICollection<Assignment>? Assignments { get; set; }

        // Persisted LastUpdated column (datetime2 NULL)
        [Column(TypeName = "datetime2")]
        public DateTime? LastUpdated { get; set; }

    }


}