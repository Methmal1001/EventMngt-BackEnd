using EventMngt.Domain.Common;
using EventMngt.Domain.Entities.Identity;
using EventMngt.Domain.Entities.Vendors;

namespace EventMngt.Domain.Entities.Engagement;

public class WishlistItem : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
}

public class SavedComparison : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public ICollection<SavedComparisonVendor> Vendors { get; set; } = [];
}

public class SavedComparisonVendor : BaseEntity
{
    public Guid SavedComparisonId { get; set; }
    public SavedComparison SavedComparison { get; set; } = null!;
    public Guid VendorId { get; set; }
    public Vendor Vendor { get; set; } = null!;
    public int SortOrder { get; set; }
}
