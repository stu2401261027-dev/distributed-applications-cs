using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiaryManager.Web.Models;

/// <summary>Пчелин – място, на което са разположени кошерите.</summary>
public class Apiary
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(100, ErrorMessage = "Името може да е най-много {1} символа.")]
    [Display(Name = "Име на пчелина")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Местоположението е задължително.")]
    [StringLength(150, ErrorMessage = "Местоположението може да е най-много {1} символа.")]
    [Display(Name = "Местоположение")]
    public string Location { get; set; } = string.Empty;

    [Range(-90.0, 90.0, ErrorMessage = "Географската ширина трябва да е между {1} и {2}.")]
    [Display(Name = "Географска ширина")]
    public double Latitude { get; set; }

    [Range(-180.0, 180.0, ErrorMessage = "Географската дължина трябва да е между {1} и {2}.")]
    [Display(Name = "Географска дължина")]
    public double Longitude { get; set; }

    [Required(ErrorMessage = "Датата на създаване е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Създаден на")]
    public DateTime EstablishedOn { get; set; } = DateTime.Today;

    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Площта трябва да е между {1} и {2} кв. м.")]
    [Column(TypeName = "decimal(12,2)")]
    [Display(Name = "Площ (кв. м)")]
    public decimal AreaSqMeters { get; set; }

    [Display(Name = "Биологичен")]
    public bool IsOrganic { get; set; }

    [StringLength(500, ErrorMessage = "Бележките може да са най-много {1} символа.")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    public ICollection<Hive> Hives { get; set; } = new List<Hive>();
}
