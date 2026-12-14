using eBook.Model.Books;
using eBook.Model.Enums;
using eBook.Services.Database;
using eBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eBook.Services.Subscriptions;

// Jedino mjesto na kojem se odlucuje ima li korisnik pristup Premium sadrzaju.
// Otkazana pretplata daje pristup do datuma isteka; povrat novca skracuje datum isteka na trenutak povrata.
public static class PremiumAccess
{
    public static async Task<bool> HasAsync(ApplicationDbContext db, ICurrentUserService currentUser)
    {
        if (currentUser.IsAdmin)
        {
            return true;
        }

        var userId = currentUser.UserId;
        var now = DateTime.UtcNow;

        return await db.Subscriptions.AnyAsync(subscription =>
            subscription.UserId == userId
            && (subscription.Status == SubscriptionStatus.Active || subscription.Status == SubscriptionStatus.Cancelled)
            && subscription.EndDate > now);
    }

    public static void ApplyTo(IEnumerable<BookListItemResponse> items, bool hasPremiumAccess)
    {
        foreach (var item in items)
        {
            item.CanRead = item.AccessType == BookAccessType.Free || hasPremiumAccess;
        }
    }
}
