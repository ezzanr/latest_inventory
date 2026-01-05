using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Inventory_Management.Data;
using Inventory_Management.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Inventory_Management.ViewComponents
{
    public class LastUpdateViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public LastUpdateViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            DateTime? assetLast = null;
            DateTime? assignmentLast = null;

            try
            {
                // Most recent update time for assets
                assetLast = await _context.Assets
                    .AsNoTracking()
                    .Where(a => a.LastUpdated != null)
                    .MaxAsync(a => (DateTime?)a.LastUpdated);

                // Most recent update time for assignments
                assignmentLast = await _context.Assignments
                    .AsNoTracking()
                    .Where(a => a.LastUpdated != null)
                    .MaxAsync(a => (DateTime?)a.LastUpdated);
            }
            catch (Exception ex)
            {
                // Log if desired, but swallow to avoid breaking the layout
                Console.WriteLine($"LastUpdateViewComponent error: {ex.Message}");
            }

            var rows = new List<LastUpdateViewModel>
            {
                new LastUpdateViewModel { Entity = "Asset", LastUpdated = assetLast },
                new LastUpdateViewModel { Entity = "Assignment", LastUpdated = assignmentLast }
            };

            return View(rows);
        }
    }
}