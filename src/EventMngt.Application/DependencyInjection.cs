using EventMngt.Application.Features.Admin;
using EventMngt.Application.Features.Auth;
using EventMngt.Application.Features.Billing;
using EventMngt.Application.Features.Bookings;
using EventMngt.Application.Features.Catalog;
using EventMngt.Application.Features.Content;
using EventMngt.Application.Features.Gamification;
using EventMngt.Application.Features.Listings;
using EventMngt.Application.Features.Messaging;
using EventMngt.Application.Features.Notifications;
using EventMngt.Application.Features.Planning;
using EventMngt.Application.Features.Promotions;
using EventMngt.Application.Features.Reviews;
using EventMngt.Application.Features.Saved;
using EventMngt.Application.Features.Users;
using EventMngt.Application.Features.Vendors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EventMngt.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IGamificationService, GamificationService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IContentService, ContentService>();
        services.AddScoped<IVendorService, VendorService>();
        services.AddScoped<IListingService, ListingService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IPlanningService, PlanningService>();
        services.AddScoped<ISavedService, SavedService>();
        services.AddScoped<IMessagingService, MessagingService>();
        services.AddScoped<IPromotionService, PromotionService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IAdminService, AdminService>();
        return services;
    }
}
