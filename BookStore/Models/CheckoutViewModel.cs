
using System.ComponentModel.DataAnnotations;

namespace BookStore.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Введіть ім'я та прізвище")]
        [StringLength(100)]
        [Display(Name = "Ім'я та прізвище")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Введіть електронну пошту")]
        [EmailAddress(ErrorMessage = "Введіть коректну електронну пошту")]
        [StringLength(150)]
        [Display(Name = "Електронна пошта")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Номер телефону")]
        public string? Phone { get; set; }
    }
}
