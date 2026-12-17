using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using MigraDoc.Rendering.Forms;


namespace ExploracionPlanes
{
    public static class Reporte
    {
        public static string pathDestino => Configuracion.pathReportes();

        public static void exportarAPdf(string apellidoPaciente, string nombrePaciente, string IDPaciente, string nombrePlan, string nombrePlantilla, Document report)
        {
            string paciente = "";
            string plan = "";
            if (apellidoPaciente != "" || nombrePaciente != "")
            {
                paciente = IDPaciente + "_" + apellidoPaciente + ", " + nombrePaciente + "_";
            }
            if (nombrePlan != "")
            {
                plan = nombrePlan + "_";
            }

            string nombre = paciente + plan + nombrePlantilla;
            string path;
            try
            {
                if (!Directory.Exists(pathDestino))
                {
                    Directory.CreateDirectory(pathDestino);
                }
                path = IO.GetUniqueFilename(pathDestino, nombre, "pdf");
                PdfDocumentRenderer pdfRenderer = new PdfDocumentRenderer();
                pdfRenderer.Document = report;
                pdfRenderer.RenderDocument();
                pdfRenderer.PdfDocument.Save(path);
            }
            catch (Exception exp)
            {
                MessageBox.Show("No se pudo guardar el reporte en " + pathDestino + ":\n" + exp.Message);
                return;
            }
            MessageBox.Show("Se ha guardado el reporte con el nombre: " + Path.GetFileName(path));
        }

        

        public static Document crearReporte(string apellidoPaciente, string nombrePaciente, string IDPaciente, string equipo, string nombrePlantilla, string notaPlantilla, string realizadoPor, string plan, string presc, DataGridView DGV)
        {
            var doc = new Document();
            Estilos.definirEstilos(doc);
            doc.Add(crearSeccion(apellidoPaciente, nombrePaciente, IDPaciente, equipo, nombrePlantilla, notaPlantilla, realizadoPor, plan, presc, DGV));
            return doc;
        }

        private static Section crearSeccion(string apellidoPaciente, string nombrePaciente, string IDPaciente, string equipo, string nombrePlantilla, string notaPlantilla, string realizadoPor, string plan, string presc, DataGridView DGV)
        {
            Section seccion = new Section();
            Estilos.formatearSeccion(seccion);
            cargarEncabezado(seccion, apellidoPaciente, nombrePaciente, equipo, IDPaciente, nombrePlantilla, realizadoPor, plan, presc);
            seccion.Add(convertirDGVaTabla(DGV));
            seccion.AddParagraph("", "Texto");
            if (!string.IsNullOrEmpty(notaPlantilla))
            {
                string[] notaPlantillaArray = Regex.Split(notaPlantilla, "\r\n");
                foreach (string lineaNota in notaPlantillaArray)
                {
                    seccion.AddParagraph(lineaNota, "Texto Parrafo");
                }
            }
            return seccion;
        }

        private static void cargarEncabezado(Section seccion, string apellidoPaciente, string nombrePaciente, string equipo, string IDPaciente, string nombrePlantilla, string realizadoPor, string plan, string presc)
        {
            seccion.AddParagraph("Analisis de restricciones en plan de tratamiento", "Titulo");
            string paciente = "";
            string fecha = "";
            if (apellidoPaciente != "" || nombrePaciente != "")
            {
                paciente = apellidoPaciente + ", " + nombrePaciente;
                fecha = DateTime.Today.ToShortDateString();
            }

            MigraDoc.DocumentObjectModel.Tables.Table tabla = new MigraDoc.DocumentObjectModel.Tables.Table();
            tabla.AddColumn(270);
            tabla.AddColumn(230);
            tabla.Borders.Width = 0.5;
            for (int i = 0; i < 8; i++)
            {
                tabla.AddRow();
            }
            if (nombrePlantilla.Contains("SunRise"))
            {
                tabla.Rows[0].Cells[0].Add(Estilos.etiquetaYValor("Patient", paciente));
                tabla.Rows[1].Cells[0].Add(Estilos.etiquetaYValor("ID", IDPaciente));
                tabla.Rows[2].Cells[0].Add(Estilos.etiquetaYValor("Machine", equipo));
                tabla.Rows[3].Cells[0].Add(Estilos.etiquetaYValor("Template", nombrePlantilla));
                tabla.Rows[4].Cells[0].Add(Estilos.etiquetaYValor("User", realizadoPor));
                tabla.Rows[5].Cells[0].Add(Estilos.etiquetaYValor("Date", fecha));
                tabla.Rows[6].Cells[0].Add(Estilos.etiquetaYValor("Plan Name", plan));
                tabla.Rows[7].Cells[0].Add(Estilos.etiquetaYValor("Prescribed Dose [Gy]", presc));
            }
            else
            {
                tabla.Rows[0].Cells[0].Add(Estilos.etiquetaYValor("Paciente", paciente));
                tabla.Rows[1].Cells[0].Add(Estilos.etiquetaYValor("HC", IDPaciente));
                tabla.Rows[2].Cells[0].Add(Estilos.etiquetaYValor("Equipo", equipo));
                tabla.Rows[3].Cells[0].Add(Estilos.etiquetaYValor("Plantilla", nombrePlantilla));
                tabla.Rows[4].Cells[0].Add(Estilos.etiquetaYValor("Realizado por", realizadoPor));
                tabla.Rows[5].Cells[0].Add(Estilos.etiquetaYValor("Fecha", fecha));
                tabla.Rows[6].Cells[0].Add(Estilos.etiquetaYValor("Nombre del Plan", plan));
                tabla.Rows[7].Cells[0].Add(Estilos.etiquetaYValor("Dosis de prescripción (Gy)", presc));
            }
           

            tabla.Rows[0].Cells[1].MergeDown = 7;
            Paragraph parrafoImage = new Paragraph();
            parrafoImage.Format.Alignment = ParagraphAlignment.Right;
            string logo = Configuracion.pathPlanExplorer() + "LogoMeva.png";
            if (File.Exists(logo))
            {
                parrafoImage.AddImage(logo);
            }
            tabla.Rows[0].Cells[1].Add(parrafoImage);
            seccion.Add(tabla);
            seccion.AddParagraph();
            seccion.AddParagraph();
        }


        private static MigraDoc.DocumentObjectModel.Tables.Table convertirDGVaTabla(DataGridView DGV)
        {
            MigraDoc.DocumentObjectModel.Tables.Table tabla = new MigraDoc.DocumentObjectModel.Tables.Table();
            foreach (DataGridViewColumn columna in DGV.Columns)
            {
                if (columna.Name != "VolumenDmax" && columna.Name !="Blanco") //para que no agregue la columna de volúmen de dosis máxima
                {
                    tabla.AddColumn(columna.Width);
                }
            }
            var filaHeadertabla = tabla.AddRow();
            foreach (DataGridViewRow filaDGV in DGV.Rows)
            {
                var tableFila = tabla.AddRow();
                for (int i = 0; i < DGV.Columns.Count-1; i++) 
                {
                    
                        string valor = "";
                        if (filaDGV.Cells[i].Value != null)
                        {
                            valor = filaDGV.Cells[i].Value.ToString();
                        }
                        tableFila.Cells[i].AddParagraph(valor);
                        tableFila.Cells[i].Shading.Color = colorDGVaTable(filaDGV.Cells[i].Style.BackColor);
                }
            }
            for (int i = 0; i < DGV.Columns.Count-1; i++)
            {
                tabla.Rows[0].Cells[i].AddParagraph(DGV.Columns[i].HeaderText);
            }
            Estilos.formatearTabla(tabla);
            return tabla;
        }

        public static MigraDoc.DocumentObjectModel.Color colorDGVaTable(System.Drawing.Color color)
        {
            return new Color(color.A, color.R, color.G, color.B);
        }

        // Camino para diálogos ya migrados a WPF: no hay DataGridView del que leer, así que el
        // caller arma la tabla directo (misma forma final que espera convertirDGVaTabla).
        public static Document crearReporte(string apellidoPaciente, string nombrePaciente, string IDPaciente, string equipo, string nombrePlantilla, string notaPlantilla, string realizadoPor, string plan, string presc, TablaReporte tabla)
        {
            var doc = new Document();
            Estilos.definirEstilos(doc);
            doc.Add(crearSeccion(apellidoPaciente, nombrePaciente, IDPaciente, equipo, nombrePlantilla, notaPlantilla, realizadoPor, plan, presc, tabla));
            return doc;
        }

        private static Section crearSeccion(string apellidoPaciente, string nombrePaciente, string IDPaciente, string equipo, string nombrePlantilla, string notaPlantilla, string realizadoPor, string plan, string presc, TablaReporte tabla)
        {
            Section seccion = new Section();
            Estilos.formatearSeccion(seccion);
            cargarEncabezado(seccion, apellidoPaciente, nombrePaciente, equipo, IDPaciente, nombrePlantilla, realizadoPor, plan, presc);
            seccion.Add(convertirTablaReporte(tabla));
            seccion.AddParagraph("", "Texto");
            if (!string.IsNullOrEmpty(notaPlantilla))
            {
                string[] notaPlantillaArray = Regex.Split(notaPlantilla, "\r\n");
                foreach (string lineaNota in notaPlantillaArray)
                {
                    seccion.AddParagraph(lineaNota, "Texto Parrafo");
                }
            }
            return seccion;
        }

        private static MigraDoc.DocumentObjectModel.Tables.Table convertirTablaReporte(TablaReporte tabla)
        {
            var tablaDoc = new MigraDoc.DocumentObjectModel.Tables.Table();
            foreach (var columna in tabla.Columnas)
            {
                tablaDoc.AddColumn(columna.Ancho);
            }
            tablaDoc.AddRow();
            foreach (var fila in tabla.Filas)
            {
                var filaDoc = tablaDoc.AddRow();
                for (int i = 0; i < tabla.Columnas.Count; i++)
                {
                    filaDoc.Cells[i].AddParagraph(fila.Valores[i] ?? "");
                    filaDoc.Cells[i].Shading.Color = colorDGVaTable(fila.Fondos[i]);
                }
            }
            for (int i = 0; i < tabla.Columnas.Count; i++)
            {
                tablaDoc.Rows[0].Cells[i].AddParagraph(tabla.Columnas[i].Encabezado);
            }
            Estilos.formatearTabla(tablaDoc);
            return tablaDoc;
        }
    }

    public class ColumnaReporte
    {
        public string Encabezado;
        public int Ancho;
    }

    public class FilaReporte
    {
        public System.Collections.Generic.List<string> Valores = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.List<System.Drawing.Color> Fondos = new System.Collections.Generic.List<System.Drawing.Color>();
    }

    public class TablaReporte
    {
        public System.Collections.Generic.List<ColumnaReporte> Columnas = new System.Collections.Generic.List<ColumnaReporte>();
        public System.Collections.Generic.List<FilaReporte> Filas = new System.Collections.Generic.List<FilaReporte>();
    }
}
