namespace MiNuml.Models;

public class RestockOrder
{
    public int Id { get; set; }
    public int MedicineId { get; set; }
    public Medicine? Medicine { get; set; }
    public int Quantity { get; set; }
    public DateTime OrderedOn { get; set; } = DateTime.Now;
    public bool IsReceived { get; set; }
    public DateTime? ReceivedOn { get; set; }
}
