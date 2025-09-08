using CypherSecurity.ViewModels;
using CypherSecurity.Models;

namespace CypherSecurity.Views;

public partial class ScanResultsPopup : ContentPage
{
    public ScanResultsPopup(string title, string message, bool isClean, ScanReport? scanReport = null)
    {
        InitializeComponent();
        BindingContext = new ScanResultsPopupViewModel(title, message, isClean, () =>
        {
            // Close the popup
            Shell.Current.Navigation.PopModalAsync();
        }, scanReport);
    }
}