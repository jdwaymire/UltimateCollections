// JsonFile.cs
//
// Reading and writing the plugin's own small JSON files (state.json, history.json, home-rows.json, lists/*.json).
//
// NOTE: the settings page reads these files every few seconds while a run replaces them. On Windows a read and a replace
// at the same moment fail, on either side: the page said "Could not load the status.", and the run could have failed to
// save state.json. Everything is in Emby's one process, so one lock is enough (found 2026-12-17; has a test).

using System.IO;

namespace UltimateCollections.Core
{
    public static class JsonFile
    {
        static readonly object Gate = new object();

        public static string Read(string path)
        {
            lock (Gate)
                return File.ReadAllText(path);
        }

        // Write to a .tmp file and swap it in, so a crash or a full disk halfway through never leaves a half-written
        // file. Losing state.json would mean the plugin no longer knows which collections are its own.
        public static void Write(string path, string text)
        {
            var tmp = path + ".tmp";
            lock (Gate)
            {
                File.WriteAllText(tmp, text);
                if (File.Exists(path))
                    File.Replace(tmp, path, null);
                else
                    File.Move(tmp, path);
            }
        }
    }
}
