using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project.Models;
using Project.ViewModels;

namespace Project.Controllers
{
    public class HomeController : Controller
    {
        private readonly VelsoirLeGoutContext _context;

        public HomeController(VelsoirLeGoutContext context)
        {
            _context = context;
        }

        [ResponseCache(NoStore = true)]
        [IgnoreAntiforgeryToken]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
        }

        public IActionResult Index()
        {
            if (User.Identity != null &&
                User.Identity.IsAuthenticated &&
                User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            var featuredMenus = _context.MenuItems
                .AsNoTracking()
                .Include(m => m.CatererProfile)
                .Where(m =>
                    m.IsAvailable == true &&
                    m.CatererProfile.IsApproved == true)
                .OrderByDescending(m => m.MenuItemId)
                .Take(6)
                .ToList();

            var viewModel = new HomeIndexViewModel
            {
                FeaturedMenus = featuredMenus
            };

            return View(viewModel);
        }
    }
}
