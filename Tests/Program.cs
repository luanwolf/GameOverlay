using System;
using System.IO;
using GameOverlay;

int fails = 0;
void Check(bool ok, string name) { Console.WriteLine((ok ? "ok   " : "FAIL ") + name); if (!ok) fails++; }

var s = new Settings();
Check(GameDetector.IsGame(@"D:\Steam\steamapps\common\Elden Ring\eldenring.exe", false, false, s), "steam path is a game");
Check(GameDetector.IsGame(@"C:\Games\Random\game.exe", true, true, s), "fullscreen + presenting is a game");
Check(!GameDetector.IsGame(@"C:\Games\Random\game.exe", true, false, s), "fullscreen but not presenting is not");
Check(!GameDetector.IsGame(@"C:\Program Files\Google\Chrome\chrome.exe", true, true, s), "fullscreen browser excluded");
Check(!GameDetector.IsGame(null, true, true, s), "unknown process is not");
s.GameList = "  MyGame.exe \n";
Check(GameDetector.IsGame(@"C:\x\mygame.exe", false, false, s), "manual list, case/space insensitive");
s.AutoDetectGames = false;
Check(!GameDetector.IsGame(@"D:\Steam\steamapps\common\X\x.exe", true, true, s), "auto-detect off ignores heuristics");

var file = Path.Combine(Path.GetTempPath(), "go-test-settings.json");
s.FontSize = 21; s.Save(file);
Check(Settings.Load(file).FontSize == 21, "settings round-trip");
File.WriteAllText(file, "{ broken");
Check(Settings.Load(file).ShowFps, "corrupt settings fall back to defaults");
File.Delete(file);

return fails;
