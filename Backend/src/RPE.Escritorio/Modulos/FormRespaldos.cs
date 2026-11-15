using Microsoft.Data.Sqlite;
using RPE.Escritorio.Servicios;

namespace RPE.Escritorio.Modulos;

public sealed class FormRespaldos : Form
{
    private readonly TextBox _txtRutaActual = new();
    private readonly ListBox _lstArchivos = new();
    private readonly Label _lblEstado = new();
    private readonly List<FileInfo> _archivosRespaldo = new();

    public FormRespaldos()
    {
        Text = "Copias de Seguridad / Respaldos de Base de Datos — RPE";
        Width = 720;
        Height = 460;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5F);

        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };

        var lblInfo = new Label
        {
            Text = "Ubicación actual de la Base de Datos:",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 24
        };
        _txtRutaActual.ReadOnly = true;
        _txtRutaActual.Dock = DockStyle.Top;
        _txtRutaActual.Text = BaseDatos.RutaArchivo;

        var pnlAcciones = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 88,
            Padding = new Padding(0, 10, 0, 0)
        };
        var btnCrearBackup = new Button
        {
            Text = "💾 Crear Copia de Seguridad (.bak)",
            Size = new Size(240, 34),
            BackColor = Color.FromArgb(46, 125, 50),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnCrearBackup.Click += async (_, _) => await CrearRespaldoAsync();

        var btnAbrirCarpeta = new Button
        {
            Text = "📁 Abrir Carpeta de Respaldos",
            Size = new Size(210, 34),
            BackColor = Color.FromArgb(240, 244, 248),
            FlatStyle = FlatStyle.Flat
        };
        btnAbrirCarpeta.Click += (_, _) =>
        {
            var dir = Path.Combine(BaseDatos.RutaDirectorio, "Respaldos");
            Directory.CreateDirectory(dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = dir,
                UseShellExecute = true
            });
        };

        pnlAcciones.Controls.Add(btnCrearBackup);
        pnlAcciones.Controls.Add(btnAbrirCarpeta);

        var btnRestaurar = new Button
        {
            Text = "♻️ Restaurar Copia Seleccionada",
            Size = new Size(230, 34),
            BackColor = Color.FromArgb(21, 101, 192),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnRestaurar.Click += async (_, _) => await RestaurarSeleccionAsync();
        pnlAcciones.Controls.Add(btnRestaurar);

        var lblHistorial = new Label
        {
            Text = "Historial de Respaldos Realizados en este equipo:",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 30
        };

        _lstArchivos.Dock = DockStyle.Fill;
        _lstArchivos.DoubleClick += async (_, _) => await RestaurarSeleccionAsync();

        _lblEstado.ForeColor = Color.DarkGreen;
        _lblEstado.Dock = DockStyle.Bottom;
        _lblEstado.Height = 25;

        panel.Controls.Add(_lstArchivos);
        panel.Controls.Add(lblHistorial);
        panel.Controls.Add(pnlAcciones);
        panel.Controls.Add(_txtRutaActual);
        panel.Controls.Add(lblInfo);
        panel.Controls.Add(_lblEstado);

        Controls.Add(panel);

        Shown += (_, _) => CargarHistorial();
    }

    private void CargarHistorial()
    {
        _lstArchivos.Items.Clear();
        _archivosRespaldo.Clear();
        var dir = Path.Combine(BaseDatos.RutaDirectorio, "Respaldos");
        if (Directory.Exists(dir))
        {
            var files = new DirectoryInfo(dir).GetFiles("*.bak").OrderByDescending(f => f.CreationTime);
            foreach (var f in files)
            {
                _archivosRespaldo.Add(f);
                var tamanoKb = f.Length / 1024.0;
                _lstArchivos.Items.Add($"{f.Name}  ({f.CreationTime:dd/MM/yyyy HH:mm:ss}) — {tamanoKb:N1} KB");
            }
        }
    }

    private async Task CrearRespaldoAsync()
    {
        try
        {
            _lblEstado.Text = "Creando copia de seguridad...";
            var origen = BaseDatos.RutaArchivo;
            if (!File.Exists(origen))
            {
                MessageBox.Show("No se encontró el archivo de base de datos origen.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var dir = Path.Combine(BaseDatos.RutaDirectorio, "Respaldos");
            Directory.CreateDirectory(dir);

            var destino = Path.Combine(dir, $"RPE_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.bak");
            File.Copy(origen, destino, true);

            await Auditor.RegistrarAsync("Respaldos", "Configuración", "BaseDatos", null, $"Generó respaldo de base de datos en '{Path.GetFileName(destino)}'.");

            _lblEstado.Text = $"✅ ¡Respaldo creado con éxito!: {Path.GetFileName(destino)}";
            CargarHistorial();
            MessageBox.Show($"Copia de seguridad generada con éxito:\n\n{destino}", "Respaldo Completo", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al crear respaldo: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task RestaurarSeleccionAsync()
    {
        try
        {
            var indice = _lstArchivos.SelectedIndex;
            if (indice < 0 || indice >= _archivosRespaldo.Count)
            {
                MessageBox.Show("Seleccione primero una copia de seguridad de la lista (o haga doble clic sobre ella).",
                    "Sin selección", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var respaldo = _archivosRespaldo[indice];
            respaldo.Refresh();
            if (!respaldo.Exists)
            {
                MessageBox.Show("El archivo de respaldo ya no existe. Se actualizará la lista.",
                    "No encontrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                CargarHistorial();
                return;
            }

            var confirmar = MessageBox.Show(
                $"Se reemplazará la base de datos actual con:\n\n{respaldo.Name}\n\n" +
                "• Se creará automáticamente una copia de seguridad de sus datos actuales.\n" +
                "• La aplicación se reiniciará para cargar la copia seleccionada.\n\n" +
                "¿Desea continuar?",
                "Confirmar restauración", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmar != DialogResult.Yes)
            {
                return;
            }

            _lblEstado.Text = "Validando copia de seguridad...";
            if (!EsRespaldoValido(respaldo.FullName, out var errorValidacion))
            {
                MessageBox.Show($"La copia seleccionada no es válida y no se restauró:\n\n{errorValidacion}",
                    "Respaldo inválido", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _lblEstado.Text = string.Empty;
                return;
            }

            var origen = BaseDatos.RutaArchivo;
            var dir = Path.Combine(BaseDatos.RutaDirectorio, "Respaldos");
            Directory.CreateDirectory(dir);

            // Respaldo de seguridad de los datos actuales antes de reemplazar.
            if (File.Exists(origen))
            {
                var preRestauracion = Path.Combine(dir, $"RPE_Backup_PRE_RESTAURACION_{DateTime.Now:yyyyMMdd_HHmmss}.bak");
                File.Copy(origen, preRestauracion, true);
            }

            // Libera las conexiones SQLite abiertas para poder reemplazar el archivo.
            SqliteConnection.ClearAllPools();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            _lblEstado.Text = "Restaurando copia de seguridad...";
            var destino = BaseDatos.RutaArchivo;
            var copiado = false;
            Exception? ultimoError = null;
            for (var intento = 0; intento < 3 && !copiado; intento++)
            {
                try
                {
                    if (intento > 0)
                    {
                        await Task.Delay(400);
                    }

                    File.Copy(respaldo.FullName, destino, true);
                    copiado = true;
                }
                catch (Exception ex)
                {
                    ultimoError = ex;
                }
            }

            if (!copiado)
            {
                MessageBox.Show($"No se pudo restaurar la copia (el archivo está en uso):\n\n{ultimoError?.Message}",
                    "Error al restaurar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _lblEstado.Text = string.Empty;
                return;
            }

            // Limpia archivos temporales del diario para arrancar sobre la copia restaurada.
            foreach (var extension in new[] { "-shm", "-wal", "-journal" })
            {
                try
                {
                    var temporal = destino + extension;
                    if (File.Exists(temporal))
                    {
                        File.Delete(temporal);
                    }
                }
                catch
                {
                    // No crítico: SQLite los reconstruye al iniciar.
                }
            }

            try
            {
                await Auditor.RegistrarAsync("Restaurar", "Configuración", "BaseDatos", null,
                    $"Restauró la base de datos desde el respaldo '{respaldo.Name}'.");
            }
            catch
            {
                // La restauración ya se aplicó; no se revierte por un fallo de auditoría.
            }

            CargarHistorial();
            MessageBox.Show($"Base de datos restaurada desde:\n\n{respaldo.Name}\n\nLa aplicación se reiniciará ahora.",
                "Restauración completa", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Application.Restart();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al restaurar respaldo: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _lblEstado.Text = string.Empty;
        }
    }

    /// <summary>Verifica que el archivo sea una base de datos RPE válida antes de restaurar.</summary>
    private static bool EsRespaldoValido(string ruta, out string error)
    {
        error = string.Empty;
        try
        {
            using var conexion = new SqliteConnection($"Data Source={ruta};Mode=ReadOnly");
            conexion.Open();
            using var comando = conexion.CreateCommand();
            comando.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";
            var tablas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    tablas.Add(lector.GetString(0));
                }
            }

            foreach (var requerida in new[] { "Usuarios", "Roles", "Productos", "Ventas", "Empleados", "Empresa" })
            {
                if (!tablas.Contains(requerida))
                {
                    error = $"Falta la tabla '{requerida}'. No parece una base de datos RPE.";
                    return false;
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
