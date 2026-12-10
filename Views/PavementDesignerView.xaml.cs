using System.Windows.Controls;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class PavementDesignerView : UserControl
    {
        public PavementDesignerView()
        {
            InitializeComponent();
            PresetCombo.ItemsSource = PavementDesignerEngine.CategoryPresets;
            SubbaseCombo.ItemsSource = PavementDesignerEngine.SubbaseOptions;
        }

        private void PresetCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is PavementDesignerInputs inp && PresetCombo.SelectedItem is string preset)
            {
                PavementDesignerEngine.ApplyPreset(inp, preset);
            }
        }
    }
}
