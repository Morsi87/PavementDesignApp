using System.Windows.Controls;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class AcpaToolsView : UserControl
    {
        public AcpaToolsView()
        {
            InitializeComponent();
            SubbasePresetCombo.ItemsSource = AcpaToolsEngine.SubbasePresets;
            RoadClassCombo.ItemsSource = AcpaToolsEngine.RoadClasses;
        }

        private void SubbasePresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is AcpaToolsInputs inp && SubbasePresetCombo.SelectedItem is string preset)
            {
                AcpaToolsEngine.ApplySubbasePreset(inp, preset);
            }
        }
    }
}
