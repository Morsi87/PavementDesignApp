using System.Windows;
using System.Windows.Controls;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class Shc308View : UserControl
    {
        public Shc308View()
        {
            InitializeComponent();
            PresetCombo.ItemsSource = Shc308Engine.VehiclePresets;
            RegionCombo.ItemsSource = Shc308Engine.KsaRegions;
            FacilityCombo.ItemsSource = Shc308Engine.FacilityClasses;
        }

        private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is Shc308Inputs inp && PresetCombo.SelectedItem is string preset)
            {
                Shc308Engine.ApplyVehiclePreset(inp, preset);
            }
        }

        private void ApplyPreset_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is Shc308Inputs inp && PresetCombo.SelectedItem is string preset)
            {
                Shc308Engine.ApplyVehiclePreset(inp, preset);
            }
        }
    }
}
