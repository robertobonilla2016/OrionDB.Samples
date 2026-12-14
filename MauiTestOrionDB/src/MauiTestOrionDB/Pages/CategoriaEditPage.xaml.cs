using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class CategoriaEditPage : ContentPage
{
    private readonly CategoriasRepositorio _repo = ServiceLocator.Get<CategoriasRepositorio>();
    private readonly Categoria _item;

    public CategoriaEditPage(Categoria item)
    {
        InitializeComponent();
        _item = item;
        Title = item.Id == 0 ? "Nueva categoría" : "Editar categoría";
        EliminarButton.IsVisible = item.Id != 0;
        NombreEntry.Text = item.Nombre;
        DescripcionEditor.Text = item.Descripcion;
    }

    private async void OnGuardar(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            await Ui.AvisoAsync(this, "El nombre es obligatorio.");
            return;
        }

        var editado = new Categoria { Id = _item.Id, Nombre = NombreEntry.Text, Descripcion = DescripcionEditor.Text };
        if (await Ui.IntentarAsync(this, () => _repo.GuardarAsync(editado)))
        {
            await Navigation.PopAsync();
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (await Ui.ConfirmarAsync(this, $"¿Eliminar la categoría «{_item.Nombre}»?")
            && await Ui.IntentarAsync(this, () => _repo.EliminarAsync(_item.Id)))
        {
            await Navigation.PopAsync();
        }
    }
}
