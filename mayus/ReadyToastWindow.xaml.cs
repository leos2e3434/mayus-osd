using System;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace mayus
{
    public partial class ReadyToastWindow : Window
    {
        private readonly Action _onAbrirConfiguracion;
        private readonly DispatcherTimer _timerCierre;
        private bool _cerrando;

        public ReadyToastWindow(Action onAbrirConfiguracion)
        {
            InitializeComponent();
            _onAbrirConfiguracion = onAbrirConfiguracion;

            Loaded += OnLoaded;

            _timerCierre = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5.5) };
            _timerCierre.Tick += (_, _) =>
            {
                _timerCierre.Stop();
                CerrarSuavemente();
            };
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - ActualWidth - 12;
            Top = area.Bottom - ActualHeight - 12;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            CardBorder.BeginAnimation(OpacityProperty, fadeIn);
            _timerCierre.Start();
        }

        private void BtnConfigurar_Click(object sender, RoutedEventArgs e)
        {
            _timerCierre.Stop();
            _onAbrirConfiguracion.Invoke();
            CerrarSuavemente();
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            _timerCierre.Stop();
            CerrarSuavemente();
        }

        private void CerrarSuavemente()
        {
            if (_cerrando) return;
            _cerrando = true;

            var fadeOut = new DoubleAnimation(CardBorder.Opacity, 0, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            fadeOut.Completed += (_, _) => Close();
            CardBorder.BeginAnimation(OpacityProperty, fadeOut);
        }
    }
}