// Enso Soundscapes (Unity port) — marks the Android build as a VR app.
// With the Meta Quest features off (as Valve asks for the Steam Frame), the
// manifest may not say anywhere that this is a VR app, so tools that sort
// Android apps into "flat" and "VR" can take it for a flat one.
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace Enso.EditorTools
{
    public sealed class EnsoAndroidManifest : IPostGenerateGradleAndroidProject
    {
        const string AndroidNs = "http://schemas.android.com/apk/res/android";

        // Khronos' standard VR category, and the older one that Quest apps use.
        static readonly string[] VrCategories =
        {
            "org.khronos.openxr.intent.category.IMMERSIVE_HMD",
            "com.oculus.intent.category.VR"
        };

        // Run after Unity's own XR packages have edited the manifest.
        public int callbackOrder => 10000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var doc = new XmlDocument { PreserveWhitespace = true };
            if (File.Exists(file)) doc.Load(file);
            if (MarkAsVr(doc)) doc.Save(file);
            else UnityEngine.Debug.LogWarning("[Enso] No launcher activity found in " + file + ", so the APK isn't marked as a VR app.");
        }

        /// <summary>Adds the VR entries that are missing. False if there is no activity to add them to.</summary>
        public static bool MarkAsVr(XmlDocument doc)
        {
            bool found = false;
            foreach (XmlElement filter in doc.SelectNodes("/manifest/application/activity/intent-filter"))
            {
                if (!Has(filter, "action", "android.intent.action.MAIN") ||
                    !Has(filter, "category", "android.intent.category.LAUNCHER")) continue;
                found = true;
                foreach (string category in VrCategories)
                    if (!Has(filter, "category", category)) Add(filter, "category", category);
            }
            const string headTracking = "android.hardware.vr.headtracking";
            if (found && !Has(doc.DocumentElement, "uses-feature", headTracking))
                Add(doc.DocumentElement, "uses-feature", headTracking).SetAttribute("required", AndroidNs, "false");
            return found;
        }

        static bool Has(XmlElement parent, string element, string name)
        {
            foreach (XmlNode child in parent.ChildNodes)
                if (child is XmlElement e && e.Name == element && e.GetAttribute("name", AndroidNs) == name) return true;
            return false;
        }

        static XmlElement Add(XmlElement parent, string element, string name)
        {
            var e = parent.OwnerDocument.CreateElement(element);
            e.SetAttribute("name", AndroidNs, name);
            parent.AppendChild(e);
            return e;
        }
    }
}
