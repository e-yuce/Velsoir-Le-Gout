using Microsoft.AspNetCore.Mvc;
using Project.Services;

namespace Project.Controllers
{
    /// <summary>
    /// The pretend payment company's own page. It knows nothing about Velsoir's users: like a real one,
    /// it only knows the session in the link.
    /// </summary>
    public class DemoPayController : Controller
    {
        private readonly DemoPay _provider;

        public DemoPayController(DemoPay provider)
        {
            _provider = provider;
        }

        [HttpGet]
        public IActionResult Pay(string id) => _provider.Find(id) is { } session ? Page(session) : NotFound();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(string id, DemoPayChoice? choice)
        {
            if (_provider.Find(id) is not { } session)
            {
                return NotFound();
            }

            if (choice is not { } chosen || !Enum.IsDefined(chosen))
            {
                return Page(session);
            }

            await _provider.ChooseAsync(session, chosen);
            return LocalRedirect(session.ReturnUrl);
        }

        private ViewResult Page(DemoPaySession session)
        {
            ViewBag.IsOver = _provider.IsOver(session);
            return View("Pay", session);
        }
    }
}
