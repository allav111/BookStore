
using BookStore.Data;
using BookStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Controllers
{
    public class BooksController : Controller
    {
        private readonly BookStoreContext _context;
        private readonly IWebHostEnvironment _environment;

        public BooksController(
            BookStoreContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Завантаження авторів та категорій для форм
        private async Task LoadDropdowns()
        {
            var authors = await _context.Authors
                .OrderBy(a => a.FullName)
                .ToListAsync();

            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.AuthorId = new SelectList(
                authors, "Id", "FullName");

            ViewBag.CategoryId = new SelectList(
                categories, "Id", "Name");
        }

        // Папка для зображень
        private string GetImagesFolder()
        {
            var folder = Path.Combine(
                _environment.WebRootPath
                    ?? Path.Combine(_environment.ContentRootPath, "wwwroot"),
                "images",
                "books"
            );

            Directory.CreateDirectory(folder);

            return folder;
        }

        // Перевірка зображення
        private bool ValidateImage(IFormFile file)
        {
            string[] allowedExtensions =
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };

            string extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            return allowedExtensions.Contains(extension)
                && file.Length <= 5 * 1024 * 1024;
        }

        // Збереження зображення
        private async Task<string> SaveImageAsync(IFormFile file)
        {
            string extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            string fileName = Guid.NewGuid().ToString("N") + extension;

            string fullPath = Path.Combine(
                GetImagesFolder(), fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return "/images/books/" + fileName;
        }

        // Видалення старого зображення
        private void DeleteImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !imagePath.StartsWith(
                    "/images/books/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string fileName = Path.GetFileName(imagePath);
            string fullPath = Path.Combine(GetImagesFolder(), fileName);

            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }


        // Каталог книг із фільтрами та сортуванням
        public async Task<IActionResult> Index(
            string? searchString,
            int? authorId,
            int? categoryId,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortOrder)
        {
            var query = _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .AsQueryable();

            // Пошук за назвою книги або автором
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string search = searchString.Trim();

                query = query.Where(b =>
                    b.Title.Contains(search) ||
                    b.Author.FullName.Contains(search));
            }

            // Фільтр за автором
            if (authorId.HasValue)
            {
                query = query.Where(b =>
                    b.AuthorId == authorId.Value);
            }

            // Фільтр за категорією
            if (categoryId.HasValue)
            {
                query = query.Where(b =>
                    b.CategoryId == categoryId.Value);
            }

            // Мінімальна ціна
            if (minPrice.HasValue)
            {
                query = query.Where(b =>
                    b.Price >= minPrice.Value);
            }

            // Максимальна ціна
            if (maxPrice.HasValue)
            {
                query = query.Where(b =>
                    b.Price <= maxPrice.Value);
            }

            // Сортування
            switch (sortOrder)
            {
                case "popular":
                    query = query
                        .OrderByDescending(b =>
                            _context.OrderItems
                                .Where(oi =>
                                    oi.BookId == b.Id &&
                                    oi.Order.Status != "Скасоване")
                                .Sum(oi => (int?)oi.Quantity) ?? 0)
                        .ThenBy(b => b.Title);
                    break;

                case "newest":
                    query = query
                        .OrderByDescending(b => b.Id);
                    break;

                case "price_asc":
                    query = query
                        .OrderBy(b => b.Price)
                        .ThenBy(b => b.Title);
                    break;

                case "price_desc":
                    query = query
                        .OrderByDescending(b => b.Price)
                        .ThenBy(b => b.Title);
                    break;

                default:
                    sortOrder = "title";

                    query = query
                        .OrderBy(b => b.Title);
                    break;
            }

            // Отримання результатів
            var books = await query.ToListAsync();

            // Автори для фільтра
            var authors = await _context.Authors
                .OrderBy(a => a.FullName)
                .ToListAsync();

            // Категорії для фільтра
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Authors = new SelectList(
                authors,
                "Id",
                "FullName",
                authorId
            );

            ViewBag.Categories = new SelectList(
                categories,
                "Id",
                "Name",
                categoryId
            );

            // Варіанти сортування
            var sortOptions = new List<SelectListItem>
    {
        new SelectListItem
        {
            Value = "title",
            Text = "За назвою"
        },
        new SelectListItem
        {
            Value = "popular",
            Text = "За популярністю"
        },
        new SelectListItem
        {
            Value = "newest",
            Text = "Спочатку новинки"
        },
        new SelectListItem
        {
            Value = "price_asc",
            Text = "Від дешевих до дорогих"
        },
        new SelectListItem
        {
            Value = "price_desc",
            Text = "Від дорогих до дешевих"
        }
    };

            ViewBag.SortOrders = new SelectList(
                sortOptions,
                "Value",
                "Text",
                sortOrder
            );

            // Збереження введених значень
            ViewBag.SearchString = searchString;

            ViewBag.MinPrice = minPrice?.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            );

            ViewBag.MaxPrice = maxPrice?.ToString(
                System.Globalization.CultureInfo.InvariantCulture
            );

            ViewBag.ResultCount = books.Count;

            return View(books);
        }


        // Детальна інформація
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var book = await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound();

            return View(book);
        }

        // Додавання книги
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View();
        }

        // Збереження нової книги
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Book book, IFormFile? imageFile)
        {
            ModelState.Remove("Author");
            ModelState.Remove("Category");
            ModelState.Remove("OrderItems");
            ModelState.Remove("ImagePath");

            if (!await _context.Authors.AnyAsync(
                a => a.Id == book.AuthorId))
            {
                ModelState.AddModelError(
                    "AuthorId", "Оберіть автора зі списку.");
            }

            if (!await _context.Categories.AnyAsync(
                c => c.Id == book.CategoryId))
            {
                ModelState.AddModelError(
                    "CategoryId", "Оберіть категорію зі списку.");
            }

            if (imageFile != null && imageFile.Length > 0 &&
                !ValidateImage(imageFile))
            {
                ModelState.AddModelError(
                    "ImagePath",
                    "Дозволені JPG, JPEG, PNG, WEBP. Максимальний розмір — 5 МБ.");
            }

            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    book.ImagePath = await SaveImageAsync(imageFile);
                }

                _context.Books.Add(book);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Книгу успішно додано до каталогу!";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdowns();
            return View(book);
        }

        // Редагування книги
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var book = await _context.Books.FindAsync(id);

            if (book == null)
                return NotFound();

            await LoadDropdowns();
            return View(book);
        }

        // Збереження змін
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, Book book, IFormFile? imageFile)
        {
            if (id != book.Id)
                return NotFound();

            ModelState.Remove("Author");
            ModelState.Remove("Category");
            ModelState.Remove("OrderItems");
            ModelState.Remove("ImagePath");

            if (!await _context.Authors.AnyAsync(
                a => a.Id == book.AuthorId))
            {
                ModelState.AddModelError(
                    "AuthorId", "Оберіть автора зі списку.");
            }

            if (!await _context.Categories.AnyAsync(
                c => c.Id == book.CategoryId))
            {
                ModelState.AddModelError(
                    "CategoryId", "Оберіть категорію зі списку.");
            }

            if (imageFile != null && imageFile.Length > 0 &&
                !ValidateImage(imageFile))
            {
                ModelState.AddModelError(
                    "ImagePath",
                    "Дозволені JPG, JPEG, PNG, WEBP. Максимальний розмір — 5 МБ.");
            }

            if (ModelState.IsValid)
            {
                var existingBook = await _context.Books.FindAsync(id);

                if (existingBook == null)
                    return NotFound();

                existingBook.Title = book.Title;
                existingBook.ISBN = book.ISBN;
                existingBook.Price = book.Price;
                existingBook.Stock = book.Stock;
                existingBook.AuthorId = book.AuthorId;
                existingBook.CategoryId = book.CategoryId;
                existingBook.Description = book.Description;

                string? oldImagePath = existingBook.ImagePath;

                if (imageFile != null && imageFile.Length > 0)
                {
                    existingBook.ImagePath =
                        await SaveImageAsync(imageFile);
                }

                await _context.SaveChangesAsync();

                if (imageFile != null && imageFile.Length > 0)
                {
                    DeleteImage(oldImagePath);
                }

                TempData["Success"] =
                    "Дані книги успішно оновлено!";

                return RedirectToAction(nameof(Index));
            }

            await LoadDropdowns();
            return View(book);
        }

        // Сторінка видалення
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var book = await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound();

            return View(book);
        }

        // Підтвердження видалення
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _context.Books.FindAsync(id);

            if (book == null)
                return NotFound();

            if (await _context.OrderItems.AnyAsync(
                i => i.BookId == id))
            {
                TempData["Error"] =
                    "Неможливо видалити книгу, оскільки вона є в замовленнях.";

                return RedirectToAction(nameof(Index));
            }

            string? imagePath = book.ImagePath;

            _context.Books.Remove(book);
            await _context.SaveChangesAsync();

            DeleteImage(imagePath);

            TempData["Success"] =
                "Книгу успішно видалено!";

            return RedirectToAction(nameof(Index));
        }
    }
}
