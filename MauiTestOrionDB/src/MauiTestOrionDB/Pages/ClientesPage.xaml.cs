using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class ClientesPage : ContentPage
{
    private readonly ClientesRepositorio _repo = ServiceLocator.Get<ClientesRepositorio>();

    public ClientesPage() => InitializeComponent();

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
        await Navigation.PushAsync(new ClienteEditPage(new Cliente()));

    private async void OnEditar(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: Cliente c })
        {
            await Navigation.PushAsync(new ClienteEditPage(c));
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: Cliente c } && await Ui.ConfirmarAsync(this, $"¿Eliminar el cliente «{c.Nombre}»?"))
        {
            if (await Ui.IntentarAsync(this, () => _repo.EliminarAsync(c.Id)))
            {
                await CargarAsync();
            }
        }
    }
}
