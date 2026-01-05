using Inventory_Management.Data;
using Inventory_Management.Helpers;
using Inventory_Management.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Inventory_Management.Pages
{
    public class tablesModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly string _lastUpdateFilePath;

        // placeholders treated as "no tag" - same logic as client
        private static readonly HashSet<string> TagPlaceholders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "", "n/a", "na", "no asset tag", "none", "-", "not available"
        };

        public tablesModel(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            // store last-update timestamp in a simple file so dashboard and other pages can read it
            _lastUpdateFilePath = Path.Combine(env.ContentRootPath, "App_Data", "last_update.txt");
            // ensure directory exists
            var dir = Path.GetDirectoryName(_lastUpdateFilePath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        public IList<Asset> Assets { get; set; } = new List<Asset>();
        // Dictionaries used for ages and colors to render print view
        public Dictionary<int, string> AssetAges { get; set; } = new Dictionary<int, string>();
        public Dictionary<int, int> AssetAgeYears { get; set; } = new Dictionary<int, int>();
        public Dictionary<int, string> AssetAgeColors { get; set; } = new Dictionary<int, string>();

        // expose last updated (read from file) so UI can show it in a sidebar or header
        public DateTime? LastUpdated { get; set; }

        // ---------------- GET ----------------
        public async Task<IActionResult> OnGetAsync()
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return RedirectToPage("/SignIn");
            }

            try
            {
                Assets = await _context.Assets
                    .OrderBy(a => a.AssetID)
                    .ToListAsync();

                foreach (var asset in Assets)
                {
                    var (ageString, ageYears) = CalculateAssetAge(asset);
                    AssetAges[asset.AssetID] = ageString;
                    AssetAgeYears[asset.AssetID] = ageYears;
                    AssetAgeColors[asset.AssetID] = GetAgeColor(ageYears);
                }

                // read last-updated file if present
                LastUpdated = ReadLastUpdated();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading tables: {ex.Message}");
                Assets = new List<Asset>();
                AssetAges = new Dictionary<int, string>();
                AssetAgeYears = new Dictionary<int, int>();
                AssetAgeColors = new Dictionary<int, string>();
            }

            return Page();
        }

        // -------------- POST: Save Multiple Assets (Spreadsheet) --------------
        public async Task<IActionResult> OnPostSaveAssetsBatchAsync([FromBody] List<Asset> assets)
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            if (assets == null || !assets.Any())
                return new JsonResult(new { success = false, message = "No assets to save." });

            try
            {
                var added = 0;
                var updated = 0;
                var errors = new List<string>();

                // 1) Normalize placeholders in payload: treat placeholder tags as null and trim strings
                foreach (var a in assets)
                {
                    a.AssetName = a.AssetName?.Trim();
                    a.AssetTag = string.IsNullOrWhiteSpace(a.AssetTag) ? null : a.AssetTag.Trim();
                    if (!string.IsNullOrWhiteSpace(a.AssetTag) && TagPlaceholders.Contains(a.AssetTag))
                        a.AssetTag = null;

                    a.Type = a.Type?.Trim();
                    a.Domain = a.Domain?.Trim();
                    a.OSType = a.OSType?.Trim();
                    a.OS = a.OS?.Trim();
                    a.Model = a.Model?.Trim();
                    a.Manufacturer = a.Manufacturer?.Trim();
                    a.FortiEDR = a.FortiEDR?.Trim();
                    a.IPAddress = a.IPAddress?.Trim();
                    a.MACAddress = a.MACAddress?.Trim();
                    a.SerialNumber = a.SerialNumber?.Trim();
                    a.Area = a.Area?.Trim();
                    a.Location = a.Location?.Trim();
                    a.Remarks = a.Remarks?.Trim();

                    // For incoming date strings the frontend already normalized to ISO or null.
                    // Model binding should set PurchaseDate/WarrantyDate if valid, otherwise null.
                }

                // 2) Map incoming rows that contain a meaningful AssetTag to existing DB record (so they become updates)
                // Build distinct lower-case tag list
                var payloadTags = assets
                    .Where(a => !string.IsNullOrWhiteSpace(a.AssetTag))
                    .Select(a => a.AssetTag.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var tagToExistingId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                if (payloadTags.Any())
                {
                    // Query DB for each tag individually to ensure reliable case-insensitive comparison across providers
                    foreach (var tag in payloadTags)
                    {
                        var tagLower = tag.ToLowerInvariant();
                        var existing = await _context.Assets
                            .AsNoTracking()
                            .FirstOrDefaultAsync(x => x.AssetTag != null && x.AssetTag.Trim().ToLower() == tagLower);

                        if (existing != null)
                        {
                            tagToExistingId[tag] = existing.AssetID;
                        }
                    }

                    // Assign AssetID for payload rows that match existing tags and don't already have an AssetID
                    foreach (var a in assets.Where(a => !string.IsNullOrWhiteSpace(a.AssetTag) && a.AssetID == 0))
                    {
                        if (tagToExistingId.TryGetValue(a.AssetTag.Trim(), out var id))
                        {
                            a.AssetID = id; // convert to update rather than new insert
                        }
                    }
                }

                // 3) Validate duplicate tags within the uploaded payload (ignoring null tags).
                // This runs after mapping so rows that would update the same DB record still must not appear multiple times in the payload.
                var duplicatePayloadTags = assets
                    .Where(a => !string.IsNullOrWhiteSpace(a.AssetTag))
                    .GroupBy(a => a.AssetTag.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();

                if (duplicatePayloadTags.Any())
                {
                    foreach (var dup in duplicatePayloadTags)
                        errors.Add($"Duplicate Asset Tag in uploaded data: '{dup}'. Resolve duplicates and try again.");

                    // return validation errors
                    return new JsonResult(new { success = false, message = "Validation errors in uploaded assets.", stats = new { total = assets.Count, added, updated, errors = errors.Count }, errors });
                }

                // 4) Now process each asset (either add or update)
                foreach (var asset in assets)
                {
                    var rowIndex = assets.IndexOf(asset) + 1;

                    // Basic required validations
                    if (string.IsNullOrWhiteSpace(asset.AssetName))
                    {
                        errors.Add($"Row {rowIndex}: Asset Name is required.");
                        continue;
                    }

                    // Calculate Age if PurchaseDate available
                    if (asset.PurchaseDate.HasValue)
                    {
                        var (years, months) = CalculateAgeFromDate(asset.PurchaseDate.Value);
                        asset.Age = $"{years} yrs {months} months";
                    }
                    else
                    {
                        asset.Age = null;
                    }

                    // Check for duplicate asset tag in DB (excluding current ID) - ignore null tags
                    if (!string.IsNullOrWhiteSpace(asset.AssetTag))
                    {
                        var cleanedTag = asset.AssetTag.Trim();
                        var tagLower = cleanedTag.ToLowerInvariant();

                        // Find if another DB record (different ID) already uses this tag
                        var duplicate = await _context.Assets
                            .AsNoTracking()
                            .FirstOrDefaultAsync(x => x.AssetTag != null
                                && x.AssetTag.Trim().ToLower() == tagLower
                                && x.AssetID != asset.AssetID);

                        if (duplicate != null)
                        {
                            errors.Add($"Row {rowIndex}: Asset Tag '{asset.AssetTag}' already exists.");
                            continue;
                        }
                    }

                    if (asset.AssetID == 0)
                    {
                        TrimAssetStrings(asset);
                        _context.Assets.Add(asset);
                        added++;
                    }
                    else
                    {
                        var existing = await _context.Assets.FindAsync(asset.AssetID);
                        if (existing == null)
                        {
                            errors.Add($"Row {rowIndex}: Asset not found.");
                            continue;
                        }

                        // Update fields that exist on the Asset model
                        existing.AssetName = asset.AssetName?.Trim();
                        existing.AssetTag = asset.AssetTag?.Trim();
                        existing.Type = asset.Type?.Trim();
                        existing.Domain = asset.Domain?.Trim();
                        existing.OSType = asset.OSType?.Trim();
                        existing.OS = asset.OS?.Trim();
                        existing.Model = asset.Model?.Trim();
                        existing.Manufacturer = asset.Manufacturer?.Trim();
                        existing.FortiEDR = asset.FortiEDR?.Trim();
                        existing.IPAddress = asset.IPAddress?.Trim();
                        existing.MACAddress = asset.MACAddress?.Trim();
                        existing.SerialNumber = asset.SerialNumber?.Trim();
                        existing.Area = asset.Area?.Trim();
                        existing.Location = asset.Location?.Trim();
                        existing.PurchaseDate = asset.PurchaseDate;
                        existing.WarrantyDate = asset.WarrantyDate;
                        existing.Age = asset.Age;
                        existing.Remarks = asset.Remarks?.Trim();

                        _context.Assets.Update(existing);
                        updated++;
                    }
                }

                // if errors were collected, do not save
                if (errors.Any())
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Validation errors while processing assets.",
                        stats = new { total = assets.Count, added, updated, errors = errors.Count },
                        errors
                    });
                }

                await _context.SaveChangesAsync();

                // Update last-updated file to reflect change time (UTC)
                UpdateLastUpdated(DateTime.UtcNow);

                return new JsonResult(new
                {
                    success = true,
                    message = "Assets saved successfully.",
                    stats = new { total = assets.Count, added, updated, errors = 0 }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Save assets batch error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error saving assets. Please try again." });
            }
        }

        private void TrimAssetStrings(Asset asset)
        {
            asset.AssetName = asset.AssetName?.Trim();
            asset.AssetTag = asset.AssetTag?.Trim();
            asset.Type = asset.Type?.Trim();
            asset.Domain = asset.Domain?.Trim();
            asset.OSType = asset.OSType?.Trim();
            asset.OS = asset.OS?.Trim();
            asset.Model = asset.Model?.Trim();
            asset.Manufacturer = asset.Manufacturer?.Trim();
            asset.FortiEDR = asset.FortiEDR?.Trim();
            asset.IPAddress = asset.IPAddress?.Trim();
            asset.MACAddress = asset.MACAddress?.Trim();
            asset.SerialNumber = asset.SerialNumber?.Trim();
            asset.Area = asset.Area?.Trim();
            asset.Location = asset.Location?.Trim();
            asset.Remarks = asset.Remarks?.Trim();
        }

        // ---------- GET: Export Grid to Excel ----------
        public async Task<IActionResult> OnGetExportGridToExcelAsync(string gridType)
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                TempData["ErrorMessage"] = "Session expired. Please sign in again.";
                return RedirectToPage();
            }

            try
            {
                using var package = new ExcelPackage();

                var assets = await _context.Assets
                    .OrderBy(a => a.AssetID)
                    .ToListAsync();

                var worksheet = package.Workbook.Worksheets.Add("Assets");

                // Headers (match the UI order)
                var headers = new string[]
                {
                    "Asset Name", "FortiEDR 5.2.7.72", "OSType", "Domain", "User", "OS", "Model",
                    "Manufacturer", "Type", "IP Address", "Area", "Status", "MAC Address",
                    "Purchase Date", "Warranty Date", "Age", "Serial Number", "Asset Tag",
                    "Remarks", "Location"
                };

                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[1, i + 1].Value = headers[i];
                    worksheet.Cells[1, i + 1].Style.Font.Bold = true;
                }

                int row = 2;
                foreach (var asset in assets)
                {
                    worksheet.Cells[row, 1].Value = asset.AssetName;
                    worksheet.Cells[row, 2].Value = asset.FortiEDR;
                    worksheet.Cells[row, 3].Value = asset.OSType;
                    worksheet.Cells[row, 4].Value = asset.Domain;
                    // User column: if your model has a User or Owner property map it; otherwise leave blank
                    worksheet.Cells[row, 5].Value = ""; // placeholder for User
                    worksheet.Cells[row, 6].Value = asset.OS;
                    worksheet.Cells[row, 7].Value = asset.Model;
                    worksheet.Cells[row, 8].Value = asset.Manufacturer;
                    worksheet.Cells[row, 9].Value = asset.Type;
                    worksheet.Cells[row, 10].Value = asset.IPAddress;
                    worksheet.Cells[row, 11].Value = asset.Area;
                    worksheet.Cells[row, 12].Value = ""; // status placeholder if stored elsewhere
                    worksheet.Cells[row, 13].Value = asset.MACAddress;
                    worksheet.Cells[row, 14].Value = asset.PurchaseDate?.ToString("yyyy-MM-dd");
                    worksheet.Cells[row, 15].Value = asset.WarrantyDate?.ToString("yyyy-MM-dd");
                    worksheet.Cells[row, 16].Value = asset.Age;
                    worksheet.Cells[row, 17].Value = asset.SerialNumber;
                    worksheet.Cells[row, 18].Value = asset.AssetTag;
                    worksheet.Cells[row, 19].Value = asset.Remarks;
                    worksheet.Cells[row, 20].Value = asset.Location;
                    row++;
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;
                var fileName = $"assets_export_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

                return File(stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Export grid to Excel error: {ex.Message}");
                TempData["ErrorMessage"] = "Error exporting to Excel.";
                return RedirectToPage();
            }
        }

        // ---------- GET: Print View ----------
        public async Task<IActionResult> OnGetPrintViewAsync(string gridType)
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                TempData["ErrorMessage"] = "Session expired. Please sign in again.";
                return RedirectToPage();
            }

            // For print, we only need assets
            Assets = await _context.Assets.OrderBy(a => a.AssetID).ToListAsync();

            foreach (var asset in Assets)
            {
                var (ageString, ageYears) = CalculateAssetAge(asset);
                AssetAges[asset.AssetID] = ageString;
                AssetAgeYears[asset.AssetID] = ageYears;
                AssetAgeColors[asset.AssetID] = GetAgeColor(ageYears);
            }

            ViewData["PrintType"] = "Assets";
            ViewData["Title"] = "Assets Inventory - Print View";

            return Page();
        }

        // ---------- POST: Delete Asset (AJAX) ----------
        public async Task<IActionResult> OnPostDeleteAssetAsync(int id)
        {
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return new JsonResult(new { success = false, message = "Session expired. Please sign in again." });
            }

            try
            {
                var asset = await _context.Assets
                    .Include(a => a.Assignments)
                    .FirstOrDefaultAsync(a => a.AssetID == id);

                if (asset == null)
                    return new JsonResult(new { success = false, message = "Asset not found." });

                if (asset.Assignments != null && asset.Assignments.Any())
                {
                    return new JsonResult(new
                    {
                        success = false,
                        message = "Cannot delete asset with existing assignments. Please delete all assignments first."
                    });
                }

                _context.Assets.Remove(asset);
                await _context.SaveChangesAsync();

                // update last-updated as well
                UpdateLastUpdated(DateTime.UtcNow);

                return new JsonResult(new
                {
                    success = true,
                    message = $"Asset '{asset.AssetTag}' deleted successfully."
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Delete asset error: {ex.Message}");
                return new JsonResult(new { success = false, message = "Error deleting asset. Please try again." });
            }
        }

        // ---------- Helper functions ----------
        private (string, int) CalculateAssetAge(Asset asset)
        {
            if (!asset.PurchaseDate.HasValue)
                return ("N/A", 0);

            var (years, months) = CalculateAgeFromDate(asset.PurchaseDate.Value);
            return ($"{years} yrs {months} months", years);
        }

        private (int years, int months) CalculateAgeFromDate(DateTime date)
        {
            var now = DateTime.Now;
            int years = now.Year - date.Year;
            int months = now.Month - date.Month;

            if (months < 0)
            {
                years--;
                months += 12;
            }

            // fine tune based on day
            if (now.Day < date.Day)
            {
                months--;
                if (months < 0) { months += 12; years--; }
            }

            return (years, months);
        }

        private string GetAgeColor(int ageYears)
        {
            // UI uses classes: age-red, age-yellow, age-green, age-orange
            if (ageYears >= 6) return "age-red";
            if (ageYears >= 4) return "age-orange";
            if (ageYears >= 2) return "age-yellow";
            return "age-green";
        }

        private void UpdateLastUpdated(DateTime dt)
        {
            try
            {
                // write ISO timestamp
                System.IO.File.WriteAllText(_lastUpdateFilePath, dt.ToString("o"));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to update last-updated file: {ex.Message}");
            }
        }

        private DateTime? ReadLastUpdated()
        {
            try
            {
                if (!System.IO.File.Exists(_lastUpdateFilePath)) return null;
                var txt = System.IO.File.ReadAllText(_lastUpdateFilePath).Trim();
                if (DateTime.TryParse(txt, out var dt)) return dt;
                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}