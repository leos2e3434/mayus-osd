using System;
using System.IO;
using System.Media;

namespace mayus
{
    public static class SoundFeedback
    {
        private static readonly SoundPlayer PlayerActivado = CrearTono(frecuenciaHz: 880, duracionMs: 55, volumen: 0.18);
        private static readonly SoundPlayer PlayerDesactivado = CrearTono(frecuenciaHz: 587, duracionMs: 55, volumen: 0.16);

        public static void Reproducir(bool activado)
        {
            try
            {
                if (activado)
                    PlayerActivado.Play();
                else
                    PlayerDesactivado.Play();
            }
            catch
            {
                // Ignorar si no hay dispositivo de salida de audio activo
            }
        }

        private static SoundPlayer CrearTono(double frecuenciaHz, int duracionMs, double volumen)
        {
            const int sampleRate = 44100;
            int totalSamples = (sampleRate * duracionMs) / 1000;
            int dataSize = totalSamples * 2;

            var stream = new MemoryStream(44 + dataSize);
            using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + dataSize);
                writer.Write(new[] { 'W', 'A', 'V', 'E' });
                writer.Write(new[] { 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1); // PCM
                writer.Write((short)1); // Mono
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(dataSize);

                for (int i = 0; i < totalSamples; i++)
                {
                    double t = (double)i / sampleRate;
                    double progreso = (double)i / totalSamples;
                    // Envolvente suave de entrada y salida
                    double envolvente = Math.Sin(Math.PI * progreso);
                    double muestra = Math.Sin(2.0 * Math.PI * frecuenciaHz * t) * volumen * envolvente;
                    writer.Write((short)(muestra * short.MaxValue));
                }
            }

            stream.Position = 0;
            var player = new SoundPlayer(stream);
            player.Load();
            return player;
        }
    }
}