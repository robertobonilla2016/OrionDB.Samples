using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class ProveedoresPage : ContentPage
{
    private readonly ProveedoresRepositorio _repo = ServiceLocator.Get<ProveedoresRepositorio>();

    public ProveedoresPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarAsync();
    }

    private Task CargarAsync() => Ui.IntentarAsync(this, async () =>
    {
        Lista.ItemsSource = await _repo.ListarAsync(Buscar.Text);
        Refresh.IsRefreshing = false;
    });

    private async void OnBuscar(object? sender, TextChangedEventArgs e) => await CargarAsync();

    private async void OnRefrescar(object? sender, EventArgs e) => await CargarAsync();

    private async void OnNuevo(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new ProveedorEditPage(new Proveedor()));

    private async void OnEditar(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: Proveedor p })
        {
            await Navigation.PushAsync(new ProveedorEditPage(p));
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: Proveedor p }
            && await Ui.ConfirmarAsync(this, $"¿Eliminar el proveedor «{p.Nombre}»? Sus productos quedarán sin proveedor."))
        {
            if (await Ui.IntentarAsync(this, () => _repo.EliminarAsync(p.Id)))
            {
                await CargarAsync();
            }
        }
    }
}
