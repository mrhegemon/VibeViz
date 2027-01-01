using System;
using System.Collections.Generic;
using System.Globalization;

namespace XrMusicViz.Core
{
    /// <summary>One bar in the browser's v1 link format. No audio, paths or performance data.</summary>
    public readonly struct BeatLink
    {
        const string Player = "https://lab.liambroza.com/VibeViz/play.html";
        const int Pulsar = 1;
        public const int MaxLength = 2048;

        // The web renderer calls the Mandelbulb scene "Mandelbulb Halo".
        static readonly string[] SceneIds = { "chandelier", "pulsar", "mobius", "laser", "crown", "vinyl",
            "radar", "totem", "ducks", "mandel", "marble", "meadow" };
        static readonly string[] SceneNames = { "Phosphor Chandelier", "Pulsar Ridge", "Mobius Ridge",
            "Laser Hall", "Crown Bars", "Vinyl Grooves", "Radar Sweep", "Spectral Totem", "Wave Ducks",
            "Mandelbulb", "Ink Marble", "Filament Meadow" };
        static readonly string[] Palettes = { "synthwave", "ocean", "ember", "aurora", "okabe-ito", "mono" };
        static readonly string[] Feels = { "calm", "normal", "live" };
        static readonly string[] Grooves = { "house", "synthwave", "breakbeat", "ambient" };

        public readonly BeatPattern Pattern;
        public readonly int Groove, Scale, Palette, Feel;
        public readonly string Scene;

        public BeatLink(BeatPattern pattern, int groove, int scale, string scene, int palette, int feel)
        {
            if ((uint)groove >= Grooves.Length) throw new ArgumentOutOfRangeException(nameof(groove));
            if ((uint)scale >= 4) throw new ArgumentOutOfRangeException(nameof(scale));
            if ((uint)palette >= Palettes.Length) throw new ArgumentOutOfRangeException(nameof(palette));
            if ((uint)feel >= Feels.Length) throw new ArgumentOutOfRangeException(nameof(feel));
            Pattern = pattern;
            Groove = groove;
            Scale = scale;
            Scene = scene;
            Palette = palette;
            Feel = feel;
        }

        public static bool SupportsScene(string scene) => Array.IndexOf(SceneNames, scene) >= 0;

        /// <summary>Native-only scenes use Pulsar Ridge in the browser. Leave the native selection intact.</summary>
        public string ToUrl()
        {
            int scene = Array.IndexOf(SceneNames, Scene);
            // Each lane is written as four hex digits in kick, snare, hi-hat, bass order.
            // The first lane occupies the low word of the native ulong, not the high word.
            string masks = "";
            for (int i = 0; i < BeatPattern.Lanes; i++)
            {
                ulong lane = (Pattern.Bits >> (i * BeatPattern.Steps)) & 0xffff;
                masks += lane.ToString("x4", CultureInfo.InvariantCulture);
            }
            return Player + "?scene=" + SceneIds[scene < 0 ? Pulsar : scene] + "&palette=" + Palettes[Palette]
                + "&feel=" + Feels[Feel] + "&groove=" + Grooves[Groove]
                + "&beat=1." + Scale.ToString(CultureInfo.InvariantCulture) + "." + masks;
        }

        static bool IsPlayer(Uri uri)
        {
            if (uri.UserInfo.Length != 0 || (uri.Scheme != "http" && uri.Scheme != "https")) return false;
            if (uri.Host == "localhost" || uri.Host == "127.0.0.1" || uri.Host == "[::1]")
                return uri.AbsolutePath == "/play.html" || uri.AbsolutePath == "/docs/play.html"
                    || uri.AbsolutePath == "/VibeViz/play.html";
            return uri.Scheme == "https" && uri.IsDefaultPort &&
                (uri.Host == "lab.liambroza.com" || uri.Host == "mrhegemon.github.io")
                && uri.AbsolutePath == "/VibeViz/play.html";
        }

        public static bool TryParse(string input, out BeatLink link)
        {
            link = default;
            if (string.IsNullOrWhiteSpace(input) || input.Length > MaxLength) return false;
            if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out var uri)
                || !uri.IsWellFormedOriginalString() || !IsPlayer(uri) || uri.Query.Length < 2) return false;

            var fields = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string pair in uri.Query.Substring(1).Split('&'))
            {
                int eq = pair.IndexOf('=');
                string key = Uri.UnescapeDataString(eq < 0 ? pair : pair.Substring(0, eq));
                if (key == "intensity") key = "feel";
                if (key != "scene" && key != "palette" && key != "feel" && key != "groove" && key != "beat") continue;
                if (eq < 0 || fields.ContainsKey(key)) return false;
                fields.Add(key, Uri.UnescapeDataString(pair.Substring(eq + 1)));
            }

            // A bar needs a tempo and an explicit scale. For partial visual links
            // use a deterministic Calm look, independent of the listener's preferences.
            if (!fields.TryGetValue("beat", out string token) || token.Length != 20
                || token[0] != '1' || token[1] != '.' || token[2] < '0' || token[2] > '3' || token[3] != '.') return false;
            int groove = Index(fields, "groove", Grooves, -1);
            int scene = Index(fields, "scene", SceneIds, Pulsar);
            int palette = Index(fields, "palette", Palettes, 3);
            int feel = Index(fields, "feel", Feels, 0);
            if (groove < 0 || scene < 0 || palette < 0 || feel < 0) return false;

            ulong bits = 0;
            for (int lane = 0; lane < BeatPattern.Lanes; lane++)
            {
                int mask = 0;
                for (int i = 0; i < 4; i++)
                {
                    int digit = "0123456789abcdef".IndexOf(token[4 + lane * 4 + i]);
                    if (digit < 0) return false;
                    mask = (mask << 4) | digit;
                }
                bits |= (ulong)mask << (lane * BeatPattern.Steps);
            }
            link = new BeatLink(BeatPattern.FromBits(bits), groove, token[2] - '0', SceneNames[scene], palette, feel);
            return true;
        }

        static int Index(Dictionary<string, string> fields, string key, string[] names, int fallback)
        {
            return fields.TryGetValue(key, out string value) ? Array.IndexOf(names, value.ToLowerInvariant()) : fallback;
        }
    }
}
