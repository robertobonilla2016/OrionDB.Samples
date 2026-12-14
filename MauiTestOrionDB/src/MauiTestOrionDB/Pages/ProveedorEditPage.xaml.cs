using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class ProveedorEditPage : ContentPage
{
    private readonly ProveedoresRepositorio _repo = ServiceLocator.Get<ProveedoresRepositorio>();
    private readonly Proveedor _item;

    public ProveedorEditPage(Proveedor item)
    {
        InitializeComponent();
        _item = item;
        Title = item.Id == 0 ? "Nuevo proveedor" : "Editar proveedor";
        EliminarButton.IsVisible = item.Id != 0;
        NombreEntry.Text = item.Nombre;
        ContactoEntry.Text = item.Contacto;
        TelefonoEntry.Text = item.Telefono;
        EmailEntry.Text = item.Email;
        ActivoSwitch.IsToggled = item.Activo;
    }

    private async void OnGuardar(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            await Ui.AvisoAsync(this, "El nombre es obligatorio.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(EmailEntry.Text) && !EmailEntry.Text.Contains('@'))
        {
            await Ui.AvisoAsync(this, "El correo no es válido.");
            return;
        }

        var editado = new Proveedor
        {
            Id = _item.Id,
            Nombre = NombreEntry.Text,
            Contacto = ContactoEntry.Text,
            Telefono = TelefonoEntry.Text,
            Email = EmailEntry.Text,
            Activo = ActivoSwitch.IsToggled,
        };
        if (await Ui.IntentarAsync(this, () => _repo.GuardarAsync(editado)))
        {
            await Navigation.PopAsync();
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (await Ui.ConfirmarAsync(this, $"¿Eliminar el proveedor «{_item.Nombre}»? Sus productos quedarán sin proveedor.")
            && await Ui.IntentarAsync(this, () => _repo.EliminarAsync(_item.Id)))
        {
            await Navigation.PopAsync();
        }
    }
}
