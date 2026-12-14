using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class CategoriasPage : ContentPage
{
    private readonly CategoriasRepositorio _repo = ServiceLocator.Get<CategoriasRepositorio>();

    public CategoriasPage() => InitializeComponent();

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
        await Navigation.PushAsync(new CategoriaEditPage(new Categoria()));

    private async void OnEditar(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: Categoria c })
        {
            await Navigation.PushAsync(new CategoriaEditPage(c));
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: Categoria c } && await Ui.ConfirmarAsync(this, $"¿Eliminar la categoría «{c.Nombre}»?"))
        {
            if (await Ui.IntentarAsync(this, () => _repo.EliminarAsync(c.Id)))
            {
                await CargarAsync();
            }
        }
    }
}
