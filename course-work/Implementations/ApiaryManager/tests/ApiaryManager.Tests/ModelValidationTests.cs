using System.ComponentModel.DataAnnotations;
using ApiaryManager.Web.Models;

namespace ApiaryManager.Tests;

/// <summary>Проверява, че ограниченията в модела (които се прилагат и в UI) работят.</summary>
public class ModelValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static bool HasErrorFor(IEnumerable<ValidationResult> results, string member) =>
        results.Any(r => r.MemberNames.Contains(member));

    [Fact]
    public void Apiary_Valid_HasNoErrors()
    {
        var apiary = new Apiary { Name = "Тест", Location = "Пловдив", Latitude = 42, Longitude = 24, AreaSqMeters = 100 };
        Assert.Empty(Validate(apiary));
    }

    [Fact]
    public void Apiary_RequiredAndMaxLength_AreEnforced()
    {
        var apiary = new Apiary { Name = "", Location = new string('x', 151), Latitude = 91 };
        var errors = Validate(apiary);
        Assert.True(HasErrorFor(errors, nameof(Apiary.Name)));
        Assert.True(HasErrorFor(errors, nameof(Apiary.Location)));
        Assert.True(HasErrorFor(errors, nameof(Apiary.Latitude)));
    }

    [Theory]
    [InlineData("K-001", true)]
    [InlineData("K 001", false)]
    [InlineData("К-001", false)] // кирилско К
    [InlineData("ABCDEFGHIJKLMNOPQRSTU", false)] // 21 символа
    public void Hive_Code_FormatAndLength(string code, bool valid)
    {
        var hive = new Hive { Code = code, ApiaryId = 1 };
        Assert.Equal(valid, !HasErrorFor(Validate(hive), nameof(Hive.Code)));
    }

    [Fact]
    public void Hive_WithoutApiary_IsInvalid()
    {
        var hive = new Hive { Code = "K-1", ApiaryId = 0 };
        Assert.True(HasErrorFor(Validate(hive), nameof(Hive.ApiaryId)));
    }

    [Fact]
    public void Inspection_StrengthAndInspector_AreValidated()
    {
        var inspection = new Inspection { HiveId = 1, Inspector = "", ColonyStrength = 11, TemperatureC = 60 };
        var errors = Validate(inspection);
        Assert.True(HasErrorFor(errors, nameof(Inspection.Inspector)));
        Assert.True(HasErrorFor(errors, nameof(Inspection.ColonyStrength)));
        Assert.True(HasErrorFor(errors, nameof(Inspection.TemperatureC)));
    }

    [Fact]
    public void Harvest_TotalValue_IsQuantityTimesPrice()
    {
        var harvest = new HoneyHarvest { QuantityKg = 12.5, PricePerKg = 14m };
        Assert.Equal(175.00m, harvest.TotalValue);
    }

    [Fact]
    public void Harvest_NotesLongerThan300_IsInvalid()
    {
        var harvest = new HoneyHarvest { HiveId = 1, QuantityKg = 5, Notes = new string('a', 301) };
        Assert.True(HasErrorFor(Validate(harvest), nameof(HoneyHarvest.Notes)));
    }
}
