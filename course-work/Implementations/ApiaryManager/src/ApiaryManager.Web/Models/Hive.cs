using System.ComponentModel.DataAnnotations;

namespace ApiaryManager.Web.Models;

public enum HiveType
{
    [Display(Name = "Дадан-Блат")] DadantBlatt = 0,
    [Display(Name = "Лангстрот-Рут")] LangstrothRoot = 1,
    [Display(Name = "Фарар")] Farrar = 2,
    [Display(Name = "Многокорпусен")] MultiBody = 3,
    [Display(Name = "Нуклеус")] Nucleus = 4
}

/// <summary>Кошер (пчелно семейство) в даден пчелин.</summary>
public class Hive
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Кодът е задължителен.")]
    [StringLength(20, ErrorMessage = "Кодът може да е най-много {1} символа.")]
    [RegularExpression(@"^[A-Za-z0-9-]+$", ErrorMessage = "Кодът може да съдържа само латински букви, цифри и тире.")]
    [Display(Name = "Код")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Типът на кошера е задължителен.")]
    [Display(Name = "Тип")]
    public HiveType HiveType { get; set; }

    [StringLength(50, ErrorMessage = "Породата може да е най-много {1} символа.")]
    [Display(Name = "Порода на майката")]
    public string? QueenBreed { get; set; }

    [Range(2000, 2100, ErrorMessage = "Годината трябва да е между {1} и {2}.")]
    [Display(Name = "Година на майката")]
    public int QueenYear { get; set; } = DateTime.Today.Year;

    [Range(1, 40, ErrorMessage = "Рамките трябва да са между {1} и {2}.")]
    [Display(Name = "Брой рамки")]
    public int FramesCount { get; set; } = 10;

    [Required(ErrorMessage = "Датата на поставяне е задължителна.")]
    [DataType(DataType.Date)]
    [Display(Name = "Поставен на")]
    public DateTime InstalledOn { get; set; } = DateTime.Today;

    [Display(Name = "Активен")]
    public bool IsActive { get; set; } = true;

    [StringLength(260)]
    [Display(Name = "Снимка")]
    public string? PhotoPath { get; set; }

    [Required(ErrorMessage = "Изберете пчелин.")]
    [Range(1, int.MaxValue, ErrorMessage = "Изберете пчелин.")]
    [Display(Name = "Пчелин")]
    public int ApiaryId { get; set; }

    public Apiary? Apiary { get; set; }

    public ICollection<Inspection> Inspections { get; set; } = new List<Inspection>();
    public ICollection<HoneyHarvest> Harvests { get; set; } = new List<HoneyHarvest>();
}
