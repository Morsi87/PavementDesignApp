using System.Windows.Controls;
using PavementDesignApp.Engine;
using PavementDesignApp.Models;

namespace PavementDesignApp.Views
{
    public partial class GeogridView : UserControl
    {
        public GeogridView()
        {
            InitializeComponent();
            ProductCombo.ItemsSource = GeogridEngine.ProductPresets;
        }

        private void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is GeogridInputs inp && ProductCombo.SelectedItem is string preset)
            {
                GeogridEngine.ApplyProductPreset(inp, preset);
            }
        }
    }
}
