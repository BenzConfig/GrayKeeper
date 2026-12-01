using System.Windows.Controls;

namespace GrayKeeper.Charts;

public partial class ExpenseChart : UserControl
{
    public ExpenseChart()
    {
        InitializeComponent();
        Chart.Tooltip = new ExpenseTooltip();
    }
}
