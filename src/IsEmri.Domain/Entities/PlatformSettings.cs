namespace IsEmri.Domain.Entities;

public class PlatformSettings
{
    public int Id { get; set; } = 1;
    public string PilotCity { get; set; } = "İstanbul";
    public string PilotDistrict { get; set; } = "Kadıköy";
    public decimal DefaultCommissionRate { get; set; } = 0.15m;
    public decimal ProCommissionRate { get; set; } = 0.10m;
    public decimal UstaProMonthlyPrice { get; set; } = 499m;
    public decimal BusinessMonthlyPrice { get; set; } = 999m;
    public int MaxBidsPerOrder { get; set; } = 5;
    public int EmergencyAcceptSlaSeconds { get; set; } = 60;
    public int DisputeWindowHours { get; set; } = 72;
    public decimal LateCancelFeeRate { get; set; } = 0.10m;
}
