using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using xDocHunter.Models;
using xDocHunter.ViewModels;

namespace xDocHunter.Views;

public interface IWorkspaceView
{
    TextBox SearchBoxControl { get; }
    TreeView FolderTreeControl { get; }
    DataGrid ResultsGridControl { get; }
    ColumnDefinition TreeColumnControl { get; }
    ColumnDefinition SplitterColumnControl { get; }
}

/// <summary>
/// Shared controller wiring search shortcuts, context menus, Save/Filter popups,
/// collapsible folder-tree column sizing, and virtualized folder-follow scrolling
/// uniformly across all workspace layout styles.
/// </summary>
public sealed class WorkspaceController
{
    private readonly IWorkspaceView _view;
    private readonly Func<MainViewModel> _getVm;
    private GridLength _lastTreeWidth = new GridLength(264);
    private IReadOnlyList<FolderNode> _lastLocatedChain = Array.Empty<FolderNode>();
    private int _locateVersion;

    public WorkspaceController(IWorkspaceView view, Func<MainViewModel> getVm)
    {
        _view = view;
        _getVm = getVm;

        _view.ResultsGridControl.LoadingRow += ResultsGrid_LoadingRow;
        _view.ResultsGridControl.SelectionChanged += ResultsGrid_SelectionChanged;
        _view.ResultsGridControl.MouseDoubleClick += ResultsGrid_DoubleClick;
        _view.ResultsGridControl.PreviewKeyDown += ResultsGrid_PreviewKeyDown;
        _view.FolderTreeControl.SelectedItemChanged += FolderTreeView_SelectedItemChanged;
    }

    public void Attach()
    {
        ApplyTreeColumnWidth();
        var vm = _getVm();
        if (vm.SelectedResult is not null)
        {
            var chain = vm.LocateFolderForEntry(vm.SelectedResult);
            _lastLocatedChain = chain;
            if (chain.Count > 0 && vm.ShowTree)
                _ = BringFolderChainIntoViewAsync(chain);
        }
    }

    public void OnShowTreeChanged()
    {
        ApplyTreeColumnWidth();
        var vm = _getVm();
        if (vm.ShowTree && _lastLocatedChain.Count > 0 && vm.FolderTree.Contains(_lastLocatedChain[0]))
            _ = BringFolderChainIntoViewAsync(_lastLocatedChain);
    }

    public void ApplyTreeColumnWidth()
    {
        var vm = _getVm();
        if (vm.ShowTree)
        {
            _view.TreeColumnControl.Width = _lastTreeWidth.Value > 0 ? _lastTreeWidth : new GridLength(264);
            _view.TreeColumnControl.MinWidth = 180;
            _view.SplitterColumnControl.Width = GridLength.Auto;
        }
        else
        {
            if (_view.TreeColumnControl.Width.IsAbsolute && _view.TreeColumnControl.Width.Value > 0)
                _lastTreeWidth = _view.TreeColumnControl.Width;
            _view.TreeColumnControl.MinWidth = 0;
            _view.TreeColumnControl.Width = new GridLength(0);
            _view.SplitterColumnControl.Width = new GridLength(0);
        }
    }

    public void FocusSearch()
    {
        _view.SearchBoxControl.Focus();
        _view.SearchBoxControl.SelectAll();
    }

    public bool IsSearchFocused => _view.SearchBoxControl.IsKeyboardFocusWithin;

    public static void HandleSaveButtonClick(Button button, MainViewModel vm)
    {
        if (vm.IsIndexFromFile)
        {
            vm.UpdateIndexCommand.Execute(null);
            return;
        }

        if (button.ContextMenu is not null)
        {
            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.Placement = PlacementMode.Bottom;
            button.ContextMenu.IsOpen = true;
        }
    }

    public static void HandleFilterButtonClick(Button button, MainViewModel vm)
    {
        if (button.ContextMenu is null) return;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.Placement = PlacementMode.Bottom;
        button.ContextMenu.Closed -= OnMenuClosed;
        button.ContextMenu.Closed += OnMenuClosed;
        button.ContextMenu.IsOpen = true;

        void OnMenuClosed(object s, RoutedEventArgs args)
        {
            if (s is ContextMenu cm) cm.Closed -= OnMenuClosed;
            vm.ApplyExtensionFilterCommand.Execute(null);
        }
    }

    private void ResultsGrid_LoadingRow(object? sender, DataGridRowEventArgs e)
    {
        var grid = _view.ResultsGridControl;
        var menu = new ContextMenu
        {
            Style = (Style)grid.FindResource(typeof(ContextMenu))
        };

        var open = new MenuItem { Header = "Open" };
        open.Click += (_, _) => { if (e.Row.DataContext is FileEntry f) _getVm().OpenFileCommand.Execute(f); };

        var reveal = new MenuItem { Header = "Reveal in Explorer" };
        reveal.Click += (_, _) => { if (e.Row.DataContext is FileEntry f) _getVm().RevealInExplorerCommand.Execute(f); };

        var copy = new MenuItem { Header = "Copy full path" };
        copy.Click += (_, _) => { if (e.Row.DataContext is FileEntry f) _getVm().CopyPathCommand.Execute(f); };

        menu.Items.Add(open);
        menu.Items.Add(reveal);
        menu.Items.Add(copy);
        e.Row.ContextMenu = menu;
    }

    private void ResultsGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_view.ResultsGridControl.SelectedItem is not FileEntry entry)
            return;

        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            _getVm().OpenFileCommand.Execute(entry);
            e.Handled = true;
        }
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
        {
            _getVm().CopyPathCommand.Execute(entry);
            e.Handled = true;
        }
    }

    private void ResultsGrid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_view.ResultsGridControl.SelectedItem is FileEntry entry)
            _getVm().OpenFileCommand.Execute(entry);
    }

    private void FolderTreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is FolderNode node)
            _getVm().SelectFolderCommand.Execute(node);
    }

    private void ResultsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var vm = _getVm();
        var entry = e.AddedItems.OfType<FileEntry>().LastOrDefault()
                    ?? _view.ResultsGridControl.SelectedItem as FileEntry;
        var chain = vm.LocateFolderForEntry(entry);
        _lastLocatedChain = chain;
        if (chain.Count > 0 && vm.ShowTree)
            _ = BringFolderChainIntoViewAsync(chain);
    }

    private async Task BringFolderChainIntoViewAsync(IReadOnlyList<FolderNode> chain)
    {
        var version = ++_locateVersion;
        await Dispatcher.Yield(DispatcherPriority.Loaded);
        if (version != _locateVersion || !_getVm().ShowTree)
            return;

        ItemsControl currentParent = _view.FolderTreeControl;
        TreeViewItem? targetItem = null;

        foreach (var node in chain)
        {
            if (version != _locateVersion)
                return;

            var container = await RealizeTreeItemAsync(currentParent, node, version);
            if (container is null || version != _locateVersion)
                return;

            targetItem = container;
            currentParent = container;
        }

        if (targetItem is not null && version == _locateVersion)
        {
            targetItem.UpdateLayout();
            var width = Math.Max(1, targetItem.ActualWidth);
            var height = Math.Max(1, targetItem.ActualHeight);
            targetItem.BringIntoView(new Rect(0, -32, width, height + 64));
        }
    }

    private async Task<TreeViewItem?> RealizeTreeItemAsync(ItemsControl parent, FolderNode item, int version)
    {
        parent.ApplyTemplate();
        parent.UpdateLayout();

        if (parent.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem direct)
            return direct;

        var idx = parent.Items.IndexOf(item);
        if (idx < 0)
            return null;

        var presenter = FindDirectItemsPresenter(parent);
        if (presenter is not null)
        {
            presenter.ApplyTemplate();
            if (VisualTreeHelper.GetChildrenCount(presenter) > 0
                && VisualTreeHelper.GetChild(presenter, 0) is VirtualizingPanel vsp)
            {
                vsp.BringIndexIntoViewPublic(idx);
            }
        }

        parent.UpdateLayout();
        if (parent.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem realized)
            return realized;

        await Dispatcher.Yield(DispatcherPriority.Loaded);
        if (version != _locateVersion)
            return null;

        return parent.ItemContainerGenerator.ContainerFromItem(item) as TreeViewItem;
    }

    private static ItemsPresenter? FindDirectItemsPresenter(DependencyObject parent)
    {
        var queue = new Queue<DependencyObject>();
        queue.Enqueue(parent);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            int count = VisualTreeHelper.GetChildrenCount(current);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(current, i);
                if (child is ItemsPresenter presenter)
                    return presenter;
                if (child is not TreeViewItem)
                    queue.Enqueue(child);
            }
        }
        return null;
    }
}
