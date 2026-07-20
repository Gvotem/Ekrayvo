using System.Windows;
using Ekrayvo.Services;

namespace Ekrayvo.Views;

public partial class OcrResultWindow : Window
{
    public OcrResultWindow(string text)
    {
        InitializeComponent();
        WindowThemeService.UseDarkTitleBar(this);
        ResultText.Text = text;
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText(ResultText.Text);
        CopyButtonText.Text = "Скопировано";
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
