using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Inventory_Management.Data;
using Inventory_Management.Models;
using Inventory_Management.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Data;
using Microsoft.Data.SqlClient;

namespace Inventory_Management.Pages
{
    public class dashboardModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly string _connectionString;

        public dashboardModel(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _connectionString = configuration.GetConnectionString("DefaultConnection");

            // Initialize collections to avoid null reference
            YearCounts = new List<YearCount>();
            LaptopLocationCounts = new List<LocationCount>();
            DesktopLocationCounts = new List<LocationCount>();
            Remarks = new List<RemarkItem>();
        }

        // User info
        public string? CurrentUserName { get; set; }
        public string? CurrentUserFullName { get; set; }

        // Total counts
        public int TotalLaptops { get; set; }
        public int TotalDesktops { get; set; }
        public int ActiveLaptops { get; set; }
        public int InactiveLaptops { get; set; }
        public int ActiveDesktops { get; set; }
        public int InactiveDesktops { get; set; }
        public int LaptopsAbove6Years { get; set; }
        public int DesktopsAbove6Years { get; set; }
        public int Decommissioned { get; set; }
        public DateTime LastUpdated { get; set; }

        // Breakdowns
        public List<YearCount> YearCounts { get; set; }
        public List<LocationCount> LaptopLocationCounts { get; set; }
        public List<LocationCount> DesktopLocationCounts { get; set; }
        public List<RemarkItem> Remarks { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            // Check if user is authenticated
            if (!SessionHelper.IsAuthenticated(HttpContext))
            {
                return RedirectToPage("/SignIn");
            }

            // Get current user info
            CurrentUserName = SessionHelper.GetUsername(HttpContext);
            CurrentUserFullName = SessionHelper.GetFullName(HttpContext);

            // Initialize defaults first
            InitializeDefaults();

            try
            {
                // Use ADO.NET directly to bypass Entity Framework issues
                await LoadDashboardDataDirectly();
            }
            catch (Exception ex)
            {
                var errorMsg = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMsg += " | Inner: " + ex.InnerException.Message;
                }

                TempData["Error"] = $"Unable to load dashboard data. Error: {errorMsg}";
            }

            return Page();
        }

        private async Task LoadDashboardDataDirectly()
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // Get all assets
                var assets = new List<Asset>();
                using (var command = new SqlCommand("SELECT * FROM ASSET", connection))
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var asset = new Asset
                        {
                            AssetID = reader.GetInt32(reader.GetOrdinal("AssetID")),
                            AssetName = reader.IsDBNull(reader.GetOrdinal("AssetName")) ? null : reader.GetString(reader.GetOrdinal("AssetName")),
                            Type = reader.IsDBNull(reader.GetOrdinal("Type")) ? null : reader.GetString(reader.GetOrdinal("Type")),
                            Domain = reader.IsDBNull(reader.GetOrdinal("Domain")) ? null : reader.GetString(reader.GetOrdinal("Domain")),
                            OSType = reader.IsDBNull(reader.GetOrdinal("OSType")) ? null : reader.GetString(reader.GetOrdinal("OSType")),
                            OS = reader.IsDBNull(reader.GetOrdinal("OS")) ? null : reader.GetString(reader.GetOrdinal("OS")),
                            Model = reader.IsDBNull(reader.GetOrdinal("Model")) ? null : reader.GetString(reader.GetOrdinal("Model")),
                            Manufacturer = reader.IsDBNull(reader.GetOrdinal("Manufacturer")) ? null : reader.GetString(reader.GetOrdinal("Manufacturer")),
                            IPAddress = reader.IsDBNull(reader.GetOrdinal("IPAddress")) ? null : reader.GetString(reader.GetOrdinal("IPAddress")),
                            Area = reader.IsDBNull(reader.GetOrdinal("Area")) ? null : reader.GetString(reader.GetOrdinal("Area")),
                            MACAddress = reader.IsDBNull(reader.GetOrdinal("MACAddress")) ? null : reader.GetString(reader.GetOrdinal("MACAddress")),
                            PurchaseDate = reader.IsDBNull(reader.GetOrdinal("PurchaseDate")) ? null : reader.GetDateTime(reader.GetOrdinal("PurchaseDate")),
                            WarrantyDate = reader.IsDBNull(reader.GetOrdinal("WarrantyDate")) ? null : reader.GetDateTime(reader.GetOrdinal("WarrantyDate")),
                            Age = reader.IsDBNull(reader.GetOrdinal("Age")) ? null : reader.GetString(reader.GetOrdinal("Age")),
                            SerialNumber = reader.IsDBNull(reader.GetOrdinal("SerialNumber")) ? null : reader.GetString(reader.GetOrdinal("SerialNumber")),
                            AssetTag = reader.IsDBNull(reader.GetOrdinal("AssetTag")) ? null : reader.GetString(reader.GetOrdinal("AssetTag")),
                            Location = reader.IsDBNull(reader.GetOrdinal("Location")) ? null : reader.GetString(reader.GetOrdinal("Location")),
                            Remarks = reader.IsDBNull(reader.GetOrdinal("Remarks")) ? null : reader.GetString(reader.GetOrdinal("Remarks"))
                        };
                        assets.Add(asset);
                    }
                }

                // Get active assignment IDs
                var activeAssignmentIds = new List<int>();
                using (var command = new SqlCommand("SELECT DISTINCT AssetID FROM ASSIGNMENT WHERE Status = 'Active'", connection))
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        activeAssignmentIds.Add(reader.GetInt32(0));
                    }
                }

                // Process data
                var laptops = new List<Asset>();
                var desktops = new List<Asset>();

                foreach (var asset in assets)
                {
                    if (!string.IsNullOrEmpty(asset.Type))
                    {
                        var typeLower = asset.Type.ToLower();
                        if (typeLower == "notebook" || typeLower == "laptop")
                        {
                            laptops.Add(asset);
                        }
                        else if (typeLower == "workstation" || typeLower == "desktop")
                        {
                            desktops.Add(asset);
                        }
                    }
                }

                // Calculate counts
                TotalLaptops = laptops.Count;
                TotalDesktops = desktops.Count;

                ActiveLaptops = laptops.Count(l => activeAssignmentIds.Contains(l.AssetID));
                InactiveLaptops = TotalLaptops - ActiveLaptops;

                ActiveDesktops = desktops.Count(d => activeAssignmentIds.Contains(d.AssetID));
                InactiveDesktops = TotalDesktops - ActiveDesktops;

                // Calculate laptops above 6 years
                LaptopsAbove6Years = CalculateAssetsAbove6Years(laptops);

                // Calculate desktops above 6 years
                DesktopsAbove6Years = CalculateAssetsAbove6Years(desktops);

                // Count decommissioned only
                foreach (var asset in assets)
                {
                    if (!string.IsNullOrEmpty(asset.Remarks))
                    {
                        var remarksLower = asset.Remarks.ToLower();
                        if (remarksLower.Contains("decommission") || remarksLower.Contains("retired") ||
                            remarksLower.Contains("disposed") || remarksLower.Contains("scrap"))
                        {
                            Decommissioned++;
                        }
                    }
                }

                // Year counts (for laptops only)
                var yearDict = new Dictionary<int, int>();
                foreach (var laptop in laptops)
                {
                    if (laptop.PurchaseDate.HasValue)
                    {
                        var year = laptop.PurchaseDate.Value.Year;
                        if (yearDict.ContainsKey(year))
                            yearDict[year]++;
                        else
                            yearDict[year] = 1;
                    }
                }
                foreach (var kvp in yearDict.OrderByDescending(x => x.Key).Take(6))
                {
                    YearCounts.Add(new YearCount { Year = kvp.Key, Count = kvp.Value });
                }

                // Laptop location counts
                LaptopLocationCounts = CalculateLocationCounts(laptops, activeAssignmentIds);

                // Desktop location counts
                DesktopLocationCounts = CalculateLocationCounts(desktops, activeAssignmentIds);

                // Remarks - FIXED: Show ALL laptops and desktops with remarks
                var laptopsWithRemarks = laptops.Where(l => !string.IsNullOrWhiteSpace(l.Remarks)).ToList();
                var desktopsWithRemarks = desktops.Where(d => !string.IsNullOrWhiteSpace(d.Remarks)).ToList();

                // Combine and sort by asset type first, then by purchase date (newest first)
                var allAssetsWithRemarks = new List<Asset>();
                allAssetsWithRemarks.AddRange(laptopsWithRemarks);
                allAssetsWithRemarks.AddRange(desktopsWithRemarks);

                // Sort: Laptops first, then Desktops, each group sorted by purchase date descending
                allAssetsWithRemarks.Sort((a, b) =>
                {
                    var typeA = DetermineAssetType(a);
                    var typeB = DetermineAssetType(b);

                    // First sort by type (Laptop before Desktop)
                    var typeComparison = typeA.CompareTo(typeB);
                    if (typeComparison != 0)
                        return typeComparison;

                    // Then sort by purchase date (newest first within same type)
                    var dateA = a.PurchaseDate ?? DateTime.MinValue;
                    var dateB = b.PurchaseDate ?? DateTime.MinValue;
                    return dateB.CompareTo(dateA);
                });

                // Add ALL assets with remarks to the list
                foreach (var asset in allAssetsWithRemarks)
                {
                    Remarks.Add(new RemarkItem
                    {
                        Title = GetAssetTitle(asset),
                        AssetType = DetermineAssetType(asset),
                        Note = asset.Remarks ?? "",
                        Date = asset.PurchaseDate ?? DateTime.Now
                    });
                }

                LastUpdated = DateTime.Now;
            }
        }

        private int CalculateAssetsAbove6Years(List<Asset> assets)
        {
            int count = 0;
            var currentDate = DateTime.Now;

            foreach (var asset in assets)
            {
                if (asset.PurchaseDate.HasValue)
                {
                    var age = currentDate.Year - asset.PurchaseDate.Value.Year;
                    if (currentDate.Month < asset.PurchaseDate.Value.Month ||
                        (currentDate.Month == asset.PurchaseDate.Value.Month && currentDate.Day < asset.PurchaseDate.Value.Day))
                    {
                        age--;
                    }
                    if (age >= 6)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private List<LocationCount> CalculateLocationCounts(List<Asset> assets, List<int> activeAssignmentIds)
        {
            var locationDict = new Dictionary<string, (int total, int active, int inactive)>();
            var locationCounts = new List<LocationCount>();

            foreach (var asset in assets)
            {
                if (!string.IsNullOrEmpty(asset.Location))
                {
                    var isActive = activeAssignmentIds.Contains(asset.AssetID);
                    if (locationDict.ContainsKey(asset.Location))
                    {
                        var current = locationDict[asset.Location];
                        locationDict[asset.Location] = (
                            current.total + 1,
                            current.active + (isActive ? 1 : 0),
                            current.inactive + (isActive ? 0 : 1)
                        );
                    }
                    else
                    {
                        locationDict[asset.Location] = (1, isActive ? 1 : 0, isActive ? 0 : 1);
                    }
                }
            }

            foreach (var kvp in locationDict.OrderByDescending(x => x.Value.total))
            {
                locationCounts.Add(new LocationCount
                {
                    Location = kvp.Key,
                    Total = kvp.Value.total,
                    Active = kvp.Value.active,
                    Inactive = kvp.Value.inactive
                });
            }

            return locationCounts;
        }

        private void InitializeDefaults()
        {
            TotalLaptops = 0;
            TotalDesktops = 0;
            ActiveLaptops = 0;
            InactiveLaptops = 0;
            ActiveDesktops = 0;
            InactiveDesktops = 0;
            LaptopsAbove6Years = 0;
            DesktopsAbove6Years = 0;
            Decommissioned = 0;
            LastUpdated = DateTime.Now;
            YearCounts = new List<YearCount>();
            LaptopLocationCounts = new List<LocationCount>();
            DesktopLocationCounts = new List<LocationCount>();
            Remarks = new List<RemarkItem>();
        }

        private string GetAssetTitle(Asset asset)
        {
            if (!string.IsNullOrEmpty(asset.AssetTag))
                return asset.AssetTag;
            if (!string.IsNullOrEmpty(asset.AssetName))
                return asset.AssetName;
            if (!string.IsNullOrEmpty(asset.SerialNumber))
                return "SN: " + asset.SerialNumber;
            return "Asset ID: " + asset.AssetID.ToString();
        }

        private string DetermineAssetType(Asset asset)
        {
            if (string.IsNullOrEmpty(asset.Type))
                return "Unknown";

            var typeLower = asset.Type.ToLower();
            if (typeLower == "notebook" || typeLower == "laptop")
                return "Laptop";
            if (typeLower == "workstation" || typeLower == "desktop")
                return "Desktop";

            return asset.Type;
        }

        public class YearCount
        {
            public int Year { get; set; }
            public int Count { get; set; }
        }

        public class LocationCount
        {
            public string Location { get; set; } = string.Empty;
            public int Total { get; set; }
            public int Active { get; set; }
            public int Inactive { get; set; }
        }

        public class RemarkItem
        {
            public string Title { get; set; } = string.Empty;
            public string AssetType { get; set; } = string.Empty;
            public string Note { get; set; } = string.Empty;
            public DateTime Date { get; set; }
        }
    }
}