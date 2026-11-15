namespace PosSystem.App.Data;

/// <summary>
/// Bus simple de eventos para notificar a los formularios cuando los datos
/// subyacentes (clientes, productos, facturas) cambian desde otra parte de la UI.
/// Sin esto, los ComboBox cargados en una vista se quedan desactualizados
/// despues de agregar/editar/eliminar desde otra vista.
/// </summary>
public static class DataChangedBus
{
    public static event EventHandler? CustomersChanged;
    public static event EventHandler? ProductsChanged;
    public static event EventHandler? InvoicesChanged;

    public static void RaiseCustomersChanged() => CustomersChanged?.Invoke(null, EventArgs.Empty);
    public static void RaiseProductsChanged() => ProductsChanged?.Invoke(null, EventArgs.Empty);
    public static void RaiseInvoicesChanged() => InvoicesChanged?.Invoke(null, EventArgs.Empty);

    // Permite desuscribirse limpiamente cuando un formulario se cierra.
    public static void UnsubscribeAll()
    {
        CustomersChanged = null;
        ProductsChanged = null;
        InvoicesChanged = null;
    }
}
