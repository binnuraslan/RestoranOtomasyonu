using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using RestoranOtomasyonu.Desktop.ViewModels;

namespace RestoranOtomasyonu.Desktop.Views;

public partial class AnaPencere : Window
{
    public AnaPencere()
    {
        InitializeComponent();

        // Pencerenin herhangi bir yerinde fare ya da klavye kullanıldığında oturumun zaman aşımı sayacı
        // baştan başlar. Olaylar tünelleme aşamasında ve başka bir denetim işlemiş olsa bile yakalanır.
        AddHandler(PointerPressedEvent, EtkinlikOldu, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(KeyDownEvent, EtkinlikOldu, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerWheelChangedEvent, EtkinlikOldu, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private void EtkinlikOldu(object? gonderen, RoutedEventArgs e)
    {
        (DataContext as AnaPencereViewModel)?.KullaniciEtkinligi();
    }
}
