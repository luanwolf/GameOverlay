using System;
using System.IO;
using System.Text.Json;

namespace GameOverlay
{
    public class Settings
    {
        // Métricas
        public bool ShowFps { get; set; } = true;
        public bool ShowFrameTime { get; set; } = false;
        public bool ShowGraph { get; set; } = true;     // gráfico do tempo de quadro
        public bool ShowCpuGraph { get; set; } = true;
        public bool ShowGpuGraph { get; set; } = true;
        public bool ShowCpu { get; set; } = true;
        public bool ShowCpuTemp { get; set; } = true;
        public bool ShowGpu { get; set; } = true;
        public bool ShowGpuTemp { get; set; } = true;
        public bool ShowVram { get; set; } = true;
        public bool ShowRam { get; set; } = true;
        public bool ShowBattery { get; set; } = true;
        public bool ShowClock { get; set; } = false;

        // Aparência
        public string Position { get; set; } = "TopLeft"; // TopLeft | TopCenter | TopRight | BottomLeft | BottomCenter | BottomRight
        public bool Vertical { get; set; } = false;
        public string FontFamily { get; set; } = "Consolas";
        public double FontSize { get; set; } = 14;
        public double Opacity { get; set; } = 1.0;
        public double BackgroundOpacity { get; set; } = 0.55;
        public string LabelColor { get; set; } = "#66C0F4";
        public string ValueColor { get; set; } = "#FFFFFF";
        public string BackgroundColor { get; set; } = "#000000";
        public string WarnColor { get; set; } = "#FF5A5A";

        public string Theme { get; set; } = "System"; // System | Light | Dark (janela de configurações)

        // Comportamento
        public bool OverlayEnabled { get; set; } = true;
        public bool OnlyInGames { get; set; } = true;
        public bool AutoDetectGames { get; set; } = true;
        public int IntervalMs { get; set; } = 1000;
        public string Hotkey { get; set; } = "Ctrl+Alt+O"; // mostra ou esconde o overlay na marra; vazio = sem atalho
        public bool StartWithWindows { get; set; } = false;
        public bool StartMinimized { get; set; } = true;
        public bool CloseToTray { get; set; } = true;
        public bool MinimizeToTray { get; set; } = true;

        // Jogos: um por linha, nome do .exe ou trecho do caminho
        public string GameList { get; set; } = "";
        public string ExcludeList { get; set; } =
            "explorer.exe\nchrome.exe\nmsedge.exe\nfirefox.exe\nopera.exe\nbrave.exe\nvlc.exe\nmpc-hc64.exe\nApplicationFrameHost.exe\nsteamwebhelper.exe\nShareX.exe\nGameOverlay.exe";

        public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameOverlay");
        static string FilePath => Path.Combine(Dir, "settings.json");

        public Settings Clone() => JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(this));

        public static Settings Load(string path = null)
        {
            path ??= FilePath;
            try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new Settings(); }
            catch { return new Settings(); } // missing or corrupt file: start from defaults
        }

        public void Save(string path = null)
        {
            path ??= FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp"; // write-then-replace so a crash never leaves a half-written file
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, true);
        }
    }
}
