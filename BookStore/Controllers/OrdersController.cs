
using BookStore.Data;
using BookStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Controllers
{
    public class OrdersController : Controller
    {
        private readonly BookStoreContext _context;

        private readonly string[] _statuses =
        {
            "Нове",
            "Оплачене",
            "Відправлене",
            "Виконане",
            "Скасоване"
        };

        public OrdersController(BookStoreContext context)
        {
            _context = context;
        }

        // Список замовлень
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // Детальна інформація про замовлення
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Book)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        // Сторінка створення замовлення
        public async Task<IActionResult> Create()
        {
            await LoadFormData();

            return View(new Order
            {
                OrderDate = DateTime.Now,
                Status = "Нове"
            });
        }

        // Збереження нового замовлення
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Order order)
        {
            ModelState.Remove("Customer");
            ModelState.Remove("OrderItems");

            if (!await _context.Customers.AnyAsync(c => c.Id == order.CustomerId))
            {
                ModelState.AddModelError(
                    "CustomerId",
                    "Оберіть наявного покупця."
                );
            }

            if (!_statuses.Contains(order.Status))
            {
                ModelState.AddModelError(
                    "Status",
                    "Оберіть коректний статус."
                );
            }

            if (ModelState.IsValid)
            {
                order.OrderItems = new List<OrderItem>();

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Замовлення успішно створено!";

                return RedirectToAction(
                    nameof(Details),
                    new { id = order.Id }
                );
            }

            await LoadFormData();

            return View(order);
        }

        // Сторінка редагування замовлення
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.Orders.FindAsync(id);

            if (order == null)
                return NotFound();

            await LoadFormData();

            return View(order);
        }

        // Збереження змін замовлення
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Order order)
        {
            if (id != order.Id)
                return NotFound();

            ModelState.Remove("Customer");
            ModelState.Remove("OrderItems");

            if (!await _context.Customers.AnyAsync(c => c.Id == order.CustomerId))
            {
                ModelState.AddModelError(
                    "CustomerId",
                    "Оберіть наявного покупця."
                );
            }

            if (!_statuses.Contains(order.Status))
            {
                ModelState.AddModelError(
                    "Status",
                    "Оберіть коректний статус."
                );
            }

            var existingOrder = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Book)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (existingOrder == null)
                return NotFound();

            bool wasCancelled = existingOrder.Status == "Скасоване";
            bool willBeCancelled = order.Status == "Скасоване";

            // Перевірка залишків при відновленні замовлення
            if (wasCancelled && !willBeCancelled)
            {
                var groupedItems = existingOrder.OrderItems
                    .GroupBy(i => i.BookId);

                foreach (var group in groupedItems)
                {
                    var book = group.First().Book;
                    int requiredQuantity = group.Sum(i => i.Quantity);

                    if (book.Stock < requiredQuantity)
                    {
                        ModelState.AddModelError(
                            "",
                            $"Недостатньо книги «{book.Title}» на складі. " +
                            $"Доступно: {book.Stock}, потрібно: {requiredQuantity}."
                        );
                    }
                }
            }

            if (ModelState.IsValid)
            {
                // Скасування замовлення:
                // повертаємо книги на склад
                if (!wasCancelled && willBeCancelled)
                {
                    foreach (var item in existingOrder.OrderItems)
                    {
                        item.Book.Stock += item.Quantity;
                    }
                }

                // Відновлення замовлення:
                // повторно списуємо книги зі складу
                if (wasCancelled && !willBeCancelled)
                {
                    foreach (var item in existingOrder.OrderItems)
                    {
                        item.Book.Stock -= item.Quantity;
                    }
                }

                existingOrder.CustomerId = order.CustomerId;
                existingOrder.OrderDate = order.OrderDate;
                existingOrder.Status = order.Status;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Замовлення успішно оновлено!";

                return RedirectToAction(nameof(Index));
            }

            await LoadFormData();

            return View(order);
        }

        // Сторінка видалення замовлення
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        // Підтвердження видалення замовлення
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            if (order.OrderItems.Any())
            {
                TempData["Error"] =
                    "Спочатку видаліть усі позиції цього замовлення.";

                return RedirectToAction(nameof(Index));
            }

            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Замовлення успішно видалено!";

            return RedirectToAction(nameof(Index));
        }

        // Заповнення списків для форм
        private async Task LoadFormData()
        {
            var customers = await _context.Customers
                .OrderBy(c => c.FullName)
                .ToListAsync();

            ViewBag.CustomerId = new SelectList(
                customers,
                "Id",
                "FullName"
            );

            ViewBag.Statuses = new SelectList(_statuses);
        }
    }
}
