namespace GrayKeeper.Models;

public class Expense
{

    public DateTime Date { get; set; }

    public decimal Rent { get; set; }

    public decimal Daily { get; set; }

    public decimal Fuel { get; set; }

    public decimal Tickets { get; set; }

    public decimal Other { get; set; }

    public decimal Income { get; set; }

    public decimal TotalExpense
    {
        get
        {
            return Rent +
                   Daily +
                   Fuel +
                   Tickets +
                   Other;
        }
    }

    public decimal Balance
    {
        get
        {
            return Income - TotalExpense;
        }
    }

}