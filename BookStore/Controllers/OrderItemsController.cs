
using BookStore.Data;
using BookStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Controllers
{
    public class OrderItemsController : Controller
    {
        private readonly BookStoreContext _context;

        public OrderItemsController(BookStoreContext context)
        {
            _context = context;
        }

        // Сторінка додавання книги до замовлення
        public async Task<IActionResult> Create(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return NotFound();

            if (order.Status == "Скасоване")
            {
                TempData["Error"] = "Не можна додавати книги до скасованого замовлення.";
                return RedirectToAction("Details", "Orders", new { id = orderId });
            }

            await LoadBooks();

            ViewBag.OrderId = order.Id;
            ViewBag.OrderInfo = $"Замовлення №{order.Id} — {order.Customer.FullName}";

            return View(new OrderItem
            {
                OrderId = orderId,
                Quantity = 1
            });
        }

        // Збереження позиції замовлення
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OrderItem item)
        {
            ModelState.Remove("Order");
            ModelState.Remove("Book");
            ModelState.Remove("UnitPrice");

            var order = await _context.Orders
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.Id == item.OrderId);

            var book = await _context.Books.FindAsync(item.BookId);

            if (order == null)
                return NotFound();

            if (order.Status == "Скасоване")
            {
                ModelState.AddModelError("", "Не можна додавати книги до скасованого замовлення.");
            }

            if (book == null)
            {
                ModelState.AddModelError("BookId", "Оберіть наявну книгу.");
            }

            if (item.Quantity < 1)
            {
                ModelState.AddModelError("Quantity", "Кількість повинна бути не меншою за 1.");
            }

            if (book != null && item.Quantity > book.Stock)
            {
                ModelState.AddModelError(
                    "Quantity",
                    $"На складі доступно лише {book.Stock} шт.");
            }

            if (ModelState.IsValid && book != null)
            {
                // Фіксуємо ціну на момент оформлення
                item.UnitPrice = book.Price;

                // Списуємо книги зі складу
                book.Stock -= item.Quantity;

                _context.OrderItems.Add(item);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Книгу успішно додано до замовлення!";

                return RedirectToAction(
                    "Details",
                    "Orders",
                    new { id = item.OrderId });
            }

            await LoadBooks();

            ViewBag.OrderId = item.OrderId;
            ViewBag.OrderInfo = $"Замовлення №{order.Id} — {order.Customer.FullName}";

            return View(item);
        }

        // Перегляд видалення позиції
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var item = await _context.OrderItems
                .Include(i => i.Book)
                .Include(i => i.Order)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
                return NotFound();

            return View(item);
        }

        // Підтвердження видалення позиції
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var item = await _context.OrderItems
                .Include(i => i.Book)
                .Include(i => i.Order)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
                return NotFound();

            int orderId = item.OrderId;

            // Повертаємо книги на склад,
            // якщо замовлення ще не було скасоване
            if (item.Order.Status != "Скасоване")
            {
                item.Book.Stock += item.Quantity;
            }

            _context.OrderItems.Remove(item);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Позицію замовлення успішно видалено!";

            return RedirectToAction(
                "Details",
                "Orders",
                new { id = orderId });
        }

        // Завантаження доступних книг
        private async Task LoadBooks()
        {
            var books = await _context.Books
                .Where(b => b.Stock > 0)
                .OrderBy(b => b.Title)
                .ToListAsync();

            ViewBag.BookId = new SelectList(
                books,
                "Id",
                "Title"
            );
        }
    }
}
