
using System.ComponentModel.DataAnnotations;

namespace BookStore.Models
{
    public class Book
    {
        public int Id { get; set; }

        [Display(Name = "Обкладинка книги")]
        public string? ImagePath { get; set; }

        [Required(ErrorMessage = "Введіть назву книги")]
        [StringLength(200, ErrorMessage = "Назва не може перевищувати 200 символів")]
        [Display(Name = "Назва книги")]
        public string Title { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "ISBN")]
        public string? ISBN { get; set; }

        [StringLength(2000)]
        [Display(Name = "Опис книги")]
        public string? Description { get; set; }

        [Range(0.01, 1000000, ErrorMessage = "Ціна повинна бути більшою за 0")]
        [Display(Name = "Ціна, грн")]
        public decimal Price { get; set; }

        [Range(0, 100000, ErrorMessage = "Кількість не може бути від'ємною")]
        [Display(Name = "Кількість на складі")]
        public int Stock { get; set; }

        [Display(Name = "Автор")]
        public int AuthorId { get; set; }

        [Display(Name = "Автор")]
        public Author Author { get; set; } = null!;

        [Display(Name = "Категорія")]
        public int CategoryId { get; set; }

        [Display(Name = "Категорія")]
        public Category Category { get; set; } = null!;

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
