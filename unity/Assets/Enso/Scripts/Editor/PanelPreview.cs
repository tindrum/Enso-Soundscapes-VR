// Enso Soundscapes (Unity port) — shows the pop-out panels in the scene while you edit it, with
// their buttons, as they are when the app runs. What is made for this is never saved: it is made
// again whenever the scene opens or a setting of a panel changes. The panels' own objects, their
// settings and whatever else you put inside them are part of the scene as usual.
using System.Collections.Generic;
using Enso.UnityApp;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Enso.EditorTools
{
    [InitializeOnLoad]
    static class PanelPreview
    {
        static readonly HashSet<PopOutPanel> edited = new HashSet<PopOutPanel>();
        static readonly Dictionary<PopOutPanel, List<Material>> materials = new Dictionary<PopOutPanel, List<Material>>(); // made for each panel alone
        static bool waiting;

        static PanelPreview()
        {
            EditorApplication.hierarchyChanged += Soon; // a scene was opened, or a panel added
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode) RemoveAll();
                if (change == PlayModeStateChange.EnteredEditMode) Soon();
            };
            AssemblyReloadEvents.beforeAssemblyReload += RemoveAll; // or old buttons would stay, without their code
            PopOutPanel.Edited += panel => { edited.Add(panel); Soon(); };
            Soon();
        }

        /// <summary>Unity doesn't allow making or removing objects at every moment, so wait for a good one.</summary>
        static void Soon()
        {
            if (waiting) return;
            waiting = true;
            EditorApplication.delayCall += Refresh;
        }

        static void Refresh()
        {
            waiting = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
            foreach (var panel in InOpenScenes())
            {
                // A duplicate of a panel comes with the original's parts, and needs its own.
                bool there = materials.ContainsKey(panel) && panel.transform.Find(PopOutPanel.BuiltName) != null;
                if (there && !edited.Contains(panel)) continue;
                Remove(panel);
                panel.Build();
                foreach (var part in panel.transform.Find(PopOutPanel.BuiltName).GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = HideFlags.DontSave;
                materials[panel] = OwnMaterials(panel);
                foreach (var material in materials[panel]) material.hideFlags = HideFlags.HideAndDontSave;
            }
            edited.Clear();
        }

        static void RemoveAll()
        {
            if (Application.isPlaying) return;
            foreach (var panel in InOpenScenes()) Remove(panel);
        }

        static void Remove(PopOutPanel panel)
        {
            panel.RemoveBuilt();
            if (!materials.TryGetValue(panel, out var old)) return;
            foreach (var material in old) if (material != null) Object.DestroyImmediate(material);
            materials.Remove(panel);
        }

        /// <summary>All but the lettering's, which every panel shares.</summary>
        static List<Material> OwnMaterials(PopOutPanel panel)
        {
            var found = new List<Material>();
            foreach (var part in panel.transform.Find(PopOutPanel.BuiltName).GetComponentsInChildren<MeshRenderer>(true))
                if (part.GetComponent<TextMesh>() == null && part.sharedMaterial != null && !EditorUtility.IsPersistent(part.sharedMaterial)) found.Add(part.sharedMaterial);
            return found;
        }

        static List<PopOutPanel> InOpenScenes()
        {
            var found = new List<PopOutPanel>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded) found.AddRange(In(scene));
            }
            return found;
        }

        static List<PopOutPanel> In(Scene scene)
        {
            var found = new List<PopOutPanel>();
            foreach (var root in scene.GetRootGameObjects()) found.AddRange(root.GetComponentsInChildren<PopOutPanel>(true));
            return found;
        }

        /// <summary>Keeps the preview out of the APK and the PC build.</summary>
        sealed class KeepOutOfBuilds : IProcessSceneWithReport
        {
            public int callbackOrder => 0;
            public void OnProcessScene(Scene scene, BuildReport report)
            {
                foreach (var panel in In(scene)) panel.RemoveBuilt();
            }
        }
    }
}
