using System.Reflection;
using ExploracionPlanes;

// Stub de Properties.Settings: Configuracion.cs solo lee Default.<Setting>.
namespace ExploracionPlanes.Properties
{
    public class SettingsStub
    {
        public string Path { get; set; } = "";
        public double VolDosisMax { get; set; } = 0.035;
        public string PathPlantillas { get; set; } = "";
        public string PathExportados { get; set; } = "";
        public string PathReportes { get; set; } = "";
        public string PathPlanExplorer { get; set; } = "";
        public string PathParesEstructuras { get; set; } = "";
        public string PathPrescripciones { get; set; } = "";
        public string PathDuplicados { get; set; } = "";
        public string PathPlantillaSeleccionada { get; set; } = "";
        public string PathLog { get; set; } = "";
    }
    public static class Settings { public static SettingsStub Default { get; } = new SettingsStub(); }
}

class Program
{
    static int fallas = 0;
    static void Assert(string nombre, object esperado, object obtenido)
    {
        bool ok = Equals(esperado, obtenido);
        Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {nombre}: esperado=<{esperado}> obtenido=<{obtenido}>");
        if (!ok) fallas++;
    }

    static void Main()
    {
        var s = ExploracionPlanes.Properties.Settings.Default;
        s.Path = @"\Ariamevadb-svr\va_data$";

        // ANTES: rutas armadas con concatenación hardcodeada. DESPUÉS: mismas rutas por defecto (sin regresión).
        Assert("defecto plantillas == ANTES", s.Path + @"\Plantillas_\", Configuracion.pathPlantilla());
        Assert("defecto exportados == ANTES", s.Path + @"\Exportados\", Configuracion.pathExportados());
        Assert("defecto reportes == ANTES", s.Path + @"\Reportes\", Configuracion.pathReportes());
        Assert("defecto reportesJson == ANTES", s.Path + @"\Reportes\Json\", Configuracion.pathReportesJson());
        Assert("defecto paresEstructuras == ANTES", s.Path + @"\paresEstructuras\", Configuracion.pathParesEstructuras());
        Assert("defecto prescripciones == ANTES", s.Path + @"\prescripciones\", Configuracion.pathPrescripciones());
        Assert("defecto duplicados == ANTES", s.Path + @"\duplicadosEstructura\", Configuracion.pathDuplicados());
        Assert("defecto plantillaSeleccionada == ANTES", s.Path + @"\plantillaSeleccionada\", Configuracion.pathPlantillaSeleccionada());
        Assert("defecto planExplorer == ANTES", s.Path + @"\PlanExplorer\", Configuracion.pathPlanExplorer());
        Assert("defecto log == ANTES (relativo)", "log.txt", Configuracion.pathLog());

        // Path base con barra final no duplica separador
        s.Path = @"\Ariamevadb-svr\va_data$\";
        Assert("base con barra final", @"\Ariamevadb-svr\va_data$\Plantillas_\", Configuracion.pathPlantilla());
        s.Path = @"\Ariamevadb-svr\va_data$";

        // NUEVO: override por carpeta, con y sin separador final (GetUniqueFilename concatena sin Path.Combine)
        s.PathPlantillas = @"D:\misPlantillas";
        Assert("override sin barra", @"D:\misPlantillas\", Configuracion.pathPlantilla());
        s.PathPlantillas = @"D:\misPlantillas\";
        Assert("override con barra", @"D:\misPlantillas\", Configuracion.pathPlantilla());
        s.PathPlantillas = "   ";
        Assert("override en blanco cae al defecto", s.Path + @"\Plantillas_\", Configuracion.pathPlantilla());
        s.PathReportes = @"E:\rep";
        Assert("reportesJson cuelga de reportes", @"E:\rep\Json\", Configuracion.pathReportesJson());
        s.PathLog = @"E:\logs\app.txt";
        Assert("log configurado", @"E:\logs\app.txt", Configuracion.pathLog());
        s.PathReportes = ""; s.PathLog = "";

        // Accesibilidad
        string tmp = Path.Combine(Path.GetTempPath(), "cfg_" + Guid.NewGuid().ToString("N"));
        Assert("carpeta inexistente, lectura -> problema", true, Configuracion.problemaDeCarpeta(tmp, false) != null);
        Assert("carpeta inexistente, escritura -> se crea y ok", null, Configuracion.problemaDeCarpeta(tmp, true));
        Assert("carpeta existente escribible -> ok", null, Configuracion.problemaDeCarpeta(tmp, true));
        Assert("no quedan archivos de prueba", 0, Directory.GetFiles(tmp).Length);

        // Base apuntando a un ARCHIVO: no se pueden crear subcarpetas -> verificarRutas lista problemas, sin lanzar
        string archivo = Path.Combine(tmp, "soyUnArchivo.txt");
        File.WriteAllText(archivo, "x");
        s.Path = archivo;
        string problemas = Configuracion.verificarRutas();
        Assert("verificarRutas con base inválida informa", true, problemas != null && problemas.Contains("Plantillas") && problemas.Contains("PlanExplorer"));
        Assert("una línea por carpeta (9)", 9, problemas.Split('\n').Length);

        // Raíz inexistente (unidad no montada): UN solo intento por raíz -> 1 línea que agrupa las 9 carpetas
        char letra = "ZYXWVUTSRQPONM".First(l => !Directory.Exists(l + @":\"));
        s.Path = letra + @":\datos";
        problemas = Configuracion.verificarRutas();
        Assert("raíz inaccesible: una sola línea", 1, problemas.Split('\n').Length);
        Assert("la línea nombra la raíz y las carpetas", true, problemas.Contains(letra + @":\") && problemas.Contains("Plantillas") && problemas.Contains("PlanExplorer"));
        s.PathReportes = tmp; // otra raíz accesible con override: solo la raíz caída se informa agrupada
        problemas = Configuracion.verificarRutas();
        Assert("raíz mixta: Reportes no figura como caído", false, problemas.Contains(", Reportes,"));
        s.PathReportes = "";

        // Base válida: sin problemas (PlanExplorer es solo lectura: no se crea, tiene que existir)
        s.Path = tmp;
        Assert("PlanExplorer faltante se informa", true, Configuracion.verificarRutas()?.Contains("no existe") == true);
        Directory.CreateDirectory(Path.Combine(tmp, "PlanExplorer"));
        Assert("verificarRutas base válida -> null", null, Configuracion.verificarRutas());

        // escribirLog con ruta imposible no lanza
        s.PathLog = Path.Combine(archivo, "log.txt");
        try { Configuracion.escribirLog("ctx", new Exception("x")); Assert("escribirLog ruta inválida no lanza", true, true); }
        catch (Exception e) { Assert("escribirLog ruta inválida no lanza", "sin excepción", e.GetType().Name); }

        // NUEVO: ConfigXml.Actualizar (Guardar como plugin escribe en el .dll.config). ANTES: Save() -> user.config, pisado al arrancar.
        var xml = System.Xml.Linq.XDocument.Parse(File.ReadAllText(Path.Combine("..", "..", "App.config")));
        var vals = new Dictionary<string, string> { ["Path"] = @"D:\\base", ["VolDosisMax"] = "0.05", ["PathPlantillas"] = "", ["Nuevo"] = "x" };
        ExploracionPlanes.Properties.ConfigXml.Actualizar(xml, vals);
        string Val(string n) => xml.Descendants("setting").Single(x => (string)x.Attribute("name") == n).Element("value").Value;
        Assert("xml: Path actualizado", @"D:\\base", Val("Path"));
        Assert("xml: VolDosisMax actualizado", "0.05", Val("VolDosisMax"));
        Assert("xml: vacío queda vacío", "", Val("PathPlantillas"));
        Assert("xml: setting nuevo agregado", "x", Val("Nuevo"));
        Assert("xml: sin duplicar (11 originales + 1)", 12, xml.Descendants("setting").Count());
        Assert("xml: configSections intacto", true, xml.Root.Element("configSections") != null);
        var vacio = ExploracionPlanes.Properties.ConfigXml.Actualizar(new System.Xml.Linq.XDocument(), vals);
        Assert("xml: doc vacío -> estructura creada", "0.05", vacio.Descendants("setting").Single(x => (string)x.Attribute("name") == "VolDosisMax").Element("value").Value);

        Directory.Delete(tmp, true);
        Console.WriteLine(fallas == 0 ? "\nTODOS OK" : $"\n{fallas} FALLAS");
        Environment.Exit(fallas);
    }
}
