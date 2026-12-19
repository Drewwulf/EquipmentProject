
using EquipmentProject.Data;
using Microsoft.AspNetCore.Mvc;

namespace ArmiVit.Controllers
{
    // УВАГА: тут телефони клієнтів, тому цей контролер має бути доступний лише адміну.
    // Постав на нього той самий атрибут/перевірку входу, що й на ваших інших адмін-контролерах
    // (наприклад [Authorize] або ваш власний фільтр). Інакше список побачить кожен, хто знає адресу.
    public class ConsultationOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ConsultationOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // /ConsultationOrders             — усі замовлення
        // /ConsultationOrders?status=new   — нові
        // /ConsultationOrders?status=done  — оброблені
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

            // Спочатку нові, у кожній групі найсвіжіші зверху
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
            {
                return NotFound();
            }

            order.IsProcessed = !order.IsProcessed;
            _context.SaveChanges();

            return RedirectToAction(nameof(Index), new { status });
        }

        // Видалення остаточне (у списку воно підтверджується вікном «Видалити?»)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, string? status)
        {
            var order = _context.ConsultationOrders.FirstOrDefault(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            _context.ConsultationOrders.Remove(order);
            _context.SaveChanges();

            return RedirectToAction(nameof(Index), new { status });
        }
    }
}