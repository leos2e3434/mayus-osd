using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace mayus
{
    public partial class MainWindow : Window
    {
        private readonly System.Windows.Forms.Screen _pantalla;
        private readonly Storyboard _storyboard;
        private OsdPosicion _posicion;
        private int _secuenciaAnimacion;

        public MainWindow(System.Windows.Forms.Screen pantallaLocal, AppSettings settings)
        {
            InitializeComponent();
            _pantalla = pantallaLocal;
            _posicion = settings.Posicion;
            _storyboard = (Storyboard)FindResource("OsdAnimation");

            AplicarApariencia(settings.DuracionSegundos, settings.OpacidadFondo);

            SourceInitialized += OnSourceInitialized;
            Loaded += (_, _) => ActualizarPosicion(_posicion);
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
        }

        public void AplicarApariencia(double duracionSegundos, double opacidadFondo)
        {
            double duracionValida = Math.Clamp(duracionSegundos, 0.5, 5.0);
            double opacidadValida = Math.Clamp(opacidadFondo, 0.0, 1.0);

            if (_storyboard.Children[0] is DoubleAnimationUsingKeyFrames animacion && animacion.KeyFrames.Count >= 4)
            {
                animacion.KeyFrames[2].KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.12 + duracionValida));
                animacion.KeyFrames[3].KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.12 + duracionValida + 0.60));
            }

            byte alphaFondo = (byte)(opacidadValida * 255);
            byte alphaBorde = (byte)(opacidadValida * 64);

            if (OsdContainer.Background is SolidColorBrush fondo)
                fondo.Color = System.Windows.Media.Color.FromArgb(alphaFondo, 10, 10, 10);

            if (OsdContainer.BorderBrush is SolidColorBrush borde)
                borde.Color = System.Windows.Media.Color.FromArgb(alphaBorde, 255, 255, 255);
        }

        public void ActualizarPosicion(OsdPosicion posicion)
        {
            _posicion = posicion;

            var area = _pantalla.WorkingArea;
            var source = PresentationSource.FromVisual(this);

            double escalaX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
            double escalaY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

            double izq = area.Left * escalaX;
            double arr = area.Top * escalaY;
            double der = area.Right * escalaX;
            double aba = area.Bottom * escalaY;
            double anchoPantalla = area.Width * escalaX;
            double altoPantalla = area.Height * escalaY;

            const double margenHorizontal = 32;
            const double margenVertical = 36;

            switch (_posicion)
            {
                case OsdPosicion.ArribaIzquierda:
                    Left = izq + margenHorizontal;
                    Top = arr + margenVertical;
                    break;
                case OsdPosicion.ArribaDerecha:
                    Left = der - Width - margenHorizontal;
                    Top = arr + margenVertical;
                    break;
                case OsdPosicion.Centro:
                    Left = izq + (anchoPantalla - Width) / 2.0;
                    Top = arr + (altoPantalla - Height) / 2.0;
                    break;
                case OsdPosicion.AbajoIzquierda:
                    Left = izq + margenHorizontal;
                    Top = aba - Height - margenVertical;
                    break;
                case OsdPosicion.AbajoCentro:
                    Left = izq + (anchoPantalla - Width) / 2.0;
                    Top = aba - Height - margenVertical;
                    break;
                case OsdPosicion.AbajoDerecha:
                default:
                    Left = der - Width - margenHorizontal;
                    Top = aba - Height - margenVertical;
                    break;
            }
        }

        private void ActualizarContenido(bool activado)
        {
            TxtEstado.Text = activado ? "ABC" : "abc";
            EscalaFlecha.ScaleY = activado ? 1.0 : -1.0;
        }

        public void MostrarNotificacion(bool activado)
        {
            ActualizarContenido(activado);
            _secuenciaAnimacion++;

            // Parte desde la opacidad actual para que pulsaciones rápidas no corten ni parpadeen
            if (_storyboard.Children[0] is DoubleAnimationUsingKeyFrames animacion && animacion.KeyFrames.Count >= 4)
            {
                animacion.KeyFrames[0].Value = Visibility == Visibility.Visible ? OsdContainer.Opacity : 0.0;
            }

            Visibility = Visibility.Visible;
            _storyboard.Begin(this, true);
        }

        public void MostrarVistaPrevia(bool activado)
        {
            ActualizarContenido(activado);
            _secuenciaAnimacion++;

            if (_storyboard.Children[0] is DoubleAnimationUsingKeyFrames animacion && animacion.KeyFrames.Count >= 4)
            {
                animacion.KeyFrames[0].Value = 0.0;
            }

            Visibility = Visibility.Visible;
            _storyboard.Begin(this, true);
            _storyboard.Seek(this, TimeSpan.FromSeconds(0.12), TimeSeekOrigin.BeginTime);
        }

        private void OsdAnimation_Completed(object? sender, EventArgs e)
        {
            // Solo oculta la ventana si la opacidad realmente llegó a 0 y no fue reemplazada por otra pulsación
            if (OsdContainer.Opacity <= 0.01)
            {
                Visibility = Visibility.Collapsed;
            }
        }

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
    }
}