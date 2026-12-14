using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class ProductosPage : ContentPage
{
    private readonly ProductosRepositorio _repo = ServiceLocator.Get<ProductosRepositorio>();

    public ProductosPage() => InitializeComponent();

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
        await Navigation.PushAsync(new ProductoEditPage(new Producto()));

    private async void OnEditar(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: Producto p })
        {
            await Navigation.PushAsync(new ProductoEditPage(p));
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: Producto p } && await Ui.ConfirmarAsync(this, $"¿Eliminar el producto «{p.Nombre}»?"))
        {
            if (await Ui.IntentarAsync(this, () => _repo.EliminarAsync(p.Id)))
            {
                await CargarAsync();
            }
        }
    }
}
