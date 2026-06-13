using DVN.EOS.Web.Infrastructure.Masters;
using Microsoft.EntityFrameworkCore;

namespace DVN.EOS.Web.Infrastructure.Persistence;

public static class MasterDataSeeder
{
    public static async Task SeedAsync(EosDbContext db, ILogger logger)
    {
        try
        {
            logger.LogInformation("Starting master data seed...");
            await SeedCategoriesAsync(db, logger);
            await SeedSubcategoriesAsync(db, logger);
            await SeedMetalsAsync(db, logger);
            await SeedMetalKaratsAsync(db, logger);
            await SeedMetalTonesAsync(db, logger);
            await SeedMetalChartValuesAsync(db, logger);
            await SeedStonesAsync(db, logger);
            await SeedStoneShapesAsync(db, logger);
            await SeedStoneSizesAsync(db, logger);
            await SeedStoneColorsAsync(db, logger);
            await SeedStoneClarityAsync(db, logger);
            await SeedGradesAsync(db, logger);
            await SeedWebsiteDomainsAsync(db, logger);
            await SeedStoneVendorsAsync(db, logger);
            // Phase 3 — Pricing Engine
            await SeedProductionProcessesAsync(db, logger);
            await SeedProductionCombinationsAsync(db, logger);
            await SeedLabourTypesAsync(db, logger);
            await SeedLabourRatesAsync(db, logger);
            await SeedSettingChargesAsync(db, logger);
            await SeedPlatingRatesAsync(db, logger);
            await SeedPackingRatesAsync(db, logger);
            await SeedMarginRatesAsync(db, logger);
            logger.LogInformation("Master data seed completed.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Master data seed failed.");
            throw;
        }
    }

    public static async Task SeedPriceCalcAsync(EosDbContext db, Guid tenantId, ILogger logger)
    {
        try
        {
            if (!await db.PriceCalcConfigs.AnyAsync(c => c.TenantId == tenantId))
            {
                db.PriceCalcConfigs.Add(new PriceCalcConfig
                {
                    TenantId           = tenantId,
                    GoldRate24KPerGram = 9000m,
                    SilverRatePerGram  = 90m,
                    UsdRateINR         = 84m,
                    AudRateINR         = 55m,
                    MetalLossPct       = 3m,
                    LaborLossPct       = 35m,
                    UpdatedAt          = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync();
            }

            if (!await db.PriceCalcMaterials.AnyAsync(m => m.TenantId == tenantId))
            {
                db.PriceCalcMaterials.AddRange(
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD",          MaterialName = "24K Solid Gold",               KaratLabel = "24K",      KaratFactor = 1.000000m, UseGoldRate = true,  ProductionLossPct = 3.0m, SortOrder = 1 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD",          MaterialName = "22K Solid Gold",               KaratLabel = "22K",      KaratFactor = 0.916667m, UseGoldRate = true,  ProductionLossPct = 3.0m, SortOrder = 2 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD",          MaterialName = "18K Solid Gold",               KaratLabel = "18K",      KaratFactor = 0.750000m, UseGoldRate = true,  ProductionLossPct = 3.0m, SortOrder = 3 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD",          MaterialName = "14K Solid Gold",               KaratLabel = "14K",      KaratFactor = 0.583333m, UseGoldRate = true,  ProductionLossPct = 3.0m, SortOrder = 4 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD",          MaterialName = "9K Solid Gold",                KaratLabel = "9K",       KaratFactor = 0.375000m, UseGoldRate = true,  ProductionLossPct = 3.0m, SortOrder = 5 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD_FILLED",   MaterialName = "Gold Filled 10/14K",           KaratLabel = "GF10/14K", KaratFactor = 0.100000m, UseGoldRate = false, FixedRatePerGram = 1200m, ProductionLossPct = 2.5m, SortOrder = 6 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "GOLD_FILLED",   MaterialName = "Gold Filled 20/12K",           KaratLabel = "GF20/12K", KaratFactor = 0.050000m, UseGoldRate = false, FixedRatePerGram = 900m,  ProductionLossPct = 2.5m, SortOrder = 7 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "SILVER",        MaterialName = "925 Sterling Silver",          KaratLabel = "925",      KaratFactor = 1.000000m, UseGoldRate = false, FixedRatePerGram = 100m,  ProductionLossPct = 2.0m, SortOrder = 8 },
                    new PriceCalcMaterial { TenantId = tenantId, MaterialType = "SILVER_VERMEIL", MaterialName = "Silver Vermeil (925 Gold Plated)", KaratLabel = "925GP", KaratFactor = 1.000000m, UseGoldRate = false, FixedRatePerGram = 180m,  ProductionLossPct = 2.0m, SortOrder = 9 }
                );
                await db.SaveChangesAsync();
            }

            if (!await db.PriceCalcLaborRates.AnyAsync(r => r.TenantId == tenantId))
            {
                db.PriceCalcLaborRates.AddRange(
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD",          KaratLabel = "24K",      LaborQty3 = 800, LaborQty6 = 600, LaborQty15 = 400, LaborQty30 = 300, LaborQty60 = 250, LaborQty120 = 200, LaborQty240 = 170 },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD",          KaratLabel = "22K",      LaborQty3 = 800, LaborQty6 = 600, LaborQty15 = 400, LaborQty30 = 300, LaborQty60 = 250, LaborQty120 = 200, LaborQty240 = 170 },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD",          KaratLabel = "18K",      LaborQty3 = 800, LaborQty6 = 600, LaborQty15 = 400, LaborQty30 = 300, LaborQty60 = 250, LaborQty120 = 200, LaborQty240 = 170 },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD",          KaratLabel = "14K",      LaborQty3 = 750, LaborQty6 = 550, LaborQty15 = 380, LaborQty30 = 280, LaborQty60 = 230, LaborQty120 = 190, LaborQty240 = 160 },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD",          KaratLabel = "9K",       LaborQty3 = 700, LaborQty6 = 500, LaborQty15 = 350, LaborQty30 = 260, LaborQty60 = 210, LaborQty120 = 175, LaborQty240 = 150 },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD_FILLED",   KaratLabel = "GF10/14K", LaborQty3 = 400, LaborQty6 = 300, LaborQty15 = 200, LaborQty30 = 160, LaborQty60 = 130, LaborQty120 = 110, LaborQty240 = 90  },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "GOLD_FILLED",   KaratLabel = "GF20/12K", LaborQty3 = 400, LaborQty6 = 300, LaborQty15 = 200, LaborQty30 = 160, LaborQty60 = 130, LaborQty120 = 110, LaborQty240 = 90  },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "SILVER",        KaratLabel = "925",      LaborQty3 = 350, LaborQty6 = 250, LaborQty15 = 175, LaborQty30 = 140, LaborQty60 = 115, LaborQty120 = 95,  LaborQty240 = 80  },
                    new PriceCalcLaborRate { TenantId = tenantId, MaterialType = "SILVER_VERMEIL", KaratLabel = "925GP",   LaborQty3 = 450, LaborQty6 = 350, LaborQty15 = 250, LaborQty30 = 200, LaborQty60 = 165, LaborQty120 = 135, LaborQty240 = 110 }
                );
                await db.SaveChangesAsync();
            }
            logger.LogInformation("Price Calculator master data seeded.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Price Calculator seed failed.");
            throw;
        }
    }

    private static async Task SeedCategoriesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterCategories.AnyAsync()) return;

        var categories = new[]
        {
            new MasterCategory { CategoryName = "Rings",              DisplayOrder = 1 },
            new MasterCategory { CategoryName = "Earrings",           DisplayOrder = 2 },
            new MasterCategory { CategoryName = "Necklaces",          DisplayOrder = 3 },
            new MasterCategory { CategoryName = "Bracelets",          DisplayOrder = 4 },
            new MasterCategory { CategoryName = "Bangles",            DisplayOrder = 5 },
            new MasterCategory { CategoryName = "Pendants",           DisplayOrder = 6 },
            new MasterCategory { CategoryName = "Chains",             DisplayOrder = 7 },
            new MasterCategory { CategoryName = "Anklets",            DisplayOrder = 8 },
            new MasterCategory { CategoryName = "Cufflinks",          DisplayOrder = 9 },
            new MasterCategory { CategoryName = "Sets",               DisplayOrder = 10 },
            new MasterCategory { CategoryName = "Findings",           DisplayOrder = 11 },
            new MasterCategory { CategoryName = "Spacers",            DisplayOrder = 12 },
            new MasterCategory { CategoryName = "Rosaries",           DisplayOrder = 13 },
            new MasterCategory { CategoryName = "Tanmania",           DisplayOrder = 14 },
            new MasterCategory { CategoryName = "Indian Traditional", DisplayOrder = 15 },
            new MasterCategory { CategoryName = "Vessels",            DisplayOrder = 16 },
            new MasterCategory { CategoryName = "Cufflinks Set",      DisplayOrder = 17 },
        };

        db.MasterCategories.AddRange(categories);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} categories.", categories.Length);
    }

    private static async Task SeedSubcategoriesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterSubcategories.AnyAsync()) return;

        // Look up the category IDs by name (in case they're not 1-17 exactly)
        var cats = await db.MasterCategories.ToDictionaryAsync(c => c.CategoryName, c => c.CategoryId);

        int Get(string name) => cats.TryGetValue(name, out var id) ? id : 0;

        var subcategories = new[]
        {
            // Rings
            new MasterSubcategory { CategoryId = Get("Rings"), SubcategoryName = "Solitaire Ring",   DisplayOrder = 1 },
            new MasterSubcategory { CategoryId = Get("Rings"), SubcategoryName = "Band Ring",        DisplayOrder = 2 },
            new MasterSubcategory { CategoryId = Get("Rings"), SubcategoryName = "Cocktail Ring",    DisplayOrder = 3 },
            new MasterSubcategory { CategoryId = Get("Rings"), SubcategoryName = "Eternity Ring",    DisplayOrder = 4 },
            // Earrings
            new MasterSubcategory { CategoryId = Get("Earrings"), SubcategoryName = "Stud Earring",     DisplayOrder = 1 },
            new MasterSubcategory { CategoryId = Get("Earrings"), SubcategoryName = "Drop Earring",     DisplayOrder = 2 },
            new MasterSubcategory { CategoryId = Get("Earrings"), SubcategoryName = "Hoop Earring",     DisplayOrder = 3 },
            new MasterSubcategory { CategoryId = Get("Earrings"), SubcategoryName = "Chandelier",       DisplayOrder = 4 },
            // Necklaces
            new MasterSubcategory { CategoryId = Get("Necklaces"), SubcategoryName = "Chain Necklace",   DisplayOrder = 1 },
            new MasterSubcategory { CategoryId = Get("Necklaces"), SubcategoryName = "Pendant Necklace", DisplayOrder = 2 },
            new MasterSubcategory { CategoryId = Get("Necklaces"), SubcategoryName = "Choker",           DisplayOrder = 3 },
            // Pendants
            new MasterSubcategory { CategoryId = Get("Pendants"), SubcategoryName = "Simple Pendant", DisplayOrder = 1 },
            new MasterSubcategory { CategoryId = Get("Pendants"), SubcategoryName = "Locket Pendant", DisplayOrder = 2 },
        };

        var valid = subcategories.Where(s => s.CategoryId > 0).ToArray();
        db.MasterSubcategories.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} subcategories.", valid.Length);
    }

    private static async Task SeedMetalsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterMetals.AnyAsync()) return;

        var metals = new[]
        {
            new MasterMetal { MetalName = "Gold",   MetalCode = "AU" },
            new MasterMetal { MetalName = "Silver", MetalCode = "AG" },
            new MasterMetal { MetalName = "Brass",  MetalCode = "BR" },
            new MasterMetal { MetalName = "Copper", MetalCode = "CU" },
        };

        db.MasterMetals.AddRange(metals);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} metals.", metals.Length);
    }

    private static async Task SeedMetalKaratsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterMetalKarats.AnyAsync()) return;

        var metals = await db.MasterMetals.ToDictionaryAsync(m => m.MetalCode!, m => m.MetalId);
        int Gold()   => metals.TryGetValue("AU", out var id) ? id : 0;
        int Silver() => metals.TryGetValue("AG", out var id) ? id : 0;
        int Brass()  => metals.TryGetValue("BR", out var id) ? id : 0;
        int Copper() => metals.TryGetValue("CU", out var id) ? id : 0;

        var karats = new[]
        {
            new MasterMetalKarat { MetalId = Gold(),   KaratName = "9K",     KaratValue = 0.3750m },
            new MasterMetalKarat { MetalId = Gold(),   KaratName = "10K",    KaratValue = 0.4167m },
            new MasterMetalKarat { MetalId = Gold(),   KaratName = "14K",    KaratValue = 0.5833m },
            new MasterMetalKarat { MetalId = Gold(),   KaratName = "18K",    KaratValue = 0.7500m },
            new MasterMetalKarat { MetalId = Gold(),   KaratName = "22K",    KaratValue = 0.9167m },
            new MasterMetalKarat { MetalId = Gold(),   KaratName = "24K",    KaratValue = 0.9999m },
            new MasterMetalKarat { MetalId = Silver(), KaratName = "925",    KaratValue = 0.9250m },
            new MasterMetalKarat { MetalId = Silver(), KaratName = "999",    KaratValue = 0.9990m },
            new MasterMetalKarat { MetalId = Brass(),  KaratName = "Brass",  KaratValue = 1.0000m },
            new MasterMetalKarat { MetalId = Copper(), KaratName = "Copper", KaratValue = 1.0000m },
        };

        var valid = karats.Where(k => k.MetalId > 0).ToArray();
        db.MasterMetalKarats.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} metal karats.", valid.Length);
    }

    private static async Task SeedMetalTonesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterMetalTones.AnyAsync()) return;

        var tones = new[]
        {
            new MasterMetalTone { ToneName = "Yellow Gold",    ColorHex = "#FFD700" },
            new MasterMetalTone { ToneName = "White Gold",     ColorHex = "#E8E8E8" },
            new MasterMetalTone { ToneName = "Rose Gold",      ColorHex = "#B76E79" },
            new MasterMetalTone { ToneName = "Rhodium",        ColorHex = "#E0E0E0" },
            new MasterMetalTone { ToneName = "Silver",         ColorHex = "#C0C0C0" },
            new MasterMetalTone { ToneName = "Antique Silver", ColorHex = "#808080" },
            new MasterMetalTone { ToneName = "Antique Gold",   ColorHex = "#B8860B" },
            new MasterMetalTone { ToneName = "Two-Tone",       ColorHex = "#808080" },
        };

        db.MasterMetalTones.AddRange(tones);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} metal tones.", tones.Length);
    }

    private static async Task SeedMetalChartValuesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterMetalChartValues.AnyAsync()) return;

        var metals = await db.MasterMetals.ToDictionaryAsync(m => m.MetalCode!, m => m.MetalId);
        var karats = await db.MasterMetalKarats.ToListAsync();

        int GetKarat(string code, string karatName)
        {
            var metalId = metals.TryGetValue(code, out var mid) ? mid : 0;
            return karats.FirstOrDefault(k => k.MetalId == metalId && k.KaratName == karatName)?.KaratId ?? 0;
        }
        int GetMetal(string code) => metals.TryGetValue(code, out var id) ? id : 0;

        var chartValues = new[]
        {
            new MasterMetalChartValue { MetalId = GetMetal("AU"), KaratId = GetKarat("AU","18K"), ChartValue = 1.4400m, Description = "Gold 18K casting factor" },
            new MasterMetalChartValue { MetalId = GetMetal("AU"), KaratId = GetKarat("AU","22K"), ChartValue = 1.6800m, Description = "Gold 22K casting factor" },
            new MasterMetalChartValue { MetalId = GetMetal("AU"), KaratId = GetKarat("AU","14K"), ChartValue = 1.1800m, Description = "Gold 14K casting factor" },
            new MasterMetalChartValue { MetalId = GetMetal("AU"), KaratId = GetKarat("AU","9K"),  ChartValue = 0.9500m, Description = "Gold 9K casting factor" },
            new MasterMetalChartValue { MetalId = GetMetal("AG"), KaratId = GetKarat("AG","925"), ChartValue = 1.0600m, Description = "Silver 925 casting factor" },
            new MasterMetalChartValue { MetalId = GetMetal("AG"), KaratId = GetKarat("AG","999"), ChartValue = 1.0900m, Description = "Silver 999 casting factor" },
            new MasterMetalChartValue { MetalId = GetMetal("BR"), KaratId = GetKarat("BR","Brass"), ChartValue = 0.9800m, Description = "Brass casting factor" },
        };

        var valid = chartValues.Where(c => c.MetalId > 0 && c.KaratId > 0).ToArray();
        db.MasterMetalChartValues.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} metal chart values.", valid.Length);
    }

    private static async Task SeedStonesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterStones.AnyAsync()) return;

        var stones = new[]
        {
            new MasterStone { StoneName = "Diamond",          StoneCode = "DIA", IsDefault = false },
            new MasterStone { StoneName = "CZ/Cubic Zirconia",StoneCode = "CZ",  IsDefault = true  },
            new MasterStone { StoneName = "Ruby",             StoneCode = "RUB", IsDefault = false },
            new MasterStone { StoneName = "Emerald",          StoneCode = "EMR", IsDefault = false },
            new MasterStone { StoneName = "Sapphire",         StoneCode = "SAP", IsDefault = false },
            new MasterStone { StoneName = "Amethyst",         StoneCode = "AME", IsDefault = false },
            new MasterStone { StoneName = "Pearl",            StoneCode = "PRL", IsDefault = false },
            new MasterStone { StoneName = "Topaz",            StoneCode = "TPZ", IsDefault = false },
            new MasterStone { StoneName = "Garnet",           StoneCode = "GRN", IsDefault = false },
            new MasterStone { StoneName = "Turquoise",        StoneCode = "TUR", IsDefault = false },
        };

        db.MasterStones.AddRange(stones);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} stones.", stones.Length);
    }

    private static async Task SeedStoneShapesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterStoneShapes.AnyAsync()) return;

        var shapes = new[]
        {
            new MasterStoneShape { ShapeName = "Round" },
            new MasterStoneShape { ShapeName = "Princess" },
            new MasterStoneShape { ShapeName = "Oval" },
            new MasterStoneShape { ShapeName = "Marquise" },
            new MasterStoneShape { ShapeName = "Pear" },
            new MasterStoneShape { ShapeName = "Cushion" },
            new MasterStoneShape { ShapeName = "Emerald Cut" },
            new MasterStoneShape { ShapeName = "Heart" },
            new MasterStoneShape { ShapeName = "Baguette" },
            new MasterStoneShape { ShapeName = "Asscher" },
        };

        db.MasterStoneShapes.AddRange(shapes);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} stone shapes.", shapes.Length);
    }

    private static async Task SeedStoneSizesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterStoneSizes.AnyAsync()) return;

        var sizes = new[]
        {
            new MasterStoneSize { SizeName = "1.0mm",  SizeMM = 1.00m },
            new MasterStoneSize { SizeName = "1.25mm", SizeMM = 1.25m },
            new MasterStoneSize { SizeName = "1.5mm",  SizeMM = 1.50m },
            new MasterStoneSize { SizeName = "1.75mm", SizeMM = 1.75m },
            new MasterStoneSize { SizeName = "2.0mm",  SizeMM = 2.00m },
            new MasterStoneSize { SizeName = "2.25mm", SizeMM = 2.25m },
            new MasterStoneSize { SizeName = "2.5mm",  SizeMM = 2.50m },
            new MasterStoneSize { SizeName = "3.0mm",  SizeMM = 3.00m },
            new MasterStoneSize { SizeName = "3.5mm",  SizeMM = 3.50m },
            new MasterStoneSize { SizeName = "4.0mm",  SizeMM = 4.00m },
            new MasterStoneSize { SizeName = "5.0mm",  SizeMM = 5.00m },
            new MasterStoneSize { SizeName = "6.0mm",  SizeMM = 6.00m },
            new MasterStoneSize { SizeName = "6.5mm",  SizeMM = 6.50m },
            new MasterStoneSize { SizeName = "7.0mm",  SizeMM = 7.00m },
            new MasterStoneSize { SizeName = "8.0mm",  SizeMM = 8.00m },
        };

        db.MasterStoneSizes.AddRange(sizes);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} stone sizes.", sizes.Length);
    }

    private static async Task SeedStoneColorsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterStoneColors.AnyAsync()) return;

        var colors = new[]
        {
            new MasterStoneColor { ColorName = "White/Clear" },
            new MasterStoneColor { ColorName = "Pink" },
            new MasterStoneColor { ColorName = "Blue" },
            new MasterStoneColor { ColorName = "Red" },
            new MasterStoneColor { ColorName = "Green" },
            new MasterStoneColor { ColorName = "Yellow" },
            new MasterStoneColor { ColorName = "Purple/Amethyst" },
            new MasterStoneColor { ColorName = "Black" },
            new MasterStoneColor { ColorName = "Champagne" },
            new MasterStoneColor { ColorName = "Multi-Color" },
        };

        db.MasterStoneColors.AddRange(colors);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} stone colors.", colors.Length);
    }

    private static async Task SeedStoneClarityAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterStoneClarity.AnyAsync()) return;

        var claritys = new[]
        {
            new MasterStoneClarity { ClarityName = "AAAAA (Top)",    IsDefault = false },
            new MasterStoneClarity { ClarityName = "AAAA (Premium)", IsDefault = false },
            new MasterStoneClarity { ClarityName = "Standard",       IsDefault = true  },
            new MasterStoneClarity { ClarityName = "Commercial",     IsDefault = false },
            new MasterStoneClarity { ClarityName = "Economy",        IsDefault = false },
        };

        db.MasterStoneClarity.AddRange(claritys);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} stone clarity levels.", claritys.Length);
    }

    private static async Task SeedGradesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterGrades.AnyAsync()) return;

        var grades = new[]
        {
            new MasterGrade { GradeCode = "A", GradeName = "Premium",  DisplayOrder = 1 },
            new MasterGrade { GradeCode = "B", GradeName = "Standard", DisplayOrder = 2 },
            new MasterGrade { GradeCode = "C", GradeName = "Economy",  DisplayOrder = 3 },
        };

        db.MasterGrades.AddRange(grades);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} grades.", grades.Length);
    }

    private static async Task SeedWebsiteDomainsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterWebsiteDomains.AnyAsync()) return;

        var domains = new[]
        {
            new MasterWebsiteDomain { DomainName = "DVN Primary B2B",   DomainUrl = "dvnjewelry.com",  BuyingUnit = "Dozens", CreatedAt = DateTimeOffset.UtcNow },
            new MasterWebsiteDomain { DomainName = "DVN International", DomainUrl = "dvngroup.org",    BuyingUnit = "Pcs",    CreatedAt = DateTimeOffset.UtcNow },
            new MasterWebsiteDomain { DomainName = "Portal B",          DomainUrl = null,              BuyingUnit = "Pcs",    CreatedAt = DateTimeOffset.UtcNow },
        };

        db.MasterWebsiteDomains.AddRange(domains);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} website domains.", domains.Length);
    }

    private static async Task SeedStoneVendorsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterStoneVendors.AnyAsync()) return;

        var vendors = new[]
        {
            new MasterStoneVendor { VendorName = "Default Vendor" },
            new MasterStoneVendor { VendorName = "Mumbai Gems House" },
            new MasterStoneVendor { VendorName = "Bangkok Stones Co" },
        };

        db.MasterStoneVendors.AddRange(vendors);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} stone vendors.", vendors.Length);
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Phase 3 — Pricing Engine Seed Methods
    // ═══════════════════════════════════════════════════════════════════════

    private static async Task SeedProductionProcessesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterProductionProcesses.AnyAsync()) return;

        // Use SET IDENTITY_INSERT to control IDs (13 and 15 as per spec)
        await db.Database.ExecuteSqlRawAsync(@"
            SET IDENTITY_INSERT [masters].[ProductionProcesses] ON;
            INSERT INTO [masters].[ProductionProcesses] (ProcessId, ProcessName, ProcessCode, IsDefault, IsActive)
            VALUES (13, N'DVN Casting Process', N'CASTING', 1, 1),
                   (15, N'DVN Machine Process', N'MACHINE', 0, 1);
            SET IDENTITY_INSERT [masters].[ProductionProcesses] OFF;");
        logger.LogInformation("Seeded 2 production processes (IDs 13, 15).");
    }

    private static async Task SeedProductionCombinationsAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterProductionCombinations.AnyAsync()) return;

        await db.Database.ExecuteSqlRawAsync(@"
            SET IDENTITY_INSERT [masters].[ProductionCombinations] ON;
            INSERT INTO [masters].[ProductionCombinations] (CombinationId, ProcessId, CombinationName, IsDefault, IsActive)
            VALUES (19,   13, N'Standard Casting',     1, 1),
                   (1019, 15, N'Machine Bangle Cat6',  0, 1),
                   (1020, 15, N'Machine Ring Cat5/9',  0, 1);
            SET IDENTITY_INSERT [masters].[ProductionCombinations] OFF;");
        logger.LogInformation("Seeded 3 production combinations.");
    }

    private static async Task SeedLabourTypesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterLabourTypes.AnyAsync()) return;

        // Cat1-Rings=PerGram, Cat2-Earrings=PerGram, Cat3-Necklaces=PerGram,
        // Cat4-Bracelets=PerGram, Cat5-Bangles=PerPiece, Cat6-Pendants=PerPiece,
        // Cat7-Chains=PerGram, Cat8-Anklets=PerGram, Cat9-Cufflinks=PerPiece, Cat10-Sets=PerPiece
        var cats = await db.MasterCategories.ToDictionaryAsync(c => c.CategoryName, c => c.CategoryId);
        int Cat(string name) => cats.TryGetValue(name, out var id) ? id : 0;

        var labourTypes = new[]
        {
            new MasterLabourType { CategoryId = Cat("Rings"),     LabourBasis = "PerGram"  },
            new MasterLabourType { CategoryId = Cat("Earrings"),  LabourBasis = "PerGram"  },
            new MasterLabourType { CategoryId = Cat("Necklaces"), LabourBasis = "PerGram"  },
            new MasterLabourType { CategoryId = Cat("Bracelets"), LabourBasis = "PerGram"  },
            new MasterLabourType { CategoryId = Cat("Bangles"),   LabourBasis = "PerPiece" },
            new MasterLabourType { CategoryId = Cat("Pendants"),  LabourBasis = "PerPiece" },
            new MasterLabourType { CategoryId = Cat("Chains"),    LabourBasis = "PerGram"  },
            new MasterLabourType { CategoryId = Cat("Anklets"),   LabourBasis = "PerGram"  },
            new MasterLabourType { CategoryId = Cat("Cufflinks"), LabourBasis = "PerPiece" },
            new MasterLabourType { CategoryId = Cat("Sets"),      LabourBasis = "PerPiece" },
        };

        var valid = labourTypes.Where(l => l.CategoryId > 0).ToArray();
        db.MasterLabourTypes.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} labour types.", valid.Length);
    }

    private static async Task SeedLabourRatesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterLabourRates.AnyAsync()) return;

        var cats  = await db.MasterCategories.ToDictionaryAsync(c => c.CategoryName, c => c.CategoryId);
        var metals = await db.MasterMetals.ToDictionaryAsync(m => m.MetalCode!, m => m.MetalId);
        var karats = await db.MasterMetalKarats.ToListAsync();
        var grades = await db.MasterGrades.ToDictionaryAsync(g => g.GradeCode, g => g.GradeId);

        int Cat(string name) => cats.TryGetValue(name, out var id) ? id : 0;
        int Metal(string code) => metals.TryGetValue(code, out var id) ? id : 0;
        int Karat(string metalCode, string karatName)
        {
            var mid = Metal(metalCode);
            return karats.FirstOrDefault(k => k.MetalId == mid && k.KaratName == karatName)?.KaratId ?? 0;
        }
        int Grade(string code) => grades.TryGetValue(code, out var id) ? id : 0;

        var today = DateOnly.FromDateTime(DateTime.Today);

        // Gold 18K rates (per gram or per piece)
        // Cat: PerGram categories
        var goldPerGramRates = new[]
        {
            ("Rings",     180m, 150m, 120m),
            ("Earrings",  200m, 160m, 130m),
            ("Necklaces", 150m, 125m, 100m),
            ("Bracelets", 170m, 140m, 110m),
            ("Chains",    160m, 130m, 100m),
            ("Anklets",   170m, 140m, 110m),
        };

        var goldPerPieceRates = new[]
        {
            ("Bangles",   350m, 280m, 200m),
            ("Pendants",  250m, 200m, 150m),
            ("Cufflinks", 400m, 320m, 240m),
            ("Sets",      600m, 480m, 360m),
        };

        var rates = new List<MasterLabourRate>();

        // Helper to add rates for a metal/karat
        void AddRates(string metalCode, string karatName, decimal multiplier)
        {
            int mid = Metal(metalCode);
            int kid = Karat(metalCode, karatName);
            if (mid == 0 || kid == 0) return;

            foreach (var (catName, rA, rB, rC) in goldPerGramRates)
            {
                int cid = Cat(catName);
                if (cid == 0) continue;
                rates.Add(new MasterLabourRate { CategoryId = cid, MetalId = mid, KaratId = kid, GradeId = Grade("A"), LabourBasis = "PerGram",  PerGramRate = Math.Round(rA * multiplier, 2), EffectiveDate = today });
                rates.Add(new MasterLabourRate { CategoryId = cid, MetalId = mid, KaratId = kid, GradeId = Grade("B"), LabourBasis = "PerGram",  PerGramRate = Math.Round(rB * multiplier, 2), EffectiveDate = today });
                rates.Add(new MasterLabourRate { CategoryId = cid, MetalId = mid, KaratId = kid, GradeId = Grade("C"), LabourBasis = "PerGram",  PerGramRate = Math.Round(rC * multiplier, 2), EffectiveDate = today });
            }
            foreach (var (catName, rA, rB, rC) in goldPerPieceRates)
            {
                int cid = Cat(catName);
                if (cid == 0) continue;
                rates.Add(new MasterLabourRate { CategoryId = cid, MetalId = mid, KaratId = kid, GradeId = Grade("A"), LabourBasis = "PerPiece", PerPieceRate = Math.Round(rA * multiplier, 2), EffectiveDate = today });
                rates.Add(new MasterLabourRate { CategoryId = cid, MetalId = mid, KaratId = kid, GradeId = Grade("B"), LabourBasis = "PerPiece", PerPieceRate = Math.Round(rB * multiplier, 2), EffectiveDate = today });
                rates.Add(new MasterLabourRate { CategoryId = cid, MetalId = mid, KaratId = kid, GradeId = Grade("C"), LabourBasis = "PerPiece", PerPieceRate = Math.Round(rC * multiplier, 2), EffectiveDate = today });
            }
        }

        AddRates("AU", "18K",   1.00m);   // Gold 18K — base rates
        AddRates("AG", "925",   0.60m);   // Silver 925 — 60% of Gold
        AddRates("BR", "Brass", 0.40m);   // Brass — 40% of Gold

        var valid = rates.Where(r => r.CategoryId > 0 && r.GradeId > 0).ToArray();
        db.MasterLabourRates.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} labour rates.", valid.Length);
    }

    private static async Task SeedSettingChargesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterSettingCharges.AnyAsync()) return;

        var grades = await db.MasterGrades.ToDictionaryAsync(g => g.GradeCode, g => g.GradeId);
        var stones = await db.MasterStones.ToDictionaryAsync(s => s.StoneCode!, s => s.StoneId);
        var shapes = await db.MasterStoneShapes.ToDictionaryAsync(s => s.ShapeName, s => s.ShapeId);

        int Grade(string code) => grades.TryGetValue(code, out var id) ? id : 0;
        int Stone(string code) => stones.TryGetValue(code, out var id) ? id : 0;
        int Shape(string name) => shapes.TryGetValue(name, out var id) ? id : 0;

        var today = DateOnly.FromDateTime(DateTime.Today);

        var charges = new List<MasterSettingCharge>();

        // CZ/Round size ranges
        var czRoundRanges = new[]
        {
            (0.5m, 1.5m,  2.50m, 2.00m, 1.50m),
            (1.5m, 3.0m,  4.00m, 3.25m, 2.50m),
            (3.0m, 6.0m,  7.00m, 5.50m, 4.00m),
        };
        foreach (var (from, to, cA, cB, cC) in czRoundRanges)
        {
            charges.Add(new MasterSettingCharge { StoneId = Stone("CZ"), StoneShapeId = Shape("Round"),    SizeFromMM = from, SizeToMM = to, GradeId = Grade("A"), ChargePerStoneINR = cA, EffectiveDate = today });
            charges.Add(new MasterSettingCharge { StoneId = Stone("CZ"), StoneShapeId = Shape("Round"),    SizeFromMM = from, SizeToMM = to, GradeId = Grade("B"), ChargePerStoneINR = cB, EffectiveDate = today });
            charges.Add(new MasterSettingCharge { StoneId = Stone("CZ"), StoneShapeId = Shape("Round"),    SizeFromMM = from, SizeToMM = to, GradeId = Grade("C"), ChargePerStoneINR = cC, EffectiveDate = today });
        }

        // CZ/Princess
        charges.Add(new MasterSettingCharge { StoneId = Stone("CZ"), StoneShapeId = Shape("Princess"), SizeFromMM = 1.0m, SizeToMM = 3.0m, GradeId = Grade("A"), ChargePerStoneINR = 5.00m, EffectiveDate = today });
        charges.Add(new MasterSettingCharge { StoneId = Stone("CZ"), StoneShapeId = Shape("Princess"), SizeFromMM = 1.0m, SizeToMM = 3.0m, GradeId = Grade("B"), ChargePerStoneINR = 4.00m, EffectiveDate = today });
        charges.Add(new MasterSettingCharge { StoneId = Stone("CZ"), StoneShapeId = Shape("Princess"), SizeFromMM = 1.0m, SizeToMM = 3.0m, GradeId = Grade("C"), ChargePerStoneINR = 3.00m, EffectiveDate = today });

        // Diamond/Round — premium stone, 5 rows (3 sizes + 2 more ranges for coverage)
        var diaRanges = new[]
        {
            (0.5m, 1.5m,  15.00m, 12.00m, 9.00m),
            (1.5m, 3.0m,  25.00m, 20.00m, 15.00m),
            (3.0m, 6.0m,  45.00m, 36.00m, 27.00m),
            (6.0m, 9.0m,  80.00m, 64.00m, 48.00m),
            (9.0m,15.0m, 120.00m, 96.00m, 72.00m),
        };
        foreach (var (from, to, cA, cB, cC) in diaRanges)
        {
            charges.Add(new MasterSettingCharge { StoneId = Stone("DIA"), StoneShapeId = Shape("Round"), SizeFromMM = from, SizeToMM = to, GradeId = Grade("A"), ChargePerStoneINR = cA, EffectiveDate = today });
            charges.Add(new MasterSettingCharge { StoneId = Stone("DIA"), StoneShapeId = Shape("Round"), SizeFromMM = from, SizeToMM = to, GradeId = Grade("B"), ChargePerStoneINR = cB, EffectiveDate = today });
            charges.Add(new MasterSettingCharge { StoneId = Stone("DIA"), StoneShapeId = Shape("Round"), SizeFromMM = from, SizeToMM = to, GradeId = Grade("C"), ChargePerStoneINR = cC, EffectiveDate = today });
        }

        var valid = charges.Where(c => c.StoneId > 0 && c.StoneShapeId > 0 && c.GradeId > 0).ToArray();
        db.MasterSettingCharges.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} setting charges.", valid.Length);
    }

    private static async Task SeedPlatingRatesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterPlatingRates.AnyAsync()) return;

        var metals  = await db.MasterMetals.ToDictionaryAsync(m => m.MetalCode!, m => m.MetalId);
        var cats    = await db.MasterCategories.ToDictionaryAsync(c => c.CategoryName, c => c.CategoryId);

        int Metal(string code) => metals.TryGetValue(code, out var id) ? id : 0;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var catNames = new[] { "Rings","Earrings","Necklaces","Bracelets","Bangles","Pendants","Chains","Anklets","Cufflinks","Sets" };
        var rates = new List<MasterPlatingRate>();

        foreach (var catName in catNames)
        {
            if (!cats.TryGetValue(catName, out var catId)) continue;
            rates.Add(new MasterPlatingRate { MetalId = Metal("AU"), CategoryId = catId, PricePerGramINR = 25m, EffectiveDate = today });
            rates.Add(new MasterPlatingRate { MetalId = Metal("AG"), CategoryId = catId, PricePerGramINR = 10m, EffectiveDate = today });
            rates.Add(new MasterPlatingRate { MetalId = Metal("BR"), CategoryId = catId, PricePerGramINR =  8m, EffectiveDate = today });
        }

        var valid = rates.Where(r => r.MetalId > 0 && r.CategoryId > 0).ToArray();
        db.MasterPlatingRates.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} plating rates.", valid.Length);
    }

    private static async Task SeedPackingRatesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterPackingRates.AnyAsync()) return;

        var cats = await db.MasterCategories.ToDictionaryAsync(c => c.CategoryName, c => c.CategoryId);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var catNames = new[] { "Rings","Earrings","Necklaces","Bracelets","Bangles","Pendants","Chains","Anklets","Cufflinks","Sets" };

        var rates = catNames
            .Where(n => cats.ContainsKey(n))
            .Select(n => new MasterPackingRate
            {
                CategoryId       = cats[n],
                DomainId         = 1,
                PricePerPieceINR = n == "Sets" ? 30m : 20m,
                EffectiveDate    = today
            }).ToArray();

        db.MasterPackingRates.AddRange(rates);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} packing rates.", rates.Length);
    }

    private static async Task SeedMarginRatesAsync(EosDbContext db, ILogger logger)
    {
        if (await db.MasterMarginRates.AnyAsync()) return;

        var grades = await db.MasterGrades.ToDictionaryAsync(g => g.GradeCode, g => g.GradeId);
        int Grade(string code) => grades.TryGetValue(code, out var id) ? id : 0;
        var today = DateOnly.FromDateTime(DateTime.Today);

        // Domain 1 (DVN Primary B2B): A=35%, B=28%, C=20%
        // Domain 2 (DVN International): A=40%, B=32%, C=25%
        // Domain 3 (Portal B): A=38%, B=30%, C=22%
        var margins = new[]
        {
            new MasterMarginRate { DomainId = 1, GradeId = Grade("A"), MarginValue = 35m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 1, GradeId = Grade("B"), MarginValue = 28m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 1, GradeId = Grade("C"), MarginValue = 20m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 2, GradeId = Grade("A"), MarginValue = 40m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 2, GradeId = Grade("B"), MarginValue = 32m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 2, GradeId = Grade("C"), MarginValue = 25m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 3, GradeId = Grade("A"), MarginValue = 38m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 3, GradeId = Grade("B"), MarginValue = 30m, EffectiveDate = today },
            new MasterMarginRate { DomainId = 3, GradeId = Grade("C"), MarginValue = 22m, EffectiveDate = today },
        };

        var valid = margins.Where(m => m.GradeId > 0).ToArray();
        db.MasterMarginRates.AddRange(valid);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} margin rates.", valid.Length);
    }
}
