using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace mayus
{
    public partial class App : System.Windows.Application
    {
        private static Mutex? _mutex;
        private static bool _ownsMutex;
        private EventWaitHandle? _eventoMostrarListo;
        private ReadyToastWindow? _readyToast;

        private readonly List<MainWindow> _ventanas = new();
        private AppSettings _settings = new();
        private SettingsWindow? _settingsWindow;
        private System.Windows.Forms.NotifyIcon? _trayIcon;
        private System.Windows.Forms.ToolStripMenuItem? _menuItemInicio;

        private IntPtr _hookId = IntPtr.Zero;
        private LowLevelKeyboardProc? _hookCallback;
        private bool _teclaBloqMayusPresionada;
        private bool _estadoCapsLock;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            const string mutexName = "Global\\MayusOSD_SingleInstance_Mutex";
            const string eventName = "Global\\MayusOSD_ShowReady_Event";

            _mutex = new Mutex(true, mutexName, out _ownsMutex);
            if (!_ownsMutex)
            {
                // Si el usuario vuelve a dar doble clic en el .exe, avisa a la instancia activa que muestre "¡Listo!"
                try
                {
                    using var evtExistente = EventWaitHandle.OpenExisting(eventName);
                    evtExistente.Set();
                }
                catch { }

                Shutdown();
                return;
            }

            _eventoMostrarListo = new EventWaitHandle(false, EventResetMode.AutoReset, eventName);
            ThreadPool.RegisterWaitForSingleObject(_eventoMostrarListo, (_, _) =>
            {
                Dispatcher.BeginInvoke(MostrarCartelListo);
            }, null, -1, false);

            _settings = AppSettings.Cargar();
            _estadoCapsLock = ObtenerEstadoBloqMayus();

            CrearVentanasPorMonitor();
            ConfigurarBandeja();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            _hookCallback = HookCallback;
            _hookId = SetHook(_hookCallback);

            bool esAutoInicio = Array.Exists(e.Args, arg =>
                arg.Equals("--autostart", StringComparison.OrdinalIgnoreCase));

            if (!esAutoInicio)
            {
                MostrarCartelListo();
            }
        }

        private void MostrarCartelListo()
        {
            if (_readyToast != null)
            {
                _readyToast.Activate();
                return;
            }

            _readyToast = new ReadyToastWindow(AbrirConfiguracion);
            _readyToast.Closed += (_, _) => _readyToast = null;
            _readyToast.Show();
        }

        private void OnDisplaySettingsChanged(object? sender, EventArgs e)
        {
            Dispatcher.Invoke(CrearVentanasPorMonitor);
        }

        private void ConfigurarBandeja()
        {
            _trayIcon = new System.Windows.Forms.NotifyIcon
            {
                Icon = CargarIconoBandeja(),
                Text = "Indicador Bloq Mayús (Clic para configurar)",
                Visible = true
            };

            _trayIcon.MouseClick += (_, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                    AbrirConfiguracion();
            };

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("Configuración...", null, (_, _) => AbrirConfiguracion());

            _menuItemInicio = new System.Windows.Forms.ToolStripMenuItem("Iniciar con Windows")
            {
                Checked = StartupManager.EstaHabilitado(),
                CheckOnClick = true
            };

            _menuItemInicio.Click += (_, _) =>
            {
                try
                {
                    StartupManager.EstablecerInicioAutomatico(_menuItemInicio.Checked);
                }
                catch (Exception ex)
                {
                    _menuItemInicio.Checked = !_menuItemInicio.Checked;
                    System.Windows.MessageBox.Show(
                        $"No se pudo modificar el inicio automático: {ex.Message}",
                        "Indicador Bloq Mayús",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            };

            menu.Items.Add(_menuItemInicio);
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Salir", null, (_, _) => Shutdown());

            _trayIcon.ContextMenuStrip = menu;
        }

        private static System.Drawing.Icon CargarIconoBandeja()
        {
            try
            {
                var uri = new Uri("pack://application:,,,/Assets/app.ico");
                var resourceInfo = GetResourceStream(uri);
                if (resourceInfo != null)
                {
                    using var stream = resourceInfo.Stream;
                    return new System.Drawing.Icon(stream, System.Windows.Forms.SystemInformation.SmallIconSize);
                }
            }
            catch
            {
                // Respaldo en caso de no encontrar el recurso
            }
            return System.Drawing.SystemIcons.Information;
        }

        private void AbrirConfiguracion()
        {
            if (_settingsWindow != null)
            {
                _settingsWindow.Activate();
                return;
            }

            _settingsWindow = new SettingsWindow(
                _settings,
                onStartupChanged: activo =>
                {
                    if (_menuItemInicio != null)
                        _menuItemInicio.Checked = activo;
                },
                onPositionChanged: nuevaPosicion =>
                {
                    foreach (var ventana in _ventanas)
                    {
                        ventana.ActualizarPosicion(nuevaPosicion);
                        ventana.MostrarNotificacion(_estadoCapsLock);
                    }
                },
                onAppearanceChanged: () =>
                {
                    foreach (var ventana in _ventanas)
                    {
                        ventana.AplicarApariencia(_settings.DuracionSegundos, _settings.OpacidadFondo);
                        ventana.MostrarVistaPrevia(_estadoCapsLock);
                    }
                });

            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        private void CrearVentanasPorMonitor()
        {
            foreach (var v in _ventanas) v.Close();
            _ventanas.Clear();

            foreach (var pantalla in System.Windows.Forms.Screen.AllScreens)
            {
                var ventana = new MainWindow(pantalla, _settings);
                ventana.Show();
                ventana.Visibility = Visibility.Collapsed;
                _ventanas.Add(ventana);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                if (vkCode == VK_CAPITAL)
                {
                    if (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN)
                    {
                        if (!_teclaBloqMayusPresionada)
                        {
                            _teclaBloqMayusPresionada = true;
                            // En WH_KEYBOARD_LL, WM_KEYDOWN ocurre justo antes de que Windows invierta el bit
                            bool nuevoEstado = (GetKeyState(VK_CAPITAL) & 1) == 0;
                            _estadoCapsLock = nuevoEstado;

                            Dispatcher.BeginInvoke(() =>
                            {
                                if (_settings.ModoGaming && FullscreenDetector.HayAplicacionEnPantallaCompleta())
                                    return;

                                if (_settings.SonidoActivo)
                                    SoundFeedback.Reproducir(nuevoEstado);

                                foreach (var ventana in _ventanas)
                                {
                                    ventana.MostrarNotificacion(nuevoEstado);
                                }
                            });
                        }
                    }
                    else if (wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP)
                    {
                        _teclaBloqMayusPresionada = false;
                    }
                }
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private bool ObtenerEstadoBloqMayus()
        {
            IntPtr foregroundHwnd = GetForegroundWindow();
            uint foregroundThreadId = foregroundHwnd != IntPtr.Zero
                ? GetWindowThreadProcessId(foregroundHwnd, IntPtr.Zero)
                : 0;
            uint currentThreadId = GetCurrentThreadId();

            bool adjuntado = false;
            if (foregroundThreadId != 0 && foregroundThreadId != currentThreadId)
            {
                adjuntado = AttachThreadInput(currentThreadId, foregroundThreadId, true);
            }

            try
            {
                if (adjuntado || foregroundThreadId == currentThreadId || foregroundThreadId == 0)
                {
                    _estadoCapsLock = (GetKeyState(VK_CAPITAL) & 0x0001) != 0;
                }
                else
                {
                    // Respaldo si la ventana activa tiene privilegios elevados (Administrador)
                    _estadoCapsLock = !_estadoCapsLock;
                }
                return _estadoCapsLock;
            }
            finally
            {
                if (adjuntado)
                {
                    AttachThreadInput(currentThreadId, foregroundThreadId, false);
                }
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;

            if (_hookId != IntPtr.Zero)
                UnhookWindowsHookEx(_hookId);

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }

            _eventoMostrarListo?.Dispose();

            if (_ownsMutex)
            {
                _mutex?.ReleaseMutex();
                _mutex?.Dispose();
            }

            base.OnExit(e);
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using Process curProcess = Process.GetCurrentProcess();
            using ProcessModule curModule = curProcess.MainModule!;
            return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int VK_CAPITAL = 0x14;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int nVirtKey);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr lpdwProcessId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, [MarshalAs(UnmanagedType.Bool)] bool fAttach);
    }
}