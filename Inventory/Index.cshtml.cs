using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Inventory_Management.Models;

namespace Inventory_Management.Pages.Inventory
{
    public class IndexModel : PageModel
    {
        public int TotalLaptops { get; set; }
        public int AssignedLaptops { get; set; }
        public int AvailableLaptops { get; set; }
        public int UnderRepair { get; set; }
        public int Decommissioned { get; set; }
        public DateTime LastUpdated { get; set; }

        public List<YearCount> YearCounts { get; set; } = new();
        public List<AreaCount> AreaCounts { get; set; } = new();
        public List<Remark> Remarks { get; set; } = new();

        public void OnGet()
        {
            // Demo data � replace with DB/service
            TotalLaptops = 1250;
            AssignedLaptops = 920;
            AvailableLaptops = 330;
            UnderRepair = 45;
            Decommissioned = 60;
            LastUpdated = DateTime.Parse("2025-11-25");

            YearCounts = new List<YearCount>
            {
                new YearCount { Year = 2025, Count = 300 },
                new YearCount { Year = 2024, Count = 420 },
                new YearCount { Year = 2023, Count = 260 },
                new YearCount { Year = 2022, Count = 150 },
                new YearCount { Year = 2021, Count = 120 }
            };

            AreaCounts = new List<AreaCount>
            {
                new AreaCount { Area = "Headquarters", Total = 520, Assigned = 420 },
                new AreaCount { Area = "Branch A", Total = 320, Assigned = 240 },
                new AreaCount { Area = "Branch B", Total = 210, Assigned = 150 },
                new AreaCount { Area = "Remote/Storage", Total = 200, Assigned = 110 },
            };

            Remarks = new List<Remark>
            {
                new Remark { Title = "Batch 2024-07: BIOS updates", Note = "Completed BIOS updates and security patches for 120 units in HQ.", Date = DateTime.Now.AddDays(-2) },
                new Remark { Title = "Repair: Branch B", Note = "46 laptops received for screen and battery replacements.", Date = DateTime.Now.AddDays(-5) },
                new Remark { Title = "Inventory audit scheduled", Note = "Quarterly physical audit planned for 2025-12-05.", Date = DateTime.Now.AddDays(-7) },
                new Remark { Title = "New procurement request", Note = "Request submitted for 100 new laptops for onboarding next year.", Date = DateTime.Now.AddDays(-14) },
            };
        }
    }

    public class YearCount { public int Year { get; set; } public int Count { get; set; } }
    public class AreaCount { public string Area { get; set; } = ""; public int Total { get; set; } public int Assigned { get; set; } }
    public class Remark { public string Title { get; set; } = ""; public string Note { get; set; } = ""; public DateTime Date { get; set; } }
}