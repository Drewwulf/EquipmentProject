
using EquipmentProject.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ArmiVit.Controllers
{
    // Доступ лише для користувачів із роллю Admin
    [Authorize(Roles = "Admin")]
    public class ConsultationOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ConsultationOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // /ConsultationOrders
        // /ConsultationOrders?status=new
        // /ConsultationOrders?status=done
        public IActionResult Index(string? status)
        {
            ViewBag.NewCount = _context.ConsultationOrders.Count(o => !o.IsProcessed);
            ViewBag.DoneCount = _context.ConsultationOrders.Count(o => o.IsProcessed);
            ViewBag.Status = status;

            var query = _context.ConsultationOrders.AsQueryable();

            if (status == "new")
            {
                query = query.Where(o => !o.IsProcessed);
            }
            else if (status == "done")
            {
                query = query.Where(o => o.IsProcessed);
            }

            var items = query
                .OrderBy(o => o.IsProcessed)
                .ThenByDescending(o => o.CreatedAt)
                .ToList();

            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleProcessed(int id, string? status)
        {
            var order = _context.ConsultationOrders.FirstOrDefault(o => o.Id == id);

            if (order == null)
                return NotFound();

            order.IsProcessed = !order.IsProcessed;
            _context.SaveChanges();

            return RedirectToAction(nameof(Index), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, string? status)
        {
            var order = _context.ConsultationOrders.FirstOrDefault(o => o.Id == id);

            if (order == null)
                return NotFound();

            _context.ConsultationOrders.Remove(order);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index), new { status });
        }
    }
}
