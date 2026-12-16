using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;

namespace GameOverlay
{
    /// <summary>
    /// Atualização automática pela última release do GitHub. Baixa o .zip, confere o SHA-256 que o GitHub publica,
    /// troca o exe da pasta instalada (um exe em uso pode ser renomeado, só não apagado) e abre a versão nova.
    /// </summary>
    static class Updater
    {
        public const string Repo = "luanwolf/GameOverlay";
        const string Api = "https://api.github.com/repos/" + Repo + "/releases/latest";
        const string Downloads = "https://github.com/" + Repo + "/releases/download/";
        const long MaxZip = 100 << 20;
        public static string Old => Installer.Exe + ".old";
        public static string New => Installer.Exe + ".new";

        public static Version Parse(string tag) => System.Version.TryParse((tag ?? "").TrimStart('v', 'V').Split('+')[0], out var v) ? v : null;

        /// <summary>Deixa o GameOverlay.exe novo pronto ao lado do atual. Devolve a versão, ou null se não há nada novo.</summary>
        public static async Task<Version> Download()
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("GameOverlay-Updater"); // a API do GitHub recusa pedido sem User-Agent
            using var rel = JsonDocument.Parse(await http.GetStringAsync(Api));
            var root = rel.RootElement;
            var latest = Parse(root.GetProperty("tag_name").GetString());
            if (latest == null || latest <= Parse(Installer.Version)) return null;

            var asset = root.GetProperty("assets").EnumerateArray()
                .FirstOrDefault(a => a.GetProperty("name").GetString().EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
            if (asset.ValueKind != JsonValueKind.Object) return null;
            string url = asset.GetProperty("browser_download_url").GetString();
            if (!url.StartsWith(Downloads, StringComparison.Ordinal)) return null; // só baixa de release deste repositório
            // o GitHub publica o SHA-256 de cada arquivo da release; sem ele não dá para saber se o download veio inteiro
            if (!asset.TryGetProperty("digest", out var d) || d.GetString() is not string digest || !digest.StartsWith("sha256:")) return null;

            var zip = await http.GetByteArrayAsync(url);
            if (zip.Length > MaxZip || !HashMatches(zip, digest[7..])) return null;

            using (var archive = new ZipArchive(new MemoryStream(zip)))
            {
                var exe = archive.Entries.FirstOrDefault(e => e.Name.Equals("GameOverlay.exe", StringComparison.OrdinalIgnoreCase));
                if (exe == null) return null;
                File.Delete(New);
                exe.ExtractToFile(New);
            }
            // tem que ser o exe do GameOverlay, na versão anunciada
            var info = FileVersionInfo.GetVersionInfo(New);
            if (info.ProductName != "GameOverlay" || info.CompanyName != Installer.Publisher || Parse(info.ProductVersion) < latest)
            { File.Delete(New); return null; }
            return latest;
        }

        public static bool HashMatches(byte[] data, string sha256) =>
            Convert.ToHexString(SHA256.HashData(data)).Equals(sha256, StringComparison.OrdinalIgnoreCase);

        /// <summary>Troca o exe atual pelo novo. Se der errado no meio, volta o antigo.</summary>
        public static bool Swap()
        {
            try
            {
                if (File.Exists(Old)) File.Delete(Old);
                File.Move(Installer.Exe, Old);
                try { File.Move(New, Installer.Exe); }
                catch { File.Move(Old, Installer.Exe); throw; }
                return true;
            }
            catch (Exception ex) { App.Log("atualizar", ex); return false; }
        }

        /// <summary>Apaga o exe antigo que sobrou da última atualização. True se havia um (o app acabou de ser atualizado).</summary>
        public static bool CleanUp()
        {
            bool had = File.Exists(Old);
            try { if (had) File.Delete(Old); } catch { }
            try { if (File.Exists(New)) File.Delete(New); } catch { }
            return had;
        }
    }
}
