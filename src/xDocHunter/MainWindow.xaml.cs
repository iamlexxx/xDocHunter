using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using xDocHunter.Services;
using xDocHunter.Themes;
using xDocHunter.ViewModels;
using xDocHunter.Views;

namespace xDocHunter;

public partial class MainWindow : Window
{
    private MainViewModel Vm => (MainViewModel)DataContext;
    private WorkspaceController? _controller;

    public MainWindow()
    {
        InitializeComponent();
        Closed += OnClosed;
        ThemeManager.StyleChanged += OnThemeStyleChanged;
        ApplyWorkspaceStyle(ThemeManager.CurrentStyle);

        Loaded += (_, _) =>
        {
            if (DataContext is INotifyPropertyChanged npc)
                npc.PropertyChanged += Vm_PropertyChanged;
            _controller?.Attach();
        };
    }

    public void ApplyWorkspaceStyle(UiStyle style)
    {
        UserControl view = style switch
        {
            UiStyle.Cobalt => new MainCobaltView(),
            UiStyle.WarmStudio => new MainWarmView(),
            _ => new MainSwissView()
        };

        view.DataContext = DataContext;
        WorkspaceHost.Content = view;
        _controller = new WorkspaceController((IWorkspaceView)view, () => Vm);
        _controller.Attach();
    }

    private void OnThemeStyleChanged(UiStyle style) => ApplyWorkspaceStyle(style);

    private void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ShowTree))
            _controller?.OnShowTreeChanged();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        ThemeManager.StyleChanged -= OnThemeStyleChanged;
        if (DataContext is IDisposable d) d.Dispose();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control && Vm.ShowMain)
        {
            _controller?.FocusSearch();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.B && Keyboard.Modifiers == ModifierKeys.Control && Vm.ShowMain)
        {
            Vm.ToggleTreeCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && (_controller?.IsSearchFocused ?? false) && Vm.HasSearchText)
        {
            Vm.ClearSearchCommand.Execute(null);
            e.Handled = true;
        }
    }
}
