using System;
using System.IO;
using System.Text.Json;

namespace mayus
{
    public enum OsdPosicion
    {
        ArribaIzquierda,
        ArribaDerecha,
        Centro,
        AbajoIzquierda,
        AbajoCentro,
        AbajoDerecha
    }

    public class AppSettings
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MayusOSD");

        private static readonly string ConfigPath = Path.Combine(ConfigDir, "settings.json");

        public bool ModoGaming { get; set; } = true;
        public OsdPosicion Posicion { get; set; } = OsdPosicion.AbajoDerecha;
        public double DuracionSegundos { get; set; } = 2.5;
        public double OpacidadFondo { get; set; } = 0.60;
        public bool SonidoActivo { get; set; } = false;

        public static AppSettings Cargar()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch
            {
            }
            return new AppSettings();
        }

        public void Guardar()
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConfigPath, json);
            }
            catch
            {
            }
        }
    }
}