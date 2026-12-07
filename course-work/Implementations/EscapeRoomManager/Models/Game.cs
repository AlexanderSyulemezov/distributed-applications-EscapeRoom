using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EscapeRoomManager.Models;

public class Game
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Изберете стая.")]
    [Display(Name = "Стая")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Изберете отбор.")]
    [Display(Name = "Отбор")]
    public int TeamId { get; set; }

    [Required(ErrorMessage = "Началото е задължително.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Начало")]
    public DateTime StartTime { get; set; } = DateTime.Today.AddHours(18);

    [Range(1, 20, ErrorMessage = "Играчите са между 1 и 20.")]
    [Display(Name = "Брой играчи")]
    public int PlayersCount { get; set; } = 4;

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Обща цена (€)")]
    public decimal TotalPrice { get; set; }

    [Range(1, 180, ErrorMessage = "Времето е между 1 и 180 минути.")]
    [Display(Name = "Време за излизане (мин)")]
    public int? CompletionTimeMinutes { get; set; }

    [Display(Name = "Избягали")]
    public bool IsEscaped { get; set; }

    [Range(0, 20, ErrorMessage = "Подсказките са между 0 и 20.")]
    [Display(Name = "Подсказки")]
    public int HintsUsed { get; set; }

    [Range(1.0, 10.0, ErrorMessage = "Оценката е между 1 и 10.")]
    [Display(Name = "Оценка на стаята (1-10)")]
    public double? Rating { get; set; }

    [StringLength(300, ErrorMessage = "Бележките могат да са до 300 символа.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    public Room? Room { get; set; }
    public Team? Team { get; set; }
}
