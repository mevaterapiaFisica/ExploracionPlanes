using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ExploracionPlanes
{
    public partial class FormConfiguracion : DialogoWpf
    {
        // (nombre del setting, etiqueta, subcarpeta por defecto). La caja muestra la ruta vigente; al guardar,
        // si coincide con la que resulta por defecto (<Path>\<subcarpeta>) se guarda vacío para que siga a la ruta base.
        private static readonly string[][] rutasEspecificas =
        {
            new[] { "PathPlantillas", "Plantillas:", "Plantillas_" },
            new[] { "PathExportados", "Exportados:", "Exportados" },
            new[] { "PathReportes", "Reportes:", "Reportes" },
            new[] { "PathPlanExplorer", "PlanExplorer (config y logo):", "PlanExplorer" },
            new[] { "PathParesEstructuras", "Pares de estructuras:", "paresEstructuras" },
            new[] { "PathPrescripciones", "Prescripciones:", "prescripciones" },
            new[] { "PathDuplicados", "Estructuras duplicadas:", "duplicadosEstructura" },
            new[] { "PathPlantillaSeleccionada", "Plantilla seleccionada:", "plantillaSeleccionada" },
        };

        private const string LogPorDefecto = "log.txt";
        private readonly Dictionary<string, TextBox> cajas = new Dictionary<string, TextBox>();

        public FormConfiguracion()
        {
            InitializeComponent();
            TB_Ruta.Text = Properties.Settings.Default.Path;
            TB_VolumenDM.Text = Properties.Settings.Default.VolDosisMax.ToString();
            foreach (string[] ruta in rutasEspecificas)
            {
                string vigente = Configuracion.resolver((string)Properties.Settings.Default[ruta[0]], Properties.Settings.Default.Path, ruta[2]);
                agregarFilaRuta(ruta[0], ruta[1], vigente.TrimEnd('\\', '/'));
            }
            agregarFilaRuta("PathLog", "Archivo de log:", Configuracion.pathLog(), true);
        }

        private void agregarFilaRuta(string setting, string etiqueta, string valor, bool esArchivo = false)
        {
            var fila = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
            fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var texto = new TextBlock { Text = etiqueta, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            var caja = new TextBox { Text = valor, Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(4), VerticalContentAlignment = VerticalAlignment.Center };
            var boton = new Button { Content = "Seleccionar", Style = (Style)FindResource("BotonSecundario") };
            boton.Click += (s, e) => seleccionar(caja, esArchivo);
            Grid.SetColumn(caja, 1);
            Grid.SetColumn(boton, 2);
            fila.Children.Add(texto);
            fila.Children.Add(caja);
            fila.Children.Add(boton);
            SP_Rutas.Children.Add(fila);
            cajas[setting] = caja;
        }

        // Carpeta más cercana que exista (sube por los padres); vacío si no hay ninguna.
        // FolderBrowserDialog arranca en el Escritorio si SelectedPath no existe.
        private static string carpetaExistente(string ruta)
        {
            try
            {
                string actual = Path.GetFullPath(ruta.Trim());
                while (!string.IsNullOrEmpty(actual) && !Directory.Exists(actual))
                {
                    actual = Path.GetDirectoryName(actual);
                }
                return actual ?? "";
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static void seleccionar(TextBox caja, bool esArchivo)
        {
            if (esArchivo)
            {
                string directorio = carpetaExistente(Path.GetDirectoryName(Path.GetFullPath(caja.Text.Trim())) ?? "");
                var sfd = new System.Windows.Forms.SaveFileDialog
                {
                    FileName = Path.GetFileName(caja.Text.Trim()),
                    InitialDirectory = directorio,
                    OverwritePrompt = false,
                    CheckFileExists = false
                };
                if (sfd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    caja.Text = sfd.FileName;
                }
                return;
            }
            var fbd = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = carpetaExistente(caja.Text) };
            if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                caja.Text = fbd.SelectedPath;
            }
        }

        private void BT_Guardar_Click(object sender, RoutedEventArgs e)
        {
            string baseRuta = TB_Ruta.Text.Trim();
            Properties.Settings.Default.Path = baseRuta;
            Properties.Settings.Default.VolDosisMax = Convert.ToDouble(TB_VolumenDM.Text);
            foreach (string[] ruta in rutasEspecificas)
            {
                string texto = cajas[ruta[0]].Text.Trim();
                bool esLoDeFabrica = string.IsNullOrEmpty(texto)
                    || Configuracion.resolver(texto, baseRuta, ruta[2]) == Configuracion.resolver("", baseRuta, ruta[2]);
                Properties.Settings.Default[ruta[0]] = esLoDeFabrica ? "" : texto;
            }
            string log = cajas["PathLog"].Text.Trim();
            Properties.Settings.Default.PathLog = log == LogPorDefecto ? "" : log;
            try
            {
                Properties.Settings.Default.Guardar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo guardar la configuración: " + ex.Message);
                return;
            }
            Close();
        }

        private void BT_Cancelar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BT_SeleccionarRuta_Click(object sender, RoutedEventArgs e)
        {
            seleccionar(TB_Ruta, false);
        }
    }
}
