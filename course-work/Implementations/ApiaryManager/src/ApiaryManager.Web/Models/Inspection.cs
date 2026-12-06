using System.ComponentModel.DataAnnotations;

namespace ApiaryManager.Web.Models;

/// <summary>Преглед на кошер от пчелар.</summary>
public class Inspection
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Изберете кошер.")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете кошер.")]
    [Display(Name = "Кошер")]
    public int HiveId { get; set; }

    public Hive? Hive { get; set; }

    [Required(ErrorMessage = "Датата на прегледа е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Дата на преглед")]
    public DateTime InspectionDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Името на пчеларя е задължително.")]
    [StringLength(100, ErrorMessage = "Името може да е най-много {1} символа.")]
    [Display(Name = "Пчелар")]
    public string Inspector { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "Силата трябва да е между {1} и {2}.")]
    [Display(Name = "Сила на семейството (1-10)")]
    public int ColonyStrength { get; set; } = 5;

    [Range(-30.0, 50.0, ErrorMessage = "Температурата трябва да е между {1} и {2} °C.")]
    [Display(Name = "Температура (°C)")]
    public double TemperatureC { get; set; } = 20;

    [Display(Name = "Видяна майка")]
    public bool QueenSeen { get; set; }

    [StringLength(100, ErrorMessage = "Полето може да е най-много {1} символа.")]
    [Display(Name = "Открито заболяване")]
    public string? DiseaseDetected { get; set; }

    [StringLength(500, ErrorMessage = "Бележките може да са най-много {1} символа.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }
}
