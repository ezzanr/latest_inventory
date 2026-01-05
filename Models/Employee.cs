using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Inventory_Management.Models
{
    [Table("EMPLOYEE")]
    public class Employee
    {
        [Key]
        public int EmployeeID { get; set; }

        [MaxLength(100)]
        public string? EmployeeName { get; set; }

        public ICollection<Assignment>? Assignments { get; set; }

        // Persisted LastUpdated column (datetime2 NULL)
        [Column(TypeName = "datetime2")]
        public DateTime? LastUpdated { get; set; }

    }
}