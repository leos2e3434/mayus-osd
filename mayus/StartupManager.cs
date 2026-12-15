using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace mayus
{
    public static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "MayusOSD";

        public static bool EstaHabilitado()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
                var valor = key?.GetValue(AppName) as string;
                if (string.IsNullOrWhiteSpace(valor)) return false;

                string rutaActual = ObtenerRutaEjecutable();
                return valor.Contains(rutaActual, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static void EstablecerInicioAutomatico(bool habilitar)
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? throw new InvalidOperationException("No se pudo abrir la clave de inicio de Windows.");

            if (habilitar)
            {
                string rutaActual = ObtenerRutaEjecutable();
                key.SetValue(AppName, $"\"{rutaActual}\" --autostart");
            }
            else
            {
                key.DeleteValue(AppName, throwOnMissingValue: false);
            }
        }

        private static string ObtenerRutaEjecutable()
        {
            return Environment.ProcessPath
                ?? Process.GetCurrentProcess().MainModule?.FileName
                ?? throw new InvalidOperationException("No se pudo determinar la ruta del ejecutable.");
        }
    }
}