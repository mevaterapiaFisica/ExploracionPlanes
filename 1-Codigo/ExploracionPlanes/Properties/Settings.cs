using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml.Linq;

namespace ExploracionPlanes.Properties
{
    internal sealed partial class Settings
    {
        // null en standalone (.exe: .NET maneja su propio user.config); en plugin, <dll>.config junto a la dll.
        private static string RutaConfigDll()
        {
            Assembly yo = Assembly.GetExecutingAssembly();
            if (Assembly.GetEntryAssembly() == yo)
            {
                return null;
            }
            return new Uri(yo.CodeBase).LocalPath + ".config";
        }

        // Standalone: Save() normal. Plugin: escribe en el .dll.config (de donde se lee al arrancar);
        // no usa Save() porque el user.config de Eclipse sería pisado por este mismo .config al próximo inicio.
        public void Guardar()
        {
            string config = RutaConfigDll();
            if (config == null)
            {
                Save();
                return;
            }
            var valores = new Dictionary<string, string>();
            foreach (System.Configuration.SettingsProperty p in Properties)
            {
                valores[p.Name] = Convert.ToString(this[p.Name], System.Globalization.CultureInfo.InvariantCulture) ?? "";
            }
            XDocument doc = File.Exists(config) ? XDocument.Load(config) : new XDocument();
            ConfigXml.Actualizar(doc, valores).Save(config);
        }

        // ponytail: como plugin (ExploracionPlanes.esapi.dll) el proceso es Eclipse, que no lee
        // ExploracionPlanes.esapi.dll.config: sin esto se usan los defaults compilados (rutas de red
        // que pueden no existir en esa PC). Se lee el .config junto a la dll, así se edita con un
        // editor de texto sin recompilar. Standalone (.exe) no se toca: .NET ya lee su .exe.config.
        public Settings()
        {
            string config = RutaConfigDll();
            if (config == null)
            {
                return;
            }
            try
            {
                if (!File.Exists(config))
                {
                    return;
                }
                foreach (XElement s in XDocument.Load(config).Descendants("setting"))
                {
                    string valor = ((string)s.Element("value") ?? "").Trim();
                    string nombre = (string)s.Attribute("name");
                    if (valor == "" || nombre == null || Properties[nombre] == null)
                    {
                        continue;
                    }
                    this[nombre] = Convert.ChangeType(valor, Properties[nombre].PropertyType, System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            catch (Exception)
            {
                // config ilegible: quedan los defaults compilados
            }
        }
    }
}
