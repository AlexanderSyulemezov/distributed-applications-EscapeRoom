using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EscapeRoomManager.Models;

public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 100 символа.")]
    [Display(Name = "Име")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Описанието може да е до 500 символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Темата е задължителна.")]
    [StringLength(50, ErrorMessage = "Темата може да е до 50 символа.")]
    [Display(Name = "Тема")]
    public string Theme { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Трудността е между 1 и 5.")]
    [Display(Name = "Трудност (1-5)")]
    public int DifficultyLevel { get; set; } = 3;

    [Range(1, 20, ErrorMessage = "Играчите са между 1 и 20.")]
    [Display(Name = "Макс. играчи")]
    public int MaxPlayers { get; set; } = 6;

    [Range(15, 180, ErrorMessage = "Продължителността е между 15 и 180 минути.")]
    [Display(Name = "Продължителност (мин)")]
    public int DurationMinutes { get; set; } = 60;

    [Range(0.01, 1000.00, ErrorMessage = "Цената е между 0.01 и 1000 €.")]
    [Column(TypeName = "decimal(8,2)")]
    [Display(Name = "Цена на човек (€)")]
    public decimal PricePerPerson { get; set; }

    [Display(Name = "Активна")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Създадена на")]
    public DateTime CreatedOn { get; set; }

    [StringLength(200)]
    [Display(Name = "Снимка")]
    public string? ImagePath { get; set; }

    public ICollection<Game> Games { get; set; } = new List<Game>();
}
