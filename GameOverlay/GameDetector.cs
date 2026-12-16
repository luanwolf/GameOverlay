using System.IO;
using System.Linq;

namespace GameOverlay
{
    public static class GameDetector
    {
        // Pastas de instalação das lojas/launchers mais comuns
        static readonly string[] LauncherDirs =
        {
            @"\steamapps\common\", @"\epic games\", @"\gog galaxy\games\", @"\gog games\",
            @"\xboxgames\", @"\riot games\", @"\ubisoft game launcher\games\",
            @"\ea games\", @"\electronic arts\", @"\battle.net\", @"\rockstar games\", @"\amazon games\library\",
        };

        /// <param name="coversMonitor">a janela ocupa o monitor inteiro (tela cheia / sem bordas)</param>
        /// <param name="presenting">o processo está enviando frames (visto pelo ETW)</param>
        public static bool IsGame(string path, bool coversMonitor, bool presenting, Settings s)
        {
            if (string.IsNullOrEmpty(path)) return false;
            var p = path.ToLowerInvariant();
            var exe = Path.GetFileName(p);
            if (Matches(s.ExcludeList, p, exe)) return false;
            if (Matches(s.GameList, p, exe)) return true;
            if (!s.AutoDetectGames) return false;
            if (LauncherDirs.Any(d => p.Contains(d))) return true;
            return coversMonitor && presenting;
        }

        static bool Matches(string list, string path, string exe) =>
            (list ?? "").Split('\n')
                .Select(x => x.Trim().ToLowerInvariant())
                .Any(x => x.Length > 0 && (x == exe || path.Contains(x)));
    }
}
