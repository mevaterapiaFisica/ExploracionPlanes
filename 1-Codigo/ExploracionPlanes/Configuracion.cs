using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace ExploracionPlanes
{
    public class Configuracion
    {
        // Cada carpeta usa su propia ruta configurada; si esta vacía cae en <Path base>\<subcarpeta por defecto>.
        // Siempre termina en separador: IO.GetUniqueFilename concatena carpeta + nombre sin Path.Combine.
        internal static string resolver(string configurada, string baseRuta, string subcarpetaDefecto)
        {
            string ruta = string.IsNullOrWhiteSpace(configurada) ? Path.Combine(baseRuta, subcarpetaDefecto) : configurada.Trim();
            char ultimo = ruta[ruta.Length - 1];
            return ultimo == Path.DirectorySeparatorChar || ultimo == Path.AltDirectorySeparatorChar ? ruta : ruta + Path.DirectorySeparatorChar;
        }

        private static string carpeta(string configurada, string subcarpetaDefecto)
        {
            return resolver(configurada, Properties.Settings.Default.Path, subcarpetaDefecto);
        }

        public static string pathPlantilla()
        {
            return carpeta(Properties.Settings.Default.PathPlantillas, "Plantillas_");
        }

        public static string pathExportados()
        {
            return carpeta(Properties.Settings.Default.PathExportados, "Exportados");
        }

        public static string pathReportes()
        {
            return carpeta(Properties.Settings.Default.PathReportes, "Reportes");
        }

        // Cuelga de la carpeta de reportes (PDFs), no tiene ruta propia.
        public static string pathReportesJson()
        {
            return Path.Combine(pathReportes(), "Json") + Path.DirectorySeparatorChar;
        }

        public static string pathParesEstructuras()
        {
            return carpeta(Properties.Settings.Default.PathParesEstructuras, "paresEstructuras");
        }

        public static string pathPrescripciones()
        {
            return carpeta(Properties.Settings.Default.PathPrescripciones, "prescripciones");
        }

        public static string pathDuplicados()
        {
            return carpeta(Properties.Settings.Default.PathDuplicados, "duplicadosEstructura");
        }

        public static string pathPlantillaSeleccionada()
        {
            return carpeta(Properties.Settings.Default.PathPlantillaSeleccionada, "plantillaSeleccionada");
        }

        // doseRate.txt, camillas.txt, estructuras.txt, alfaBeta.txt y LogoMeva.png
        public static string pathPlanExplorer()
        {
            return carpeta(Properties.Settings.Default.PathPlanExplorer, "PlanExplorer");
        }

        // Vacío = "log.txt" relativo al directorio de trabajo (comportamiento histórico).
        public static string pathLog()
        {
            string configurado = Properties.Settings.Default.PathLog;
            return string.IsNullOrWhiteSpace(configurado) ? "log.txt" : configurado.Trim();
        }

        public static double volDosisMaxima()
        {
            return Properties.Settings.Default.VolDosisMax;
        }

        // Error al escribir el log nunca debe tapar el error original ni romper la app.
        public static void escribirLog(string contexto, Exception ex)
        {
            try
            {
                File.AppendAllText(pathLog(), $"\r\n[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {contexto}\r\n{ex}\r\n");
            }
            catch (Exception)
            {
            }
        }

        // Crea la carpeta si falta y prueba escribir; devuelve null si está OK o el motivo si no.
        internal static string problemaDeCarpeta(string ruta, bool escritura)
        {
            try
            {
                if (!Directory.Exists(ruta))
                {
                    if (!escritura)
                    {
                        return "no existe";
                    }
                    Directory.CreateDirectory(ruta);
                }
                if (escritura)
                {
                    string prueba = Path.Combine(ruta, ".acceso_" + Guid.NewGuid().ToString("N"));
                    File.WriteAllText(prueba, "");
                    File.Delete(prueba);
                }
                return null;
            }
            catch (Exception exp)
            {
                return exp.Message;
            }
        }

        private static bool raizAccesible(string raiz)
        {
            try
            {
                return Directory.Exists(raiz);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Chequea todas las carpetas configuradas. Devuelve null si todas son accesibles, o un texto
        // con una línea por problema (para mostrar al usuario al iniciar / al guardar la configuración).
        public static string verificarRutas()
        {
            var carpetas = new[]
            {
                new { nombre = "Plantillas", ruta = pathPlantilla(), escritura = true },
                new { nombre = "Exportados", ruta = pathExportados(), escritura = true },
                new { nombre = "Reportes", ruta = pathReportes(), escritura = true },
                new { nombre = "Reportes Json", ruta = pathReportesJson(), escritura = true },
                new { nombre = "Pares de estructuras", ruta = pathParesEstructuras(), escritura = true },
                new { nombre = "Prescripciones", ruta = pathPrescripciones(), escritura = true },
                new { nombre = "Estructuras duplicadas", ruta = pathDuplicados(), escritura = true },
                new { nombre = "Plantilla seleccionada", ruta = pathPlantillaSeleccionada(), escritura = true },
                new { nombre = "PlanExplorer (doseRate, camillas, estructuras, alfaBeta, logo)", ruta = pathPlanExplorer(), escritura = false },
            };
            var problemas = new List<string>();
            // Un solo intento por raíz (unidad o servidor/recurso de red): si no responde, sus carpetas se informan juntas
            // sin volver a esperar el timeout de red por cada una.
            foreach (var grupo in carpetas.GroupBy(c => Path.GetPathRoot(c.ruta) ?? c.ruta))
            {
                if (!raizAccesible(grupo.Key))
                {
                    problemas.Add("- No se puede acceder a " + grupo.Key + " (" + string.Join(", ", grupo.Select(c => c.nombre)) + ")");
                    continue;
                }
                foreach (var c in grupo)
                {
                    string problema = problemaDeCarpeta(c.ruta, c.escritura);
                    if (problema != null)
                    {
                        problemas.Add("- " + c.nombre + " (" + c.ruta + "): " + problema);
                    }
                }
            }
            return problemas.Count == 0 ? null : string.Join("\n", problemas);
        }
    }
}
