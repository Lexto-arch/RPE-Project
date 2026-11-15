namespace RPE.Escritorio.Modulos;

public sealed class ElementoCombo
{
    public int Id { get; }
    public string Descripcion { get; }

    public ElementoCombo(int id, string descripcion)
    {
        Id = id;
        Descripcion = descripcion;
    }

    public override string ToString() => Descripcion;
}