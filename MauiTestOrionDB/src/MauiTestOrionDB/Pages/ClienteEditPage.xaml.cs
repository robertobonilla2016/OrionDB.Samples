using MauiTestOrionDB.Data;
using MauiTestOrionDB.Models;
using MauiTestOrionDB.Services;

namespace MauiTestOrionDB.Pages;

public partial class ClienteEditPage : ContentPage
{
    private readonly ClientesRepositorio _repo = ServiceLocator.Get<ClientesRepositorio>();
    private readonly Cliente _item;

    public ClienteEditPage(Cliente item)
    {
        InitializeComponent();
        _item = item;
        Title = item.Id == 0 ? "Nuevo cliente" : "Editar cliente";
        EliminarButton.IsVisible = item.Id != 0;
        NombreEntry.Text = item.Nombre;
        DocumentoEntry.Text = item.Documento;
        TelefonoEntry.Text = item.Telefono;
        EmailEntry.Text = item.Email;
        DireccionEditor.Text = item.Direccion;
        LimiteEntry.Text = Ui.Texto(item.LimiteCredito);
        FechaLabel.Text = item.Id == 0 ? string.Empty : $"Registrado el {item.FechaRegistro.ToLocalTime():dd/MM/yyyy HH:mm}";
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

        if (!Ui.TryDecimal(LimiteEntry.Text, out var limite) || limite < 0)
        {
            await Ui.AvisoAsync(this, "El límite de crédito debe ser un número mayor o igual a 0.");
            return;
        }

        var editado = new Cliente
        {
            Id = _item.Id,
            Nombre = NombreEntry.Text,
            Documento = DocumentoEntry.Text,
            Telefono = TelefonoEntry.Text,
            Email = EmailEntry.Text,
            Direccion = DireccionEditor.Text,
            LimiteCredito = decimal.Round(limite, 2),
            FechaRegistro = _item.Id == 0 ? DateTime.UtcNow : _item.FechaRegistro,
        };
        if (await Ui.IntentarAsync(this, () => _repo.GuardarAsync(editado)))
        {
            await Navigation.PopAsync();
        }
    }

    private async void OnEliminar(object? sender, EventArgs e)
    {
        if (await Ui.ConfirmarAsync(this, $"¿Eliminar el cliente «{_item.Nombre}»?")
            && await Ui.IntentarAsync(this, () => _repo.EliminarAsync(_item.Id)))
        {
            await Navigation.PopAsync();
        }
    }
}
