using System.Windows;
using System.Windows.Controls;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class AxleLoadView : UserControl
    {
        public AxleLoadView() => InitializeComponent();

        private AxleLoadInputs? Inputs => DataContext as AxleLoadInputs;

        private void Add20t2Axle_Click(object sender, RoutedEventArgs e)
        {
            if (Inputs == null) return;
            Inputs.Items.Add(new AxleLoadItem { Description = "20t 2-Axle — Front (7t)", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Single, AxleLoadKn = 68.7, TireWidthCm = 25, Passes = 300000 });
            Inputs.Items.Add(new AxleLoadItem { Description = "20t 2-Axle — Rear (13t)", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Dual, AxleLoadKn = 127.5, TireWidthCm = 25, Passes = 300000 });
        }

        private void Add20t3Axle_Click(object sender, RoutedEventArgs e)
        {
            if (Inputs == null) return;
            Inputs.Items.Add(new AxleLoadItem { Description = "20t 3-Axle — Front (6t)", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Single, AxleLoadKn = 58.8, TireWidthCm = 25, Passes = 300000 });
            Inputs.Items.Add(new AxleLoadItem { Description = "20t 3-Axle — Rear Tandem (14t)", AxleConfig = AxleConfiguration.Tandem, WheelConfig = WheelType.Dual, AxleLoadKn = 137.3, TireWidthCm = 25, Passes = 300000 });
        }

        private void Add40t5Axle_Click(object sender, RoutedEventArgs e)
        {
            if (Inputs == null) return;
            Inputs.Items.Add(new AxleLoadItem { Description = "40t 5-Axle — Front (6t)", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Single, AxleLoadKn = 58.8, TireWidthCm = 25, Passes = 200000 });
            Inputs.Items.Add(new AxleLoadItem { Description = "40t 5-Axle — Drive Tandem (17t)", AxleConfig = AxleConfiguration.Tandem, WheelConfig = WheelType.Dual, AxleLoadKn = 166.7, TireWidthCm = 25, Passes = 200000 });
            Inputs.Items.Add(new AxleLoadItem { Description = "40t 5-Axle — Trailer Tandem (17t)", AxleConfig = AxleConfiguration.Tandem, WheelConfig = WheelType.Dual, AxleLoadKn = 166.7, TireWidthCm = 25, Passes = 200000 });
        }

        private void AddCustom_Click(object sender, RoutedEventArgs e)
        {
            Inputs?.Items.Add(new AxleLoadItem { Description = "Custom Axle", AxleConfig = AxleConfiguration.Single, WheelConfig = WheelType.Dual, AxleLoadKn = 100.0, TireWidthCm = 25, Passes = 100000 });
        }

        private void RemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            if (Inputs != null && AxleGrid.SelectedItem is AxleLoadItem item)
                Inputs.Items.Remove(item);
        }
    }
}
