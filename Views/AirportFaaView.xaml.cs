using System.Windows.Controls;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class AirportFaaView : UserControl
    {
        public AirportFaaView()
        {
            InitializeComponent();
            AircraftCombo.ItemsSource = AirportFaaEngine.AircraftPresets;
        }

        private void AircraftCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is AirportFaaInputs inp && AircraftCombo.SelectedItem is string preset)
            {
                AirportFaaEngine.ApplyAircraftPreset(inp, preset);
            }
        }
    }
}
