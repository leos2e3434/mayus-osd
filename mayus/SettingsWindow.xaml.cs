using System;
using System.Globalization;
using System.Windows;

namespace mayus
{
    public partial class SettingsWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action<bool>? _onStartupChanged;
        private readonly Action<OsdPosicion>? _onPositionChanged;
        private readonly Action? _onAppearanceChanged;
        private bool _inicializando = true;

        public SettingsWindow(
            AppSettings settings,
            Action<bool>? onStartupChanged = null,
            Action<OsdPosicion>? onPositionChanged = null,
            Action? onAppearanceChanged = null)
        {
            InitializeComponent();
            _settings = settings;
            _onStartupChanged = onStartupChanged;
            _onPositionChanged = onPositionChanged;
            _onAppearanceChanged = onAppearanceChanged;

            MarcarPosicionActual(_settings.Posicion);

            SldDuracion.Value = Math.Clamp(_settings.DuracionSegundos, 0.5, 5.0);
            SldOpacidad.Value = Math.Clamp(Math.Round(_settings.OpacidadFondo * 100), 0, 100);
            ActualizarEtiquetasSliders();

            ChkSonido.IsChecked = _settings.SonidoActivo;
            ChkModoGaming.IsChecked = _settings.ModoGaming;
            ChkInicioWindows.IsChecked = StartupManager.EstaHabilitado();
            _inicializando = false;
        }

        private void ActualizarEtiquetasSliders()
        {
            TxtDuracionValor.Text = $"{SldDuracion.Value.ToString("0.0", CultureInfo.InvariantCulture)} s";
            TxtOpacidadValor.Text = $"{(int)SldOpacidad.Value} %";
        }

        private void MarcarPosicionActual(OsdPosicion pos)
        {
            switch (pos)
            {
                case OsdPosicion.ArribaIzquierda: RbArribaIzquierda.IsChecked = true; break;
                case OsdPosicion.ArribaDerecha: RbArribaDerecha.IsChecked = true; break;
                case OsdPosicion.Centro: RbCentro.IsChecked = true; break;
                case OsdPosicion.AbajoIzquierda: RbAbajoIzquierda.IsChecked = true; break;
                case OsdPosicion.AbajoCentro: RbAbajoCentro.IsChecked = true; break;
                default: RbAbajoDerecha.IsChecked = true; break;
            }
        }

        private void Posicion_Checked(object sender, RoutedEventArgs e)
        {
            if (_inicializando) return;
            if (sender is FrameworkElement fe &&
                Enum.TryParse<OsdPosicion>(fe.Tag?.ToString(), out var nuevaPosicion))
            {
                _settings.Posicion = nuevaPosicion;
                _settings.Guardar();
                _onPositionChanged?.Invoke(nuevaPosicion);
            }
        }

        private void SldApariencia_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_inicializando) return;

            _settings.DuracionSegundos = Math.Round(SldDuracion.Value, 1);
            _settings.OpacidadFondo = SldOpacidad.Value / 100.0;
            ActualizarEtiquetasSliders();

            _settings.Guardar();
            _onAppearanceChanged?.Invoke();
        }

        private void ChkSonido_Changed(object sender, RoutedEventArgs e)
        {
            if (_inicializando) return;
            _settings.SonidoActivo = ChkSonido.IsChecked == true;
            _settings.Guardar();

            if (_settings.SonidoActivo)
                SoundFeedback.Reproducir(true);
        }

        private void ChkModoGaming_Changed(object sender, RoutedEventArgs e)
        {
            if (_inicializando) return;
            _settings.ModoGaming = ChkModoGaming.IsChecked == true;
            _settings.Guardar();
        }

        private void ChkInicioWindows_Changed(object sender, RoutedEventArgs e)
        {
            if (_inicializando) return;
            bool habilitar = ChkInicioWindows.IsChecked == true;
            try
            {
                StartupManager.EstablecerInicioAutomatico(habilitar);
                _onStartupChanged?.Invoke(habilitar);
            }
            catch (Exception ex)
            {
                _inicializando = true;
                ChkInicioWindows.IsChecked = !habilitar;
                _inicializando = false;
                System.Windows.MessageBox.Show($"No se pudo actualizar el inicio automático: {ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}