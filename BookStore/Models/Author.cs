
using System.ComponentModel.DataAnnotations;

namespace BookStore.Models
{
    public class Author
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введіть ім'я та прізвище автора")]
        [StringLength(100, ErrorMessage = "Максимум 100 символів")]
        [Display(Name = "Ім'я та прізвище")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Країна")]
        public string? Country { get; set; }

        public ICollection<Book> Books { get; set; } = new List<Book>();
    }
}
