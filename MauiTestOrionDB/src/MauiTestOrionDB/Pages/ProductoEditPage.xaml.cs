using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class ProductoEditPage : ContentPage
{
    private static readonly Proveedor SinProveedor = new() { Id = 0, Nombre = "(sin proveedor)" };

    private readonly ProductosRepositorio _repo = ServiceLocator.Get<ProductosRepositorio>();
    private readonly Producto _item;
    private bool _cargado;

    public ProductoEditPage(Producto item)
    {
        InitializeComponent();
        _item = item;
        Title = item.Id == 0 ? "Nuevo producto" : "Editar producto";
        EliminarButton.IsVisible = item.Id != 0;
        CodigoEntry.Text = item.Codigo;
        NombreEntry.Text = item.Nombre;
        PrecioEntry.Text = Ui.Texto(item.Precio);
        ExistenciaEntry.Text = item.Existencia.ToString();
        ActivoSwitch.IsToggled = item.Activo;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_cargado)
        {
            return;
        }

        _cargado = true;

        // Las listas de los Picker salen de las otras dos tablas (llaves foráneas).
        await Ui.IntentarAsync(this, async () =>
        {
            var categorias = await ServiceLocator.Get<CategoriasRepositorio>().ListarAsync();
            var proveedores = await ServiceLocator.Get<ProveedoresRepositorio>().ListarAsync();
            proveedores.Insert(0, SinProveedor);

            CategoriaPicker.ItemsSource = categorias;
            CategoriaPicker.SelectedItem = categorias.FirstOrDefault(c => c.Id == _item.CategoriaId);
            ProveedorPicker.ItemsSource = proveedores;
            ProveedorPicker.SelectedItem = proveedores.FirstOrDefault(p => p.Id == (_item.ProveedorId ?? 0));
        });
    }

    private async void OnGuardar(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CodigoEntry.Text) || string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            await Ui.AvisoAsync(this, "El código y el nombre son obligatorios.");
            return;
        }

        if (CategoriaPicker.SelectedItem is not Categoria categoria)
        {
            await Ui.AvisoAsync(this, "Elige una categoría. Si no hay ninguna, créala primero en Categorías.");
            return;
        }

        if (!Ui.TryDecimal(PrecioEntry.Text, out var precio) || precio < 0)
        {
            await Ui.AvisoAsync(this, "El precio debe ser un número mayor o igual a 0.");
            return;
        }

        if (!long.TryParse(ExistenciaEntry.Text?.Trim(), out var existencia) || existencia < 0)
        {
            await Ui.AvisoAsync(this, "La existencia debe ser un número entero mayor o igual a 0.");
            return;
        }

        var proveedor = ProveedorPicker.SelectedItem as Proveedor;
        var editado = new Producto
        {
            Id = _item.Id,
            Codigo = CodigoEntry.Text,
            Nombre = NombreEntry.Text,
            CategoriaId = categoria.Id,
            ProveedorId = proveedor is null || proveedor.Id == 0 ? null : proveedor.Id,
            Precio = decimal.Round(precio, 2),
            Existencia = existencia,
            Activo = ActivoSwitch.IsToggled,
        };
        if (await Ui.IntentarAsync(this, () => _repo.GuardarAsync(editado)))
        {
            await Navigation.PopAsync();
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (await Ui.ConfirmarAsync(this, $"¿Eliminar el producto «{_item.Nombre}»?")
            && await Ui.IntentarAsync(this, () => _repo.EliminarAsync(_item.Id)))
        {
            await Navigation.PopAsync();
        }
    }
}
