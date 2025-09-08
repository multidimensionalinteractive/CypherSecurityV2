using CypherSecurity.ViewModels;

namespace CypherSecurity.Views;

public partial class ReportsPage : ContentPage
{
    public ReportsPage()
    {
        InitializeComponent();
        BindingContext = new ReportsViewModel();
    }
}