using System.Windows.Controls;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class OverlayView : UserControl
    {
        public OverlayView()
        {
            InitializeComponent();
            ConditionCombo.ItemsSource = OverlayEngine.ConditionPresets;
        }

        private void ConditionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is OverlayInputs inp && ConditionCombo.SelectedItem is string preset)
            {
                OverlayEngine.ApplyConditionPreset(inp, preset);
            }
        }
    }
}
