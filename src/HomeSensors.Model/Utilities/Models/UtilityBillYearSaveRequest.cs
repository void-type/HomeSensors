namespace HomeSensors.Model.Utilities.Models;

public class UtilityBillYearSaveRequest
{
    public int Year { get; init; }

    public List<UtilityBillSaveItem> Bills { get; init; } = [];
}
