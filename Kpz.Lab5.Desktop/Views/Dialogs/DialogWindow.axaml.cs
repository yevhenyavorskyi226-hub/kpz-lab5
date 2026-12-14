using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Kpz.Lab5.Desktop.Views.Dialogs;

public partial class DialogWindow : Window
{
    public DialogWindow()
    {
        InitializeComponent();
        // Логіка лише представлення: фокус на першому полі форми (або на безпечній кнопці підтвердження),
        // щоб діалогом можна було користуватися з клавіатури одразу після відкриття.
        Opened += (_, _) => this.GetVisualDescendants()
            .OfType<Control>()
            .FirstOrDefault(c => c.Name == "InitialFocus")
            ?.Focus();
    }
}
