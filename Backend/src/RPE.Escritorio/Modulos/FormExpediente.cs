using Microsoft.EntityFrameworkCore;
using RPE.Escritorio.Servicios;
using RPE.Web.Modelos.Entidades;
using RPE.Web.Modelos.Enumerados;

namespace RPE.Escritorio.Modulos;

public sealed class FormExpediente : Form
{
    private readonly int _empleadoId;
    private readonly Label _lblInfoEmpleado = new();
    private readonly DataGridView _gridSalarios = new();
    private readonly DataGridView _gridPuestos = new();
    private readonly DataGridView _gridVacaciones = new();
    private readonly DataGridView _gridPermisos = new();
    private readonly DataGridView _gridDocumentos = new();

    public FormExpediente(int empleadoId)
    {
        _empleadoId = empleadoId;
        Text = "Expediente Digital del Empleado — RPE";
        Width = 960;
        Height = 600;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5F);

        var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 65, Padding = new Padding(12), BackColor = Color.FromArgb(240, 244, 248) };
        _lblInfoEmpleado.Dock = DockStyle.Fill;
        _lblInfoEmpleado.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        _lblInfoEmpleado.ForeColor = Color.FromArgb(33, 33, 33);
        pnlHeader.Controls.Add(_lblInfoEmpleado);
        Controls.Add(pnlHeader);

        var tabs = new TabControl { Dock = DockStyle.Fill };

        // Tab 1: Historial Salarial
        var tabSalarios = new TabPage("💰 Historial Salarial");
        ConfigurarGrid(_gridSalarios);
        _gridSalarios.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", Width = 90 });
        _gridSalarios.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Salario Anterior", DataPropertyName = "Anterior", Width = 110, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridSalarios.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Salario Nuevo", DataPropertyName = "Nuevo", Width = 110, DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight } });
        _gridSalarios.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Motivo", DataPropertyName = "Motivo", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _gridSalarios.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Registrado Por", DataPropertyName = "Usuario", Width = 120 });
        tabSalarios.Controls.Add(_gridSalarios);
        tabs.TabPages.Add(tabSalarios);

        // Tab 2: Historial Laboral / Puestos
        var tabPuestos = new TabPage("💼 Historial de Puestos");
        ConfigurarGrid(_gridPuestos);
        _gridPuestos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", Width = 90 });
        _gridPuestos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Depto. Anterior", DataPropertyName = "DeptoAnt", Width = 140 });
        _gridPuestos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Puesto Anterior", DataPropertyName = "PuestoAnt", Width = 140 });
        _gridPuestos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Depto. Nuevo", DataPropertyName = "DeptoNuevo", Width = 140 });
        _gridPuestos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Puesto Nuevo", DataPropertyName = "PuestoNuevo", Width = 140 });
        _gridPuestos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Motivo", DataPropertyName = "Motivo", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        tabPuestos.Controls.Add(_gridPuestos);
        tabs.TabPages.Add(tabPuestos);

        // Tab 3: Vacaciones
        var tabVacaciones = new TabPage("🏖️ Vacaciones");
        ConfigurarGrid(_gridVacaciones);
        _gridVacaciones.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha Solicitud", DataPropertyName = "Fecha", Width = 110 });
        _gridVacaciones.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha Inicio", DataPropertyName = "Inicio", Width = 100 });
        _gridVacaciones.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha Fin", DataPropertyName = "Fin", Width = 100 });
        _gridVacaciones.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Días", DataPropertyName = "Dias", Width = 60, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        _gridVacaciones.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", Width = 90 });
        _gridVacaciones.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Observaciones", DataPropertyName = "Obs", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        tabVacaciones.Controls.Add(_gridVacaciones);
        tabs.TabPages.Add(tabVacaciones);

        // Tab 4: Permisos y Ausencias
        var tabPermisos = new TabPage("📋 Permisos y Ausencias");
        ConfigurarGrid(_gridPermisos);
        _gridPermisos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", Width = 110 });
        _gridPermisos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "Tipo", Width = 110 });
        _gridPermisos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Estado", Width = 90 });
        _gridPermisos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Motivo", DataPropertyName = "Motivo", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        tabPermisos.Controls.Add(_gridPermisos);
        tabs.TabPages.Add(tabPermisos);

        // Tab 5: Documentos y Expediente
        var tabDocs = new TabPage("📁 Documentos y Archivos");
        var toolDocs = new ToolStrip();
        var btnSubirDoc = new ToolStripButton("➕ Adjuntar Documento al Expediente");
        btnSubirDoc.Click += async (_, _) => await AdjuntarDocumentoAsync();
        toolDocs.Items.Add(btnSubirDoc);
        toolDocs.Dock = DockStyle.Top;

        ConfigurarGrid(_gridDocumentos);
        _gridDocumentos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Fecha", DataPropertyName = "Fecha", Width = 90 });
        _gridDocumentos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tipo", DataPropertyName = "Tipo", Width = 110 });
        _gridDocumentos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nombre del Documento", DataPropertyName = "Nombre", Width = 180 });
        _gridDocumentos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Archivo / Referencia", DataPropertyName = "Archivo", Width = 200 });
        _gridDocumentos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Observaciones", DataPropertyName = "Obs", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        _gridDocumentos.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Registrado Por", DataPropertyName = "Usuario", Width = 110 });

        tabDocs.Controls.Add(_gridDocumentos);
        tabDocs.Controls.Add(toolDocs);
        tabs.TabPages.Add(tabDocs);

        Controls.Add(tabs);

        Shown += async (_, _) => await CargarExpedienteAsync();
    }

    private static void ConfigurarGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoGenerateColumns = false;
        grid.BackgroundColor = Color.White;
    }

    private async Task CargarExpedienteAsync()
    {
        try
        {
            using var db = BaseDatos.Crear();
            var emp = await db.Empleados
                .Include(e => e.Departamento)
                .Include(e => e.Puesto)
                .FirstOrDefaultAsync(e => e.Id == _empleadoId);

            if (emp == null) return;

            _lblInfoEmpleado.Text = $"EXPEDIENTE: {emp.Codigo} — {emp.Nombres} {emp.Apellidos}\nDUI: {emp.Dui} | Depto: {emp.Departamento?.Nombre} | Puesto: {emp.Puesto?.Nombre} | Salario Base: ${emp.SalarioBase:N2} | Estado: {emp.Estado}";

            // 1. Salarios
            var salarios = await db.CambiosSalariales
                .Include(s => s.Usuario)
                .Where(s => s.EmpleadoId == _empleadoId)
                .OrderByDescending(s => s.Fecha)
                .Select(s => new
                {
                    Fecha = s.Fecha.ToString("dd/MM/yyyy"),
                    Anterior = s.SalarioAnterior,
                    Nuevo = s.SalarioNuevo,
                    Motivo = s.Motivo,
                    Usuario = s.Usuario != null ? s.Usuario.NombreUsuario : ""
                })
                .ToListAsync();
            _gridSalarios.DataSource = salarios;

            // 2. Puestos
            var puestos = await db.CambiosPuesto
                .Include(p => p.DepartamentoAnterior)
                .Include(p => p.DepartamentoNuevo)
                .Include(p => p.PuestoAnterior)
                .Include(p => p.PuestoNuevo)
                .Where(p => p.EmpleadoId == _empleadoId)
                .OrderByDescending(p => p.Fecha)
                .Select(p => new
                {
                    Fecha = p.Fecha.ToString("dd/MM/yyyy"),
                    DeptoAnt = p.DepartamentoAnterior != null ? p.DepartamentoAnterior.Nombre : "-",
                    PuestoAnt = p.PuestoAnterior != null ? p.PuestoAnterior.Nombre : "-",
                    DeptoNuevo = p.DepartamentoNuevo != null ? p.DepartamentoNuevo.Nombre : "-",
                    PuestoNuevo = p.PuestoNuevo != null ? p.PuestoNuevo.Nombre : "-",
                    Motivo = p.Motivo
                })
                .ToListAsync();
            _gridPuestos.DataSource = puestos;

            // 3. Vacaciones
            var vacaciones = await db.SolicitudesVacaciones
                .Where(v => v.EmpleadoId == _empleadoId)
                .OrderByDescending(v => v.FechaCreacion)
                .Select(v => new
                {
                    Fecha = v.FechaCreacion.ToString("dd/MM/yyyy"),
                    Inicio = v.FechaInicio.ToString("dd/MM/yyyy"),
                    Fin = v.FechaFin.ToString("dd/MM/yyyy"),
                    Dias = v.DiasSolicitados,
                    Estado = v.Estado.ToString(),
                    Obs = v.Observaciones
                })
                .ToListAsync();
            _gridVacaciones.DataSource = vacaciones;

            // 4. Permisos
            var permisos = await db.PermisosEmpleados
                .Where(p => p.EmpleadoId == _empleadoId)
                .OrderByDescending(p => p.Fecha)
                .Select(p => new
                {
                    Fecha = p.Fecha.ToString("dd/MM/yyyy"),
                    Tipo = p.Tipo.ToString(),
                    Estado = p.Estado.ToString(),
                    Motivo = p.Motivo
                })
                .ToListAsync();
            _gridPermisos.DataSource = permisos;

            // 5. Documentos
            var docs = await db.ExpedienteEmpleados
                .Include(d => d.UsuarioRegistra)
                .Where(d => d.EmpleadoId == _empleadoId)
                .OrderByDescending(d => d.FechaRegistro)
                .Select(d => new
                {
                    Fecha = d.FechaRegistro.ToString("dd/MM/yyyy"),
                    Tipo = d.Tipo.ToString(),
                    Nombre = d.Nombre,
                    Archivo = d.Archivo,
                    Obs = d.Observaciones,
                    Usuario = d.UsuarioRegistra != null ? d.UsuarioRegistra.NombreUsuario : ""
                })
                .ToListAsync();
            _gridDocumentos.DataSource = docs;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar expediente: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task AdjuntarDocumentoAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Seleccionar archivo para adjuntar al expediente",
            Filter = "Todos los archivos (*.*)|*.*|Documentos PDF (*.pdf)|*.pdf|Imágenes (*.jpg;*.png)|*.jpg;*.png"
        };

        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            var nombreDoc = Path.GetFileNameWithoutExtension(ofd.FileName);

            using var db = BaseDatos.Crear();
            var doc = new ExpedienteEmpleado
            {
                EmpleadoId = _empleadoId,
                Nombre = nombreDoc,
                Archivo = ofd.FileName,
                Tipo = TipoExpediente.Documento,
                Observaciones = $"Archivo adjunto: {Path.GetFileName(ofd.FileName)}",
                UsuarioRegistraId = Sesion.UsuarioId,
                FechaRegistro = DateTime.Now
            };

            db.ExpedienteEmpleados.Add(doc);
            await db.SaveChangesAsync();
            await Auditor.RegistrarAsync("RRHH", "Expediente", "ExpedienteEmpleado", doc.Id, $"Adjuntó documento '{doc.Nombre}' al expediente del empleado #{_empleadoId}.");

            await CargarExpedienteAsync();
            MessageBox.Show("Documento registrado en el expediente exitosamente.", "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
