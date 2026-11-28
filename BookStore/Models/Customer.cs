
using System.ComponentModel.DataAnnotations;

namespace BookStore.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Введіть ім'я та прізвище покупця")]
        [StringLength(100, ErrorMessage = "Максимум 100 символів")]
        [Display(Name = "Ім'я та прізвище")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введіть електронну пошту")]
        [EmailAddress(ErrorMessage = "Введіть коректну електронну адресу")]
        [StringLength(150)]
        [Display(Name = "Електронна пошта")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Номер телефону")]
        public string? Phone { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
