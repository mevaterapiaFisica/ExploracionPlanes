// Test standalone de IO.readJson<T> ante plantillas viejas cuyo $type quedó grabado con el nombre
// de ensamblado del exe standalone ("ExploracionPlanes"), pero que ahora se leen desde el plugin de
// Eclipse, compilado con AssemblyName="ExploracionPlanes.esapi" (build.ps1). Newtonsoft.Json con
// TypeNameHandling.Auto normalmente exige que el ensamblado del $type coincida con el del tipo
// resuelto -> "is not compatible with 'ExploracionPlanes.IRestriccion, ExploracionPlanes.esapi'".
// Se replica el bug con dos tipos en el mismo namespace pero declarados como si vinieran de
// ensamblados distintos, usando el nombre de ensamblado real del JSON (viejo) vs. el binder nuevo
// que lo ignora y resuelve por nombre de tipo solamente.

using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

bool huboError = false;
void chequear(string nombre, bool condicion)
{
    Console.WriteLine((condicion ? "OK   " : "FAIL ") + nombre);
    if (!condicion) huboError = true;
}

// JSON como el que quedó grabado en una plantilla vieja: $type con ensamblado "OtroEnsamblado"
// (simula el exe standalone), distinto del ensamblado real donde vive el tipo en este proceso.
string json = "{\"$type\":\"Plantilla, TestBinderPlantillas\",\"listaRestricciones\":[{\"$type\":\"RestriccionDosisMax, OtroEnsamblado\",\"dosis\":50.0}]}";

// Antes del fix: TypeNameHandling.Auto sin binder exige que coincida el ensamblado del $type.
try
{
    var settingsViejo = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
    JsonConvert.DeserializeObject<Plantilla>(json, settingsViejo);
    chequear("Viejo (sin binder) falla al leer plantilla con ensamblado distinto (bug reproducido)", false);
}
catch (JsonSerializationException)
{
    chequear("Viejo (sin binder) falla al leer plantilla con ensamblado distinto (bug reproducido)", true);
}

// Después del fix: con IgnoreAssemblyNameBinder, resuelve el tipo por nombre sin importar el ensamblado.
var settingsNuevo = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto, SerializationBinder = new IgnoreAssemblyNameBinder() };
var plantilla = JsonConvert.DeserializeObject<Plantilla>(json, settingsNuevo);
chequear("Nuevo (con binder) lee la plantilla ignorando el ensamblado del $type", plantilla?.listaRestricciones.Count == 1 && plantilla.listaRestricciones[0] is RestriccionDosisMax r && r.dosis == 50.0);

Console.WriteLine(huboError ? "HUBO FALLOS" : "TODOS LOS CHEQUEOS OK");

interface IRestriccion
{
    double dosis { get; set; }
}

class RestriccionDosisMax : IRestriccion
{
    public double dosis { get; set; }
}

class Plantilla
{
    public List<IRestriccion> listaRestricciones { get; set; } = new();
}

class IgnoreAssemblyNameBinder : ISerializationBinder
{
    public Type? BindToType(string? assemblyName, string typeName)
    {
        return System.Reflection.Assembly.GetExecutingAssembly().GetType(typeName);
    }
    public void BindToName(Type serializedType, out string? assemblyName, out string? typeName)
    {
        assemblyName = null;
        typeName = serializedType.FullName;
    }
}
