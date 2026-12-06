using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiaryManager.Web.Models;

public enum HoneyType
{
    [Display(Name = "Акациев")] Acacia = 0,
    [Display(Name = "Липов")] Linden = 1,
    [Display(Name = "Слънчогледов")] Sunflower = 2,
    [Display(Name = "Билков")] Herbal = 3,
    [Display(Name = "Манов")] Honeydew = 4,
    [Display(Name = "Полифлорен")] Polyfloral = 5,
    [Display(Name = "Рапичен")] Rapeseed = 6
}

/// <summary>Добив на мед от кошер.</summary>
public class HoneyHarvest
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Изберете кошер.")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете кошер.")]
    [Display(Name = "Кошер")]
    public int HiveId { get; set; }

    public Hive? Hive { get; set; }

    [Required(ErrorMessage = "Датата на добива е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Дата на добив")]
    public DateTime HarvestDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Видът мед е задължителен.")]
    [Display(Name = "Вид мед")]
    public HoneyType HoneyType { get; set; }

    [Range(0.1, 500.0, ErrorMessage = "Количеството трябва да е между {1} и {2} кг.")]
    [Display(Name = "Количество (кг)")]
    public double QuantityKg { get; set; }

    [Range(10.0, 30.0, ErrorMessage = "Влажността трябва да е между {1} и {2}%.")]
    [Display(Name = "Влажност (%)")]
    public double MoisturePercent { get; set; } = 18;

    [Range(typeof(decimal), "0", "1000", ErrorMessage = "Цената трябва да е между {1} и {2} лв.")]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Цена за кг (лв.)")]
    public decimal PricePerKg { get; set; } = 12m;

    [Display(Name = "Продаден")]
    public bool IsSold { get; set; }

    [StringLength(300, ErrorMessage = "Бележките може да са най-много {1} символа.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    [NotMapped]
    [Display(Name = "Обща стойност (лв.)")]
    public decimal TotalValue => Math.Round((decimal)QuantityKg * PricePerKg, 2);
}
