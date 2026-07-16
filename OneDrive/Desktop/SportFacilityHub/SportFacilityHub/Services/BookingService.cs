using Microsoft.EntityFrameworkCore;
using SportFacilityHub.Data;
using SportFacilityHub.Models;

namespace SportFacilityHub.Services
{
    public interface IBookingService
    {
        Task<bool> HasConflictAsync(int facilityId, DateTime bookingDate, TimeSpan start, TimeSpan end, int? ignoreBookingId = null);
        Task<Booking> CreateBookingAsync(int facilityId, int userId, DateTime bookingDate, TimeSpan start, TimeSpan end, string purpose);
        Task<List<Booking>> ListBookingsAsync(string category = null, string status = null, string searchText = null);
        Task<List<Booking>> ListBookingsForUserAsync(int userId);
        Task<Booking> GetBookingAsync(int id);
        Task UpdateStatusAsync(int bookingId, string newStatus);
        Task RescheduleAsync(int bookingId, DateTime bookingDate, TimeSpan start, TimeSpan end);
        Task CancelAsync(int bookingId);
        Task<List<Booking>> UpcomingBookingsAsync(int daysAhead = 1);
    }

    /// <summary>
    /// Port of BookingManager from database.py. Shared engine for the Room,
    /// Sports, and Equipment booking modules (a/b/c in the brief),
    /// distinguished by the related Facility's Category.
    /// </summary>
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _db;

        public BookingService(ApplicationDbContext db) => _db = db;

        private static void AssertCardActive(AppUser user)
        {
            if (user == null)
                throw new InvalidOperationException("Requester does not exist.");
            if (user.ExpiryDate.Date < DateTime.Today)
                throw new InvalidOperationException(
                    $"{user.Name}'s student ID expired on {user.ExpiryDate:dd-MM-yyyy}. " +
                    "Please renew or update their ID before booking or borrowing.");
        }

        public async Task<bool> HasConflictAsync(int facilityId, DateTime bookingDate, TimeSpan start, TimeSpan end, int? ignoreBookingId = null)
        {
            var existing = await _db.Bookings
                .Where(b => b.FacilityId == facilityId
                         && b.BookingDate.Date == bookingDate.Date
                         && (b.Status == "Pending" || b.Status == "Approved"))
                .ToListAsync();

            foreach (var b in existing)
            {
                if (ignoreBookingId.HasValue && b.Id == ignoreBookingId.Value) continue;
                // Overlap test: new_start < existing_end AND existing_start < new_end
                if (start < b.EndTime && b.StartTime < end)
                    return true;
            }
            return false;
        }

        public async Task<Booking> CreateBookingAsync(int facilityId, int userId, DateTime bookingDate, TimeSpan start, TimeSpan end, string purpose)
        {
            purpose = (purpose ?? "").Trim();
            if (facilityId == 0 || userId == 0 || string.IsNullOrEmpty(purpose))
                throw new InvalidOperationException("Facility, requester, date, start time, end time, and purpose are required.");

            var user = await _db.Users.FindAsync(userId);
            AssertCardActive(user);

            var facility = await _db.Facilities.FindAsync(facilityId)
                ?? throw new InvalidOperationException("Facility does not exist.");
            if (facility.Condition is "Under Maintenance" or "Out of Service")
                throw new InvalidOperationException($"'{facility.Name}' is currently {facility.Condition} and cannot be booked.");
            if (end <= start)
                throw new InvalidOperationException("End time must be after start time.");
            if (await HasConflictAsync(facilityId, bookingDate, start, end))
                throw new InvalidOperationException("This facility is already booked for the selected time slot.");

            var booking = new Booking
            {
                FacilityId = facilityId,
                UserId = userId,
                BookingDate = bookingDate.Date,
                StartTime = start,
                EndTime = end,
                Purpose = purpose,
                Status = "Pending",
                CreatedAt = DateTime.Now
            };
            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync();
            return booking;
        }

        public async Task<List<Booking>> ListBookingsAsync(string category = null, string status = null, string searchText = null)
        {
            var query = _db.Bookings.Include(b => b.Facility).Include(b => b.User).AsQueryable();
            if (!string.IsNullOrEmpty(category) && category != "All")
                query = query.Where(b => b.Facility.Category == category);
            if (!string.IsNullOrEmpty(status) && status != "All")
                query = query.Where(b => b.Status == status);
            if (!string.IsNullOrEmpty(searchText))
                query = query.Where(b => b.Facility.Name.Contains(searchText)
                                       || b.User.Name.Contains(searchText)
                                       || b.Purpose.Contains(searchText));
            return await query.OrderByDescending(b => b.BookingDate).ThenByDescending(b => b.StartTime).ToListAsync();
        }

        public Task<List<Booking>> ListBookingsForUserAsync(int userId) =>
            _db.Bookings.Include(b => b.Facility)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingDate).ThenByDescending(b => b.StartTime)
                .ToListAsync();

        public Task<Booking> GetBookingAsync(int id) =>
            _db.Bookings.Include(b => b.Facility).Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

        public async Task UpdateStatusAsync(int bookingId, string newStatus)
        {
            var booking = await _db.Bookings.Include(b => b.User).FirstOrDefaultAsync(b => b.Id == bookingId)
                ?? throw new InvalidOperationException("Booking not found.");
            if (newStatus == "Approved")
                AssertCardActive(booking.User);
            booking.Status = newStatus;
            await _db.SaveChangesAsync();
        }

        public async Task RescheduleAsync(int bookingId, DateTime bookingDate, TimeSpan start, TimeSpan end)
        {
            var booking = await _db.Bookings.Include(b => b.User).FirstOrDefaultAsync(b => b.Id == bookingId)
                ?? throw new InvalidOperationException("Booking not found.");
            AssertCardActive(booking.User);
            if (await HasConflictAsync(booking.FacilityId, bookingDate, start, end, ignoreBookingId: bookingId))
                throw new InvalidOperationException("New time slot conflicts with an existing booking.");
            booking.BookingDate = bookingDate.Date;
            booking.StartTime = start;
            booking.EndTime = end;
            await _db.SaveChangesAsync();
        }

        public Task CancelAsync(int bookingId) => UpdateStatusAsync(bookingId, "Cancelled");

        public Task<List<Booking>> UpcomingBookingsAsync(int daysAhead = 1)
        {
            var today = DateTime.Today;
            var limit = today.AddDays(daysAhead);
            return _db.Bookings.Include(b => b.Facility).Include(b => b.User)
                .Where(b => b.Status == "Approved" && b.BookingDate >= today && b.BookingDate <= limit)
                .OrderBy(b => b.BookingDate).ThenBy(b => b.StartTime)
                .ToListAsync();
        }
    }
}
