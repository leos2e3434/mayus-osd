# Mayus OSD

![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square&logo=windows)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)
![UI](https://img.shields.io/badge/UI-WPF%20Vector-111111?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-2ea44f?style=flat-square)

Indicador visual en pantalla (**OSD**) minimalista, ligero y personalizable para **Bloq Mayús** (`ABC` / `abc`) en Windows, desarrollado en **C# / WPF (.NET 10)**.

[https://github.com/user-attachments/assets/8b96855f-bf5b-433a-8026-d715841006c1](https://github.com/user-attachments/assets/8b96855f-bf5b-433a-8026-d715841006c1)

---

## Características principales

- **Renderizado vectorial nítido:** Indicador dibujado con vectores nativos sin pixeleo y animaciones fluidas de entrada y salida.
- **Respuesta instantánea:** Hook de teclado de bajo nivel (`WH_KEYBOARD_LL`) que detecta cada pulsación al instante sin desincronizarse al escribir rápido.
- **Soporte multimonitor y DPI-aware:** Detecta las pantallas conectadas y ajusta su posición respetando la escala individual de cada monitor.
- **Modo Gaming inteligente:** Pausa automáticamente el indicador cuando detecta un videojuego o aplicación en pantalla completa.
- **Portable y sin dependencias:** Ejecutable único autocontenido (`mayus.exe`); funciona con doble clic sin requerir instalación previa de .NET.
- **Personalización desde la bandeja del sistema (*System Tray*):**
  - Selección de posición en pantalla (6 ubicaciones disponibles).
  - Ajuste de duración visible y opacidad del fondo.
  - Retroalimentación sonora opcional al alternar estado.
  - Inicio automático junto con Windows.

---

## Descarga e instalación

1. Entra a la sección [**Releases**](../../releases/latest) y descarga **`mayus.exe`**.
2. Ejecuta el archivo con doble clic; aparecerá una tarjeta de confirmación en la esquina inferior derecha indicando que el indicador ya está activo.
3. Haz clic en el ícono de **Mayus OSD** junto al reloj de Windows para abrir el panel de configuración.

> **Nota sobre Windows Defender SmartScreen:** Al tratarse de un ejecutable independiente sin firma comercial, Windows puede mostrar el aviso *"Windows protegió su PC"* la primera vez que lo abras. Haz clic en **Más información** → **Ejecutar de todas formas**.

---

## Compilación desde el código fuente

### Requisitos
- Windows 10 / 11 (x64)
- Visual Studio 2022 o 2026 con la carga de trabajo **Desarrollo de escritorio de .NET**
- SDK de **.NET 10.0**

### Pasos
1. Clona el repositorio:
   ```bash
   git clone https://github.com/leos2e3434/mayus-osd.git
   ```
2. Abre la solución **`Caps.slnx`** en Visual Studio.
3. Selecciona la configuración **`Release`** (`win-x64`) para compilar o generar el ejecutable autocontenido.

---

## Licencia

Este proyecto se distribuye bajo la licencia **MIT**. Consulta el archivo [LICENSE.txt](LICENSE.txt) para más detalles.
