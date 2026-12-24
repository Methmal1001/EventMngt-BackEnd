namespace EventMngt.Domain.Enums;

// Enum names are serialised as snake_case strings (e.g. PendingReview -> "pending_review"),
// matching the values the Nuxt frontend already uses.

public enum AccountStatus { Active, Suspended, Closed }
public enum TokenPurpose { EmailConfirmation, PasswordReset }
public enum VerificationStatus { Unverified, Pending, Verified, Rejected }
public enum MembershipPlan { Free, Pro, Premium }
public enum MediaType { Image, Video }
public enum ListingStatus { Draft, PendingReview, Published, ChangesRequested, Rejected }
public enum ModerationAction { Submitted, Resubmitted, Approved, Rejected, ChangesRequested, Unpublished, Withdrawn }
public enum PackageTier { Basic, Standard, Premium, Luxury }
public enum BookingStatus { Pending, Quoted, Declined, Confirmed, InProgress, Completed, Cancelled }
public enum ActorType { Customer, Vendor, Admin, System }
public enum ReviewStatus { Published, Hidden, Flagged }
public enum RsvpStatus { Pending, Attending, Declined }
public enum NotificationType { Offer, Booking, Quote, Reminder, Reward, Review, Achievement, Message, System }
public enum AdPlacement { HomeBanner, CatalogueTop, OffersPage }
public enum AdStatus { Pending, Active, Paused, Ended, Rejected }
public enum Audience { Customer, Vendor }
public enum ChallengePeriod { Daily, Weekly }
public enum RewardKind { Coupon, Offer, Benefit }
public enum BadgeCriteriaKind { Action, Points }
public enum InvoiceStatus { Unpaid, Paid, Void }
public enum InvoiceKind { Membership, Advertising }
public enum BillingCycle { Monthly, Yearly, OneOff }
public enum EnquiryStatus { New, Read, Replied, Archived }
public enum AuditAction { Create, Update, Delete, Restore }
