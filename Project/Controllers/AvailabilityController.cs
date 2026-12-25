using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.Services;
using Project.ViewModels;

namespace Project.Controllers
{
    /// <summary>When and where a caterer takes events. Changes never touch orders already placed.</summary>
    [Authorize(Roles = "Caterer")]
    public class AvailabilityController : Controller
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly TimeProvider _clock;

        public AvailabilityController(VelsoirLeGoutContext context, TimeProvider clock)
        {
            _context = context;
            _clock = clock;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var caterer = await CurrentCatererAsync();

            return caterer == null ? NotFound() : View(new AvailabilityViewModel
            {
                MaxEventsPerDay = caterer.MaxEventsPerDay,
                LeadTimeDays = caterer.LeadTimeDays,
                ServedDistricts = caterer.ServedDistricts,
                BlockedDates = UpcomingBlocks(caterer)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(AvailabilityViewModel model)
        {
            var caterer = await CurrentCatererAsync();

            if (caterer == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.BlockedDates = UpcomingBlocks(caterer);
                return View("Index", model);
            }

            caterer.MaxEventsPerDay = model.MaxEventsPerDay;
            caterer.LeadTimeDays = model.LeadTimeDays;
            caterer.ServedDistricts = Districts.Ankara.Where(model.ServedDistricts.Contains).ToList();
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Availability saved.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Block(DateOnly? date)
        {
            var caterer = await CurrentCatererAsync();

            if (caterer == null)
            {
                return NotFound();
            }

            DateOnly today = Istanbul.Today(_clock);

            if (date is not { } day || day < today || day > today.AddDays(BookingRules.MaxDaysAhead))
            {
                TempData["ErrorMessage"] = "Choose a date within the next year.";
            }
            else if (caterer.BlockedDates.All(b => b.Date != day))
            {
                caterer.BlockedDates.Add(new CatererBlockedDate { Date = day });
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"You will get no new orders for {day:dd.MM.yyyy}. Orders you already have stay as they are.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unblock(DateOnly date)
        {
            var caterer = await CurrentCatererAsync();

            if (caterer == null)
            {
                return NotFound();
            }

            await _context.CatererBlockedDates
                .Where(b => b.CatererProfileId == caterer.CatererProfileId && b.Date == date)
                .ExecuteDeleteAsync();

            return RedirectToAction("Index");
        }

        private List<DateOnly> UpcomingBlocks(CatererProfile caterer)
        {
            DateOnly today = Istanbul.Today(_clock);
            return caterer.BlockedDates.Select(b => b.Date).Where(d => d >= today).Order().ToList();
        }

        private Task<CatererProfile?> CurrentCatererAsync()
        {
            int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            return _context.CatererProfiles.Include(c => c.BlockedDates).FirstOrDefaultAsync(c => c.UserId == userId);
        }
    }
}
