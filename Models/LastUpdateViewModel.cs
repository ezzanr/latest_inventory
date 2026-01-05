using System;

namespace Inventory_Management.Models
{
    // Small DTO used by the ViewComponent view to avoid depending on a persisted entity/table.
    public class LastUpdateViewModel
    {
        public string Entity { get; set; } = string.Empty; // "Asset" or "Assignment"
        public DateTime? LastUpdated { get; set; }
    }
}