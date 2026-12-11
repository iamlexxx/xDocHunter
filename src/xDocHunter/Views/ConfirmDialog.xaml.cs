using System.Windows;
using System.Windows.Input;

namespace xDocHunter.Views;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog(string title, string message, string? detailPath = null,
        string confirmText = "Confirm", string cancelText = "Cancel")
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
        CancelButton.Content = cancelText;

        if (!string.IsNullOrWhiteSpace(detailPath))
        {
            PathText.Text = detailPath;
            PathText.ToolTip = detailPath;
            PathCard.Visibility = Visibility.Visible;
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
