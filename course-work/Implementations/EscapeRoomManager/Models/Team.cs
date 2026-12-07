using System.ComponentModel.DataAnnotations;

namespace EscapeRoomManager.Models;

public class Team
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 100 символа.")]
    [Display(Name = "Име на отбора")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Капитанът е задължителен.")]
    [StringLength(100, ErrorMessage = "Името на капитана може да е до 100 символа.")]
    [Display(Name = "Капитан")]
    public string CaptainName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Имейлът е задължителен.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [StringLength(150, ErrorMessage = "Имейлът може да е до 150 символа.")]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Невалиден телефонен номер.")]
    [StringLength(20, ErrorMessage = "Телефонът може да е до 20 символа.")]
    [Display(Name = "Телефон")]
    public string? PhoneNumber { get; set; }

    [Range(1, 20, ErrorMessage = "Членовете са между 1 и 20.")]
    [Display(Name = "Брой членове")]
    public int MembersCount { get; set; } = 4;

    [Display(Name = "Редовен клиент")]
    public bool IsRegular { get; set; }

    [Display(Name = "Регистриран на")]
    public DateTime RegisteredOn { get; set; }

    [StringLength(300, ErrorMessage = "Бележките могат да са до 300 символа.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    public ICollection<Game> Games { get; set; } = new List<Game>();
}
