// Enso Soundscapes (Unity port): stamps the latest pull request number on the app icon.
// Runs by itself during every Android build. It draws the art with a "#12" badge and puts
// that in the generated Gradle project, so nothing in the Unity project changes and there is
// nothing to commit. The art is Assets/Enso/Resources/Icons/icon-1024.png, or the placeholder
// AppIcon/app-icon.png if that's missing. Frame Control builds the Steam poster from the APK's icon.
//
//   #12     the newest merged pull request in this copy of the code
//   #12+3   the same, plus 3 commits made after it
//   #?      Git couldn't be read, so the number is unknown
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Enso.EditorTools
{
    public class AppIconStamp : IPostGenerateGradleAndroidProject
    {
        const int Size = 512;
        const string Glyphs = "0123456789#+?"; // cells of AppIcon/digits.png, left to right

        // Read straight from the files, so Unity's import settings for them don't matter.
        const string ArtFile = "Assets/Enso/Resources/Icons/icon-1024.png";
        const string PlaceholderFile = "AppIcon/app-icon.png";
        const string DigitsFile = "AppIcon/digits.png";

        static string ProjectDir => Path.GetDirectoryName(Application.dataPath);

        public int callbackOrder => 100;

        /// <param name="path">The generated project's unityLibrary folder; the app itself is in "launcher" beside it.</param>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string label = BuildLabel();
            var modules = new[] { Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path).TrimEnd('/', '\\')), "launcher"), path };
            int replaced = ReplaceIcons(modules, DrawIcon(label));
            if (replaced == 0) Debug.LogError("[Enso] No app icon found in the Android build, so " + label + " was not added to it.");
            else Debug.Log("[Enso] App icon stamped " + label);
        }

        [MenuItem("Enso/Preview App Icon", priority = 20)]
        public static void Preview()
        {
            string label = BuildLabel();
            string file = Path.Combine(ProjectDir, "Temp", "app-icon-preview.png");
            File.WriteAllBytes(file, DrawIcon(label));
            Debug.Log("[Enso] A build made now would be stamped " + label);
            EditorUtility.OpenWithDefaultApp(file);
        }

        /// Swaps every version of the icons the manifests name (adaptive and per-density) for one PNG.
        static int ReplaceIcons(string[] modules, byte[] png)
        {
            var icons = new HashSet<string>();
            foreach (var module in modules)
            {
                string manifest = Path.Combine(module, "src", "main", "AndroidManifest.xml");
                if (!File.Exists(manifest)) continue;
                foreach (Match m in Regex.Matches(File.ReadAllText(manifest), "android:(?:icon|roundIcon)\\s*=\\s*\"@(mipmap|drawable)/(\\w+)\""))
                    icons.Add(m.Groups[1].Value + "/" + m.Groups[2].Value);
            }
            foreach (var icon in icons)
            {
                string type = icon.Split('/')[0], name = icon.Split('/')[1];
                foreach (var module in modules)
                {
                    string res = Path.Combine(module, "src", "main", "res");
                    if (!Directory.Exists(res)) continue;
                    foreach (var dir in Directory.GetDirectories(res, type + "*"))
                        foreach (var file in Directory.GetFiles(dir, name + ".*"))
                            File.Delete(file);
                }
                string target = Path.Combine(modules[0], "src", "main", "res", type + "-xxxhdpi");
                Directory.CreateDirectory(target);
                File.WriteAllBytes(Path.Combine(target, name + ".png"), png);
            }
            return icons.Count;
        }

        // ---- which version is this? ----

        static string BuildLabel()
        {
            string log = Git("log -n 5000 --format=\"%H %s\"");
            if (log == null) return "#?";
            foreach (var line in log.Split('\n'))
            {
                int space = line.IndexOf(' ');
                if (space < 0) continue;
                // GitHub's two merge styles: "Merge pull request #12 from ..." and "Title (#12)"
                var m = Regex.Match(line.Substring(space + 1).Trim(), @"^Merge pull request #(\d+) |\(#(\d+)\)$");
                if (!m.Success) continue;
                string number = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                string later = Git("rev-list --count --no-merges " + line.Substring(0, space) + "..HEAD");
                if (later == null) return "#" + number + "+?";
                return "#" + number + (later.Trim() == "0" ? "" : "+" + later.Trim());
            }
            return "#?";
        }

        static string Git(string arguments)
        {
            foreach (var git in GitPrograms())
            {
                try
                {
                    var info = new ProcessStartInfo(git, arguments)
                    {
                        WorkingDirectory = ProjectDir,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        StandardOutputEncoding = System.Text.Encoding.UTF8,
                    };
                    using (var process = Process.Start(info))
                    {
                        string output = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();
                        if (process.ExitCode == 0) return output;
                    }
                }
                catch (Exception) { } // not installed there: try the next one
            }
            Debug.LogWarning("[Enso] Couldn't read the pull request number from Git.");
            return null;
        }

        static IEnumerable<string> GitPrograms()
        {
            yield return "git";
            if (Application.platform != RuntimePlatform.WindowsEditor) yield break;
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Git", "cmd", "git.exe");
            // GitHub Desktop has its own copy, in a folder named after its version.
            string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GitHubDesktop");
            if (!Directory.Exists(desktop)) yield break;
            foreach (var app in Directory.GetDirectories(desktop, "app-*").OrderByDescending(Directory.GetLastWriteTimeUtc))
                yield return Path.Combine(app, "resources", "app", "git", "cmd", "git.exe");
        }

        // ---- drawing (pixel rows run bottom to top, as in Unity textures) ----

        static byte[] DrawIcon(string label)
        {
            var pixels = LoadArt();
            int digitsW, digitsH;
            var digits = Load(DigitsFile, out digitsW, out digitsH);
            if (digits != null) DrawBadge(pixels, label, digits, digitsW, digitsH);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            var png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            return png;
        }

        static Color32[] Load(string file, out int width, out int height)
        {
            width = height = 0;
            string path = Path.Combine(ProjectDir, file);
            if (!File.Exists(path)) { Debug.LogWarning("[Enso] Missing " + path); return null; }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color32[] pixels = null;
            if (tex.LoadImage(File.ReadAllBytes(path)))
            {
                width = tex.width; height = tex.height;
                pixels = tex.GetPixels32();
            }
            else Debug.LogWarning("[Enso] Couldn't read " + path);
            UnityEngine.Object.DestroyImmediate(tex);
            return pixels;
        }

        /// The art, cropped to a centered square and resized.
        static Color32[] LoadArt()
        {
            int w, h;
            var art = Load(ArtFile, out w, out h) ?? Load(PlaceholderFile, out w, out h);
            var result = new Color32[Size * Size];
            int side = Mathf.Min(w, h);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    result[y * Size + x] = art == null ? new Color32(38, 58, 92, 255)
                        : Average(art, w, (w - side) / 2, (h - side) / 2, side, x, y);
            return result;
        }

        static Color32 Average(Color32[] src, int w, int left, int bottom, int side, int x, int y)
        {
            int x0 = x * side / Size, x1 = Mathf.Max(x0 + 1, (x + 1) * side / Size);
            int y0 = y * side / Size, y1 = Mathf.Max(y0 + 1, (y + 1) * side / Size);
            long r = 0, g = 0, b = 0, a = 0;
            for (int sy = y0; sy < y1; sy++)
                for (int sx = x0; sx < x1; sx++)
                {
                    var c = src[(bottom + sy) * w + left + sx];
                    r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                }
            if (a == 0) return new Color32(0, 0, 0, 0);
            return new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / ((x1 - x0) * (y1 - y0))));
        }

        /// A dark rounded badge with the label in white, centered near the bottom.
        static void DrawBadge(Color32[] pixels, string label, Color32[] digits, int digitsW, int digitsH)
        {
            int cellW = digitsW / Glyphs.Length;
            float textH = Size * 0.21f, charW = textH * cellW / digitsH;
            float maxW = Size * 0.8f;
            if (charW * label.Length > maxW) { textH *= maxW / (charW * label.Length); charW = maxW / label.Length; }

            float halfH = Size * 0.13f, halfW = Mathf.Max(halfH, charW * label.Length / 2 + Size * 0.05f);
            float cx = Size / 2f, cy = Size * 0.05f + halfH;
            float textLeft = cx - charW * label.Length / 2, textBottom = cy - textH / 2;

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float dx = Mathf.Max(0, Mathf.Abs(px - cx) - (halfW - halfH)), dy = py - cy;
                    float inside = Mathf.Clamp01(halfH - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    if (inside <= 0) continue;
                    int i = y * Size + x;
                    pixels[i] = Over(pixels[i], new Color32(10, 14, 24, 255), inside * 0.88f);

                    float u = (px - textLeft) / charW, v = (py - textBottom) / textH;
                    if (u < 0 || u >= label.Length || v < 0 || v >= 1) continue;
                    int glyph = Glyphs.IndexOf(label[(int)u]);
                    if (glyph < 0) continue;
                    float alpha = SampleAlpha(digits, digitsW, digitsH, (glyph + u - (int)u) * cellW, v * digitsH);
                    pixels[i] = Over(pixels[i], new Color32(255, 255, 255, 255), alpha);
                }
        }

        static float SampleAlpha(Color32[] src, int w, int h, float x, float y)
        {
            x -= 0.5f; y -= 0.5f;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            Func<int, int, float> at = (ix, iy) => src[Mathf.Clamp(iy, 0, h - 1) * w + Mathf.Clamp(ix, 0, w - 1)].a / 255f;
            return Mathf.Lerp(Mathf.Lerp(at(x0, y0), at(x0 + 1, y0), fx), Mathf.Lerp(at(x0, y0 + 1), at(x0 + 1, y0 + 1), fx), fy);
        }

        static Color32 Over(Color32 under, Color32 over, float alpha)
        {
            float a = alpha + under.a / 255f * (1 - alpha);
            if (a <= 0) return new Color32(0, 0, 0, 0);
            Func<byte, byte, byte> mix = (u, o) => (byte)Mathf.RoundToInt((o * alpha + u * (under.a / 255f) * (1 - alpha)) / a);
            return new Color32(mix(under.r, over.r), mix(under.g, over.g), mix(under.b, over.b), (byte)Mathf.RoundToInt(a * 255));
        }
    }
}
