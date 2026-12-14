using MauiTestOrionDB.Data;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class MenuPage : ContentPage
{
    private readonly ResumenRepositorio _resumen = ServiceLocator.Get<ResumenRepositorio>();

    public MenuPage()
    {
        InitializeComponent();
        RutaLabel.Text = "Archivo: " + ServiceLocator.Get<Database>().Path;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Ui.IntentarAsync(this, async () =>
        {
            var (categorias, productos, clientes, proveedores) = await _resumen.ContarAsync();
            CategoriasCount.Text = categorias.ToString();
            ProductosCount.Text = productos.ToString();
            ClientesCount.Text = clientes.ToString();
            ProveedoresCount.Text = proveedores.ToString();
        });
    }

    private async void OnTile(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is string ruta)
        {
            await Shell.Current.GoToAsync("//" + ruta);
        }
    }
}
