using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SeriesApp.Data;
using SeriesApp.Models;

namespace SeriesApp.Views
{
    public partial class MainWindow : Window
    {
        private Database _db;
        private string[] _estados = { "Pendiente", "Viendo", "Vista" };

        // Mientras es true no se hace caso a los eventos SelectionChanged,
        // porque al rellenar las listas por codigo se disparan solos
        private bool _cargando = true;

        // Id de la serie que se esta editando (0 si es una nueva)
        private int _serieActualId = 0;

        public MainWindow()
        {
            InitializeComponent();
            _db = new Database();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            cmbEstado.ItemsSource = _estados;
            cmbEstado.SelectedIndex = 0;

            cmbFiltroEstado.ItemsSource = new List<string> { "Todos", "Pendiente", "Viendo", "Vista" };
            cmbFiltroEstado.SelectedIndex = 0;

            CargarPlataformas();
            _cargando = false;
            CargarSeries();
        }

        // ---------- Plataformas ----------

        private void CargarPlataformas(int? seleccionar = null)
        {
            bool estabaCargando = _cargando;
            _cargando = true;

            List<Plataforma> lista = _db.ListarPlataformas();
            lstPlataformas.ItemsSource = lista;
            cmbPlataforma.ItemsSource = lista;
            if (seleccionar != null)
                lstPlataformas.SelectedValue = seleccionar.Value;

            _cargando = estabaCargando;
        }

        private void lstPlataformas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_cargando) return;

            Plataforma p = lstPlataformas.SelectedItem as Plataforma;
            if (p != null)
                txtPlataforma.Text = p.Nombre;

            // aqui se actualiza la segunda lista
            CargarSeries();
        }

        private void btnAddPlataforma_Click(object sender, RoutedEventArgs e)
        {
            string nombre = txtPlataforma.Text.Trim();
            if (nombre == "")
            {
                MessageBox.Show("Escribe el nombre de la plataforma.", "Falta el nombre", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _db.InsertarPlataforma(nombre);
            CargarPlataformas();
            txtPlataforma.Clear();
            MessageBox.Show("Plataforma añadida.", "Añadida", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnUpdPlataforma_Click(object sender, RoutedEventArgs e)
        {
            if (lstPlataformas.SelectedValue == null)
            {
                MessageBox.Show("Primero selecciona la plataforma que quieres cambiar.", "Nada seleccionado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string nombre = txtPlataforma.Text.Trim();
            if (nombre == "")
            {
                MessageBox.Show("El nombre no puede quedar vacío.", "Falta el nombre", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int id = (int)lstPlataformas.SelectedValue;
            _db.ActualizarPlataforma(id, nombre);
            CargarPlataformas(id);
            CargarSeries();
            MessageBox.Show("Plataforma actualizada.", "Actualizada", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnDelPlataforma_Click(object sender, RoutedEventArgs e)
        {
            if (lstPlataformas.SelectedValue == null)
            {
                MessageBox.Show("Primero selecciona la plataforma que quieres borrar.", "Nada seleccionado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int id = (int)lstPlataformas.SelectedValue;

            // si tiene series no la dejo borrar para no dejar series sin plataforma
            int cuantas = _db.ContarSeriesDePlataforma(id);
            if (cuantas > 0)
            {
                MessageBox.Show("Esta plataforma tiene " + cuantas + " serie(s). Borra o cambia esas series antes de eliminarla.",
                                "No se puede borrar", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBoxResult respuesta = MessageBox.Show("¿Seguro que quieres borrar esta plataforma?", "Confirmar",
                                                         MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (respuesta != MessageBoxResult.Yes) return;

            _db.EliminarPlataforma(id);
            txtPlataforma.Clear();
            CargarPlataformas();
            CargarSeries();
            MessageBox.Show("Plataforma eliminada.", "Eliminada", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnVerTodas_Click(object sender, RoutedEventArgs e)
        {
            lstPlataformas.SelectedIndex = -1;
            txtPlataforma.Clear();
            CargarSeries();
        }

        // ---------- Series ----------

        private void CargarSeries(int? seleccionar = null)
        {
            if (_cargando) return;
            _cargando = true;

            // si no hay plataforma seleccionada el id se queda en null y salen todas
            int? plataformaId = null;
            if (lstPlataformas.SelectedValue != null)
                plataformaId = (int)lstPlataformas.SelectedValue;

            string estado = cmbFiltroEstado.SelectedItem as string;
            if (estado == "Todos" || estado == null)
                estado = "";

            List<Serie> series = _db.ListarSeries(plataformaId, txtBuscar.Text.Trim(), estado);
            lstSeries.ItemsSource = series;
            if (seleccionar != null)
                lstSeries.SelectedValue = seleccionar.Value;

            Plataforma p = lstPlataformas.SelectedItem as Plataforma;
            if (p != null)
                lblTituloSeries.Text = "Series de " + p.Nombre;
            else
                lblTituloSeries.Text = "Todas las series";
            lblContador.Text = series.Count + " serie(s)";

            _cargando = false;
        }

        // lo usan tanto el cuadro de busqueda como el combo de estado
        private void Filtro_Changed(object sender, RoutedEventArgs e)
        {
            if (_db == null) return;   // salta una vez al arrancar, antes de crear la base de datos
            CargarSeries();
        }

        private void lstSeries_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_cargando) return;

            Serie s = lstSeries.SelectedItem as Serie;
            if (s == null) return;

            _serieActualId = s.Id;
            lblTituloEdicion.Text = "Editar serie";
            txtNombre.Text = s.Nombre;
            cmbPlataforma.SelectedValue = s.PlataformaId;
            txtAnio.Text = s.Anio.ToString();
            txtTemporadas.Text = s.Temporadas.ToString();
            txtNota.Text = s.Nota.ToString("0.0", CultureInfo.InvariantCulture);
            cmbEstado.SelectedItem = s.Estado;
            txtSinopsis.Text = s.Sinopsis;
        }

        private void btnNueva_Click(object sender, RoutedEventArgs e)
        {
            LimpiarFormulario();
        }

        private void LimpiarFormulario()
        {
            _serieActualId = 0;
            lblTituloEdicion.Text = "Nueva serie";

            _cargando = true;
            lstSeries.SelectedIndex = -1;
            _cargando = false;

            txtNombre.Clear();
            txtAnio.Clear();
            txtTemporadas.Clear();
            txtNota.Clear();
            txtSinopsis.Clear();
            cmbEstado.SelectedIndex = 0;

            // si hay una plataforma elegida a la izquierda la dejo puesta
            cmbPlataforma.SelectedValue = lstPlataformas.SelectedValue;
            txtNombre.Focus();
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            // Validaciones. Si algo está mal se avisa y se sale sin guardar.
            string nombre = txtNombre.Text.Trim();
            if (nombre == "")
            {
                MessageBox.Show("El nombre de la serie es obligatorio.", "Datos incorrectos", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtNombre.Focus();
                return;
            }

            if (cmbPlataforma.SelectedValue == null)
            {
                MessageBox.Show("Elige una plataforma.", "Datos incorrectos", MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbPlataforma.Focus();
                return;
            }

            int anio;
            if (!int.TryParse(txtAnio.Text.Trim(), out anio) || anio < 1900 || anio > 2100)
            {
                MessageBox.Show("El año tiene que ser un número entre 1900 y 2100.", "Datos incorrectos", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtAnio.Focus();
                return;
            }

            int temporadas;
            if (!int.TryParse(txtTemporadas.Text.Trim(), out temporadas) || temporadas < 1)
            {
                MessageBox.Show("Las temporadas tienen que ser un número entero, mínimo 1.", "Datos incorrectos", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTemporadas.Focus();
                return;
            }

            // acepto tanto 8.5 como 8,5
            double nota;
            string notaTexto = txtNota.Text.Trim().Replace(',', '.');
            if (!double.TryParse(notaTexto, NumberStyles.Float, CultureInfo.InvariantCulture, out nota) || nota < 0 || nota > 10)
            {
                MessageBox.Show("La nota tiene que estar entre 0 y 10.", "Datos incorrectos", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtNota.Focus();
                return;
            }

            Serie serie = new Serie();
            serie.Nombre = nombre;
            serie.PlataformaId = (int)cmbPlataforma.SelectedValue;
            serie.Anio = anio;
            serie.Temporadas = temporadas;
            serie.Nota = nota;
            serie.Estado = cmbEstado.SelectedItem as string;
            serie.Sinopsis = txtSinopsis.Text.Trim();

            if (_serieActualId == 0)
            {
                _db.InsertarSerie(serie);
                CargarSeries();
                LimpiarFormulario();
                MessageBox.Show("Serie añadida.", "Añadida", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBoxResult respuesta = MessageBox.Show("¿Guardar los cambios de esta serie?", "Actualizar",
                                                             MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (respuesta != MessageBoxResult.Yes) return;

                serie.Id = _serieActualId;
                _db.ActualizarSerie(serie);
                CargarSeries(serie.Id);
                MessageBox.Show("Serie actualizada.", "Actualizada", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (_serieActualId == 0)
            {
                MessageBox.Show("Selecciona de la lista la serie que quieres borrar.", "Nada seleccionado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult respuesta = MessageBox.Show("¿Borrar la serie \"" + txtNombre.Text + "\"?", "Eliminar",
                                                         MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (respuesta != MessageBoxResult.Yes) return;

            _db.EliminarSerie(_serieActualId);
            CargarSeries();
            LimpiarFormulario();
            MessageBox.Show("Serie eliminada.", "Eliminada", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
