using ApiaryManager.Web.Models;

namespace ApiaryManager.Web.ViewModels;

public class DashboardViewModel
{
    public int ApiariesCount { get; set; }
    public int ActiveHivesCount { get; set; }
    public int InactiveHivesCount { get; set; }
    public int InspectionsLast30Days { get; set; }
    public int DiseaseAlertsLast30Days { get; set; }
    public double HoneyKgThisYear { get; set; }
    public double HoneyKgTotal { get; set; }
    public decimal SoldValueTotal { get; set; }
    public List<(string Type, double Kg)> KgByHoneyType { get; set; } = new();
    public List<Inspection> RecentInspections { get; set; } = new();
}
