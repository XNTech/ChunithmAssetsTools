using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using ChunithmAssetsTools.Gui.Services;

namespace ChunithmAssetsTools.Gui.Views.Dialogs;

public partial class MessageDialog : Window
{
    private static readonly Geometry WarningGeometry =
        Geometry.Parse("M1,21 H23 L12,2 Z M13,18 H11 V16 H13 Z M13,14 H11 V10 H13 Z");

    public MessageDialog()
    {
        InitializeComponent();
        Opened += (_, _) => WindowTheme.Apply(this);
    }

    public static async Task<bool> ShowAsync(
        Window owner,
        string title,
        string message,
        string okText = "确定",
        string? cancelText = "取消",
        bool danger = false,
        bool warning = false)
    {
        var dialog = new MessageDialog();
        dialog.TitleText.Text = title;
        dialog.MessageText.Text = message;
        dialog.OkButton.Content = okText;
        if (danger)
        {
            dialog.OkButton.Classes.Remove("primary");
            dialog.OkButton.Classes.Add("danger");
        }

        if (cancelText is null)
        {
            dialog.CancelButton.IsVisible = false;
        }
        else
        {
            dialog.CancelButton.Content = cancelText;
        }

        if (danger || warning)
        {
            dialog.DialogIcon.Data = WarningGeometry;
            dialog.DialogIcon.Classes.Remove("accent");
            dialog.DialogIcon.Classes.Add(danger ? "danger" : "warning");
            dialog.IconBox.Classes.Remove("softAccent");
            dialog.IconBox.Classes.Add(danger ? "softDanger" : "softWarning");
        }

        dialog.OkButton.Click += (_, _) => dialog.Close(true);
        dialog.CancelButton.Click += (_, _) => dialog.Close(false);
        dialog.KeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
            {
                dialog.Close(false);
            }
        };

        dialog.Opened += (_, _) => dialog.OkButton.Focus();
        return await dialog.ShowDialog<bool>(owner);
    }
}
