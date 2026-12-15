using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MiNuml.Models;

public enum StockStatus { Available, Low, Expiring, OutOfStock, Expired }

public class Medicine
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [Range(0, 100000)]
    public int Stock { get; set; }

    [Range(0, 100000), Display(Name = "Minimum level")]
    public int MinimumLevel { get; set; }

    [DataType(DataType.Date), Display(Name = "Expiry")]
    public DateTime ExpiryDate { get; set; }

    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<RestockOrder> RestockOrders { get; set; } = new List<RestockOrder>();

    [NotMapped]
    public int DaysToExpiry => (int)(ExpiryDate.Date - DateTime.Today).TotalDays;

    [NotMapped]
    public StockStatus Status =>
        Stock <= 0 ? StockStatus.OutOfStock :
        DaysToExpiry < 0 ? StockStatus.Expired :     // new
        Stock < MinimumLevel ? StockStatus.Low :
        DaysToExpiry < 90 ? StockStatus.Expiring :
        StockStatus.Available;

    /// <summary>CSS class used by the stock bars: out / low / soon / ok.</summary>
    [NotMapped]
    public string StatusCss => Status switch
    {
        StockStatus.OutOfStock => "out",
        StockStatus.Expired => "soon",
        StockStatus.Low => "low",
        StockStatus.Expiring => "soon",
        _ => "ok"          // must be last
    };
}
