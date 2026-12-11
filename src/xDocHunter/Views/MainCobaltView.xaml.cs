using System.Windows;
using System.Windows.Controls;
using xDocHunter.ViewModels;

namespace xDocHunter.Views;

public partial class MainCobaltView : UserControl, IWorkspaceView
{
    public MainCobaltView() => InitializeComponent();

    public TextBox SearchBoxControl => SearchBox;
    public TreeView FolderTreeControl => FolderTreeView;
    public DataGrid ResultsGridControl => ResultsGrid;
    public ColumnDefinition TreeColumnControl => TreeColumn;
    public ColumnDefinition SplitterColumnControl => SplitterColumn;

    private void SaveIndexButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Button b)
            WorkspaceController.HandleSaveButtonClick(b, vm);
    }

    private void FilterButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is Button b)
            WorkspaceController.HandleFilterButtonClick(b, vm);
    }
}
