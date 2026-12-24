using EventMngt.Application.Common.Interfaces;
using EventMngt.Application.Features.Auth;
using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Catalog;
using EventMngt.Domain.Entities.Gamification;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Listings;
using EventMngt.Domain.Entities.Site;
using EventMngt.Domain.Entities.Vendors;
using EventMngt.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventMngt.Infrastructure.Persistence.Seed;

/// <summary>Idempotent seeding: reference data always, demo accounts only when Seed:DemoData is true.</summary>
public sealed class DbSeeder(AppDbContext db, IPasswordService passwords, IOptions<SeedOptions> options, ILogger<DbSeeder> logger)
{
    private readonly SeedOptions _options = options.Value;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await SeedRolesAsync(ct);
        await SeedCategoriesAsync(ct);
        await SeedServiceTypesAsync(ct);
        await SeedGamificationAsync(ct);
        await SeedSettingsAsync(ct);
        await SeedFaqsAsync(ct);
        await SeedAdminAsync(ct);
        if (_options.DemoData) await SeedDemoAsync(ct);
    }

    private async Task SeedRolesAsync(CancellationToken ct)
    {
        var descriptions = new Dictionary<string, string>
        {
            [RoleNames.Admin] = "VELORA team: moderation, users, billing and settings",
            [RoleNames.Customer] = "Plans events, requests quotes and books vendors",
            [RoleNames.Vendor] = "Lists services and answers quote requests",
        };
        foreach (var (name, description) in descriptions)
            if (!await db.Roles.IgnoreQueryFilters().AnyAsync(r => r.Name == name, ct))
                db.Roles.Add(new Role { Name = name, NormalizedName = name.ToUpperInvariant(), Description = description });
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedCategoriesAsync(CancellationToken ct)
    {
        if (await db.EventCategories.IgnoreQueryFilters().AnyAsync(ct)) return;
        (string Slug, string Name, string Description)[] rows =
        [
            ("weddings", "Weddings", "Ceremonies and receptions styled around your story, from the poruwa to the final dance."),
            ("birthday-celebrations", "Birthday Celebrations", "Milestone birthdays and joyful parties with themes guests remember for years."),
            ("corporate-events", "Corporate Events", "Conferences, award nights and gala dinners that reflect your brand with polish."),
            ("engagements", "Engagements", "Celebrate the “yes” with a gathering as special and personal as the promise."),
            ("anniversaries", "Anniversaries", "Honour the years together with an intimate evening full of meaning."),
            ("graduations", "Graduations", "Mark the achievement with a celebration worthy of all the hard work."),
            ("baby-showers", "Baby Showers", "Soft palettes, sweet details and gentle hosting to welcome the newest arrival."),
            ("bridal-showers", "Bridal Showers", "Elegant brunches and garden afternoons for the bride and her closest circle."),
            ("private-parties", "Private Parties", "Intimate dinners, family gatherings and exclusive soirées, discreetly managed."),
            ("product-launches", "Product Launches", "Stage-managed reveals with media moments that put your product in the spotlight."),
            ("exhibitions", "Exhibitions", "Trade shows and expos with considered floor plans, branding and visitor flow."),
            ("cultural-events", "Religious & Cultural Events", "Almsgivings, pirith ceremonies, Avurudu festivals and heritage evenings rooted in Sri Lankan tradition."),
            ("concerts-entertainment", "Concerts & Entertainment", "Live music nights, DJ parties, cultural shows and stage productions with full technical support."),
        ];
        db.EventCategories.AddRange(rows.Select((r, i) => new EventCategory { Slug = r.Slug, Name = r.Name, Description = r.Description, SortOrder = i + 1 }));
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedServiceTypesAsync(CancellationToken ct)
    {
        if (await db.ServiceTypes.IgnoreQueryFilters().AnyAsync(ct)) return;
        (string Slug, string Name, string Short, string Icon)[] rows =
        [
            ("event-concept-theme-design", "Event Concept & Theme Design", "Mood boards, colour stories and a creative direction that feels unmistakably yours.", "palette"),
            ("venue-selection", "Venue Selection", "Shortlists, site visits and negotiation for the setting that fits your guest list and vision.", "building"),
            ("decoration-styling", "Decoration & Styling", "Tablescapes, backdrops and installations designed with an editorial eye.", "sparkles"),
            ("catering", "Catering", "Menus, tastings and service styles curated with trusted culinary partners.", "utensils"),
            ("photography-videography", "Photography & Videography", "Storytelling photographers and filmmakers who capture the moments that matter.", "camera"),
            ("entertainment", "Entertainment", "Live bands, DJs, traditional dancers and performers matched to your mood.", "music"),
            ("floral-arrangements", "Floral Arrangements", "Seasonal blooms, bouquets and statement florals sourced with care.", "flower"),
            ("lighting-sound", "Lighting & Sound", "Ambient lighting, staging and crystal-clear audio for every space.", "lightbulb"),
            ("guest-management", "Guest Management", "Invitations, RSVPs, seating plans and guest care handled with warmth.", "users"),
            ("event-coordination", "Event Coordination", "Run-of-show timelines, vendor management and calm on-site direction.", "clipboard"),
            ("cultural-traditional-services", "Cultural & Traditional Services", "Astrologers, poruwa ceremonies, Ashtaka chanting and registrars — the rites that make the day yours.", "landmark"),
            ("bridal-beauty-dressing", "Bridal Beauty & Dressing", "Bridal dressers, hair and make-up artists and saree draping for the whole bridal party.", "gem"),
        ];
        db.ServiceTypes.AddRange(rows.Select((r, i) => new ServiceType { Slug = r.Slug, Name = r.Name, ShortDescription = r.Short, Icon = r.Icon, SortOrder = i + 1 }));
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedGamificationAsync(CancellationToken ct)
    {
        if (!await db.PointRules.IgnoreQueryFilters().AnyAsync(ct))
        {
            (string Key, Audience A, string Label, int Points, int Cap)[] rules =
            [
                ("profile_completed", Audience.Customer, "Completed your profile", 50, 0),
                ("event_created", Audience.Customer, "Created an event", 40, 3),
                ("task_completed", Audience.Customer, "Completed a planning task", 10, 10),
                ("vendor_saved", Audience.Customer, "Saved a vendor", 5, 5),
                ("vendors_compared", Audience.Customer, "Compared vendors", 15, 2),
                ("quote_requested", Audience.Customer, "Requested a quote", 10, 3),
                ("review_verified", Audience.Customer, "Wrote a verified review", 60, 3),
                ("referral_joined", Audience.Customer, "A friend joined with your code", 100, 5),
                ("referral_joined", Audience.Vendor, "A friend joined with your code", 100, 5),
                ("listing_updated", Audience.Vendor, "Kept a listing up to date", 15, 3),
                ("review_verified_received", Audience.Vendor, "Received a verified review", 40, 0),
                ("review_replied", Audience.Vendor, "Replied to a review", 10, 5),
                ("booking_completed", Audience.Vendor, "Completed a booking", 80, 0),
            ];
            db.PointRules.AddRange(rules.Select(r => new PointRule { Key = r.Key, Audience = r.A, Label = r.Label, Points = r.Points, DailyCap = r.Cap }));
        }
        if (!await db.Levels.IgnoreQueryFilters().AnyAsync(ct))
        {
            (Audience A, string Name, int Min, string Perk)[] levels =
            [
                (Audience.Customer, "New Explorer", 0, "Welcome coupon and personalised recommendations"),
                (Audience.Customer, "Event Enthusiast", 250, "Access to member-only offers"),
                (Audience.Customer, "Celebration Planner", 600, "5% planning coupon each quarter"),
                (Audience.Customer, "Event Expert", 1200, "Priority quote responses from Elite vendors"),
                (Audience.Customer, "Master Organizer", 2000, "Free consultation with a VELORA Concierge planner"),
                (Audience.Customer, "Event Champion", 3500, "Exclusive launch invitations and premium rewards"),
                (Audience.Vendor, "Starter Vendor", 0, "Listed in the catalogue"),
                (Audience.Vendor, "Rising Vendor", 400, "Eligible for “New & Rising” recommendations"),
                (Audience.Vendor, "Professional Vendor", 1000, "Profile highlight in category pages"),
                (Audience.Vendor, "Elite Vendor", 2000, "Eligible for editorial featured placement"),
                (Audience.Vendor, "Platinum Vendor", 3500, "Invitations to VELORA promotional campaigns"),
                (Audience.Vendor, "Master Vendor", 5500, "Dedicated partner manager and exclusive benefits"),
            ];
            db.Levels.AddRange(levels.Select((l, i) => new Level { Audience = l.A, Name = l.Name, MinPoints = l.Min, Perk = l.Perk, SortOrder = i }));
        }
        if (!await db.Rewards.IgnoreQueryFilters().AnyAsync(ct))
        {
            db.Rewards.AddRange(
                new Reward { Audience = Audience.Customer, Title = "LKR 2,500 planning coupon", Description = "Use on any confirmed booking (demo coupon).", Cost = 500, Kind = RewardKind.Coupon, Value = "LKR 2,500", Stock = 100 },
                new Reward { Audience = Audience.Customer, Title = "Free concierge call", Description = "30 minutes with a VELORA planner.", Cost = 1200, Kind = RewardKind.Benefit, Value = "30 min", Stock = 20 },
                new Reward { Audience = Audience.Vendor, Title = "One week profile highlight", Description = "Highlighted card in category pages (labelled as highlighted).", Cost = 800, Kind = RewardKind.Benefit, Value = "7 days", Stock = 50 });
        }
        if (!await db.Badges.IgnoreQueryFilters().AnyAsync(ct))
        {
            db.Badges.AddRange(
                new Badge { Audience = Audience.Customer, Name = "First Event Created", Description = "Create your first event plan.", Icon = "calendar-plus", CriteriaKind = BadgeCriteriaKind.Action, CriteriaAction = "event_created", CriteriaCount = 1 },
                new Badge { Audience = Audience.Customer, Name = "Planning Pro", Description = "Complete 10 planning tasks.", Icon = "list-checks", CriteriaKind = BadgeCriteriaKind.Action, CriteriaAction = "task_completed", CriteriaCount = 10 },
                new Badge { Audience = Audience.Customer, Name = "Trusted Reviewer", Description = "Write 3 verified reviews.", Icon = "star", CriteriaKind = BadgeCriteriaKind.Action, CriteriaAction = "review_verified", CriteriaCount = 3 },
                new Badge { Audience = Audience.Vendor, Name = "Five Bookings", Description = "Complete 5 bookings.", Icon = "badge-check", CriteriaKind = BadgeCriteriaKind.Action, CriteriaAction = "booking_completed", CriteriaCount = 5 });
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedSettingsAsync(CancellationToken ct)
    {
        (string Key, string Value, string Description, bool Public)[] rows =
        [
            ("site.name", "VELORA", "Brand name shown across the site", true),
            ("site.tagline", "Sri Lanka’s marketplace for event vendors", "Tagline in the top bar", true),
            ("announcement.enabled", "true", "Show the announcement in the top bar", true),
            ("announcement.text", "New: compare up to four vendors side by side", "Announcement text", true),
            ("contact.email", "hello@velora.lk", "Public contact email", true),
            ("contact.phone", "+94 11 234 5678", "Public contact phone", true),
            ("reviews.autoFlagReports", "3", "Reports needed before a review is hidden for moderation", false),
        ];
        foreach (var r in rows)
            if (!await db.SiteSettings.IgnoreQueryFilters().AnyAsync(s => s.Key == r.Key, ct))
                db.SiteSettings.Add(new SiteSetting { Key = r.Key, Value = r.Value, Description = r.Description, IsPublic = r.Public });
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedFaqsAsync(CancellationToken ct)
    {
        if (await db.Faqs.IgnoreQueryFilters().AnyAsync(ct)) return;
        db.Faqs.AddRange(
            new Faq { GroupName = "General", SortOrder = 1, Question = "Is VELORA free for customers?", Answer = "Yes. Browsing, saving vendors and requesting quotes are free." },
            new Faq { GroupName = "General", SortOrder = 2, Question = "How are vendors ranked?", Answer = "By ratings from real bookings, review count and verification. Paid advertising is always labelled as sponsored and never changes the organic order." },
            new Faq { GroupName = "Reviews", SortOrder = 1, Question = "Who can write a review?", Answer = "Only customers whose booking with that vendor is completed, once per booking." });
        await db.SaveChangesAsync(ct);
    }

    private async Task SeedAdminAsync(CancellationToken ct)
    {
        if (await db.UserRoles.AnyAsync(r => r.Role.Name == RoleNames.Admin, ct)) return;
        if (string.IsNullOrWhiteSpace(_options.AdminPassword))
        {
            logger.LogWarning("No admin account exists and Seed:AdminPassword is not set, so none was created.");
            return;
        }
        await CreateUserAsync("VELORA Admin", _options.AdminEmail, _options.AdminPassword, RoleNames.Admin, ct);
        logger.LogInformation("Seeded admin account {Email}", _options.AdminEmail);
    }

    private async Task SeedDemoAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.DemoPassword)) return;
        var customer = await CreateUserAsync("Nethmi Perera (Demo)", "customer@velora.lk", _options.DemoPassword, RoleNames.Customer, ct);
        var vendorUser = await CreateUserAsync("Kasun Silva (Demo)", "vendor@velora.lk", _options.DemoPassword, RoleNames.Vendor, ct);
        if (customer is null || vendorUser is null || await db.Vendors.AnyAsync(v => v.OwnerUserId == vendorUser.Id, ct)) return;

        var photography = await db.ServiceTypes.FirstAsync(s => s.Slug == "photography-videography", ct);
        var categories = await db.EventCategories.Where(c => c.Slug == "weddings" || c.Slug == "engagements").ToListAsync(ct);
        var vendor = new Vendor
        {
            OwnerUserId = vendorUser.Id, Slug = "lenscraft-studio-demo", Name = "Lenscraft Studio (Demo)", Tagline = "Demo vendor · timeless wedding & event photography",
            Description = "Sample vendor created for testing. Cinematic wedding and event photography across Sri Lanka.", ServiceTypeId = photography.Id,
            District = "Colombo", Phone = "+94 77 000 0000", Email = "vendor@velora.lk", YearsExperience = 9, Verification = VerificationStatus.Verified,
            Specialities = ["Wedding photography", "Pre-shoots"], ServiceAreas = ["Colombo", "Gampaha", "Kandy"],
        };
        foreach (var c in categories) vendor.Categories.Add(new VendorCategory { VendorId = vendor.Id, CategoryId = c.Id });
        var listing = new Listing
        {
            VendorId = vendor.Id, Slug = "wedding-day-coverage-demo", Title = "Wedding day coverage (Demo)", ServiceTypeId = photography.Id,
            Description = "Sample listing for testing.", Status = ListingStatus.Published, SubmittedAtUtc = DateTime.UtcNow, ReviewedAtUtc = DateTime.UtcNow,
        };
        foreach (var c in categories) listing.Categories.Add(new ListingCategory { ListingId = listing.Id, CategoryId = c.Id });
        listing.Packages.Add(new ListingPackage { ListingId = listing.Id, Tier = PackageTier.Basic, Name = "Essentials", Price = 45000, Features = ["6 hours", "300 edited photos"] });
        listing.Packages.Add(new ListingPackage { ListingId = listing.Id, Tier = PackageTier.Premium, Name = "Full day", Price = 95000, Features = ["12 hours", "Photo + video", "Album"] });
        vendor.Listings.Add(listing);
        db.Vendors.Add(vendor);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded demo accounts customer@velora.lk and vendor@velora.lk");
    }

    private async Task<User?> CreateUserAsync(string name, string email, string password, string roleName, CancellationToken ct)
    {
        var normalized = AuthService.Normalize(email);
        var existing = await db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, ct);
        if (existing is not null) return existing;
        var role = await db.Roles.FirstAsync(r => r.Name == roleName, ct);
        var user = new User { Name = name, Email = email, NormalizedEmail = normalized, EmailConfirmed = true, ReferralCode = $"VEL-{roleName.ToUpperInvariant()[..3]}{Random.Shared.Next(100, 999)}" };
        user.PasswordHash = passwords.Hash(user, password);
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }
}
