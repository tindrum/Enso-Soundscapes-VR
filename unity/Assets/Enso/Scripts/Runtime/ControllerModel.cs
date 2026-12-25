// Enso Soundscapes (Unity port) — shows the controller you are holding.
//
// The shape, its picture and the moving buttons come from the headset itself, through
// Valve's Render Models feature, so there is no 3D model in the project and the picture
// matches whatever controllers are in use. glTFast turns the headset's data into Unity
// objects. If the headset offers no model, a plain handle stands in for it.
//
// Based on RenderModelLoader.cs in Valve's Render Model sample, Copyright (c) 2025
// Valve Software, BSD 3-Clause (see Packages/com.valvesoftware.openxr.utils/LICENSE.md).
using System;
using System.Collections.Generic;
using System.Threading;
using GLTFast;
using GLTFast.Logging;
using GLTFast.Materials;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using Valve.OpenXR.Utils;

namespace Enso.UnityApp
{
    public sealed class ControllerModel : MonoBehaviour
    {
        // The optional parts of the glTF format that glTFast can read, as listed in Valve's sample.
        static readonly string[] GltfExtensions =
        {
            "KHR_materials_pbrSpecularGlossiness", "KHR_materials_transmission", "KHR_materials_unlit",
            "KHR_mesh_quantization", "KHR_texture_transform", "KHR_lights_punctual", "EXT_mesh_gpu_instancing",
        };
        const float StandInAfter = 3f;           // seconds in your hand without a model from the headset
        const float LoadSecondsPerFrame = 0.002f; // so that loading doesn't make the picture stutter

        string userPath;
        ValveOpenXRRenderModelFeature feature;
        TimeBudgetPerFrameDeferAgent loadBudget;
        CancellationTokenSource loading;
        ulong modelId, failedId; // 0 for none
        Shown shown;
        GameObject standIn;
        float missing;

        /// <summary>A model that has finished loading.</summary>
        sealed class Shown
        {
            public ValveOpenXRRenderModelFeature.RenderModel Model;
            public GltfImport Gltf;
            public GameObject Root;
            public readonly List<Transform> Parts = new List<Transform>(); // the moving ones; null if not found
            public readonly List<ValveOpenXRRenderModelFeature.ModelNodeState> States = new List<ValveOpenXRRenderModelFeature.ModelNodeState>();
        }

        public static ControllerModel CreateLeft(Transform origin) => Create("Left", ValveOpenXRRenderModelFeature.UserPaths.LeftHand, origin);
        public static ControllerModel CreateRight(Transform origin) => Create("Right", ValveOpenXRRenderModelFeature.UserPaths.RightHand, origin);

        static ControllerModel Create(string name, string userPath, Transform origin)
        {
            var go = new GameObject(name + " Controller");
            go.transform.SetParent(origin, false);
            var c = go.AddComponent<ControllerModel>();
            c.userPath = userPath;
            c.standIn = StandIn(name, origin);
            c.loadBudget = go.AddComponent<TimeBudgetPerFrameDeferAgent>();
            // It wants a fraction of a frame, and counts 30 frames a second when no rate is set.
            c.loadBudget.SetFrameBudget(LoadSecondsPerFrame * (Application.targetFrameRate > 0 ? Application.targetFrameRate : 30));
            var settings = OpenXRSettings.Instance;
            var feature = settings != null ? settings.GetFeature<ValveOpenXRRenderModelFeature>() : null;
            if (feature != null && feature.enabled)
            {
                c.feature = feature;
                feature.RenderModelsChanged += c.OnModelsChanged;
                c.OnModelsChanged();
            }
            return c;
        }

        void OnDestroy()
        {
            if (feature != null) feature.RenderModelsChanged -= OnModelsChanged;
            Unload();
        }

        /// <summary>Follow the controller. Call every frame, after its pointer is up to date.</summary>
        public void Tick(Pointer p)
        {
            bool located = shown != null && feature.TryLocateRenderModel(shown.Model, out Pose pose) && Place(pose);
            if (shown != null) SetActive(shown.Root, located);

            missing = p.Tracked && !located ? missing + Time.unscaledDeltaTime : 0;
            bool useStandIn = missing > StandInAfter;
            if (useStandIn && !standIn.activeSelf)
                Debug.LogWarning("[Enso] No controller model for " + userPath + ", so a plain handle is shown. Render models: " +
                    (feature == null ? "feature is off" : !feature.IsAvailable ? "not supported by this headset software" :
                     shown != null ? "loaded, but its position is unknown" : loading != null ? "still loading" :
                     failedId != 0 ? "failed to load" : "none offered"));
            SetActive(standIn, useStandIn);
            if (useStandIn) standIn.transform.SetPositionAndRotation(p.Origin, Quaternion.LookRotation(p.Direction));
        }

        bool Place(Pose pose)
        {
            transform.localPosition = pose.position;
            transform.localRotation = pose.rotation;
            if (feature.GetRenderModelStates(shown.Model, shown.States))
                for (int i = 0; i < shown.Parts.Count; i++)
                {
                    var part = shown.Parts[i];
                    if (part == null) continue;
                    var s = shown.States[i];
                    SetActive(part.gameObject, s.Visible);
                    // glTFast mirrors X where OpenXR mirrors Z: half a turn apart, like the root (see Load).
                    part.localPosition = new Vector3(-s.Position.x, s.Position.y, -s.Position.z);
                    part.localRotation = new Quaternion(-s.Rotation.x, s.Rotation.y, -s.Rotation.z, s.Rotation.w);
                }
            return true;
        }

        static void SetActive(GameObject go, bool on)
        {
            if (go.activeSelf != on) go.SetActive(on);
        }

        // ---------------- loading ----------------

        /// <summary>The headset offers a different set of models, or VR started or stopped.</summary>
        void OnModelsChanged()
        {
            ulong offered = 0;
            if (feature.IsAvailable) feature.TryGetRenderModelId(userPath, GltfExtensions, out offered);
            else failedId = 0; // the next session may use the same number for a good model
            if (modelId != 0 && (offered != modelId || (shown != null && !shown.Model.IsValid))) Unload();
            if (modelId == 0 && offered != 0 && offered != failedId && feature.IsSessionRunning) Load(offered);
        }

        async void Load(ulong id)
        {
            var cancel = new CancellationTokenSource();
            loading = cancel;
            modelId = id;
            var s = new Shown();
            bool ok = false;
            try
            {
                s.Model = await feature.CreateRenderModelAsync(id, GltfExtensions, cancel.Token);
                if (s.Model != null && !cancel.IsCancellationRequested)
                {
                    s.Gltf = new GltfImport(null, loadBudget, new ControllerMaterials(), new ConsoleLogger());
                    ok = await s.Gltf.Load(s.Model.GlbData, null, null, cancel.Token) && !cancel.IsCancellationRequested;
                }
                if (ok)
                {
                    s.Model.ReleaseGlbData();
                    s.Root = new GameObject("Model");
                    s.Root.SetActive(false);
                    s.Root.transform.SetParent(transform, false);
                    s.Root.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    var nodes = new Nodes(s.Gltf, s.Root.transform);
                    ok = await s.Gltf.InstantiateSceneAsync(nodes, s.Gltf.DefaultSceneIndex ?? 0, cancel.Token) && !cancel.IsCancellationRequested;
                    if (ok)
                        foreach (var name in s.Model.AnimatableNodeNames)
                        {
                            s.Parts.Add(nodes.Find(name));
                            s.States.Add(new ValveOpenXRRenderModelFeature.ModelNodeState());
                        }
                }
            }
            catch (OperationCanceledException) { ok = false; }
            catch (Exception e) { ok = false; Debug.LogException(e); }

            if (ok) shown = s;
            else Discard(s);
            // If this load was cancelled, another may have started since: leave its state alone.
            if (loading == cancel)
            {
                loading = null;
                if (!ok)
                {
                    modelId = 0;
                    if (feature.IsSessionRunning) failedId = id; // otherwise it is tried again when VR resumes
                }
            }
            cancel.Dispose();
        }

        void Unload()
        {
            if (loading != null) loading.Cancel(); // Load then cleans up after itself
            loading = null;
            if (shown != null) Discard(shown);
            shown = null;
            modelId = 0;
        }

        void Discard(Shown s)
        {
            if (s.Root != null) Destroy(s.Root);
            s.Gltf?.Dispose();
            if (s.Model != null) feature.DestroyRenderModel(s.Model);
        }

        /// <summary>Builds the objects, and remembers which is which: names in the hierarchy can be changed or repeated.</summary>
        sealed class Nodes : GameObjectInstantiator
        {
            readonly GltfImport gltf;

            public Nodes(GltfImport gltf, Transform parent) : base(gltf, parent, null,
                new InstantiationSettings { Mask = ComponentType.Mesh, SceneObjectCreation = SceneObjectCreation.Never }) => this.gltf = gltf;

            public Transform Find(string name)
            {
                var all = gltf.GetSourceRoot().Nodes;
                for (int i = 0; i < all.Count; i++)
                    if (all[i].name == name && m_Nodes.TryGetValue((uint)i, out var go)) return go.transform;
                Debug.LogWarning("[Enso] The controller model has no part called " + name + ".");
                return null;
            }
        }

        // ---------------- looks ----------------

        /// <summary>
        /// Uses Enso's own shader instead of glTFast's. Theirs need Unity lights, which this scene doesn't have,
        /// and variants that a build strips unless it is told about them.
        /// </summary>
        sealed class ControllerMaterials : MaterialGenerator
        {
            protected override Material GenerateDefaultMaterial(bool pointsSupport = false) => NewMaterial(Color.gray);

            public override Material GenerateMaterial(GLTFast.Schema.MaterialBase source, IGltfReadable gltf, bool pointsSupport = false)
            {
                var m = NewMaterial(Color.white);
                m.name = source.name;
                if (source.doubleSided) m.SetFloat(MaterialProperty.CullMode, 0);
                var alpha = source.GetAlphaMode();
                if (alpha != GLTFast.Schema.MaterialBase.AlphaMode.Opaque)
                    m.SetFloat(MaterialProperty.AlphaCutoff, alpha == GLTFast.Schema.MaterialBase.AlphaMode.Mask ? source.alphaCutoff : 0.5f);

                var pbr = source.PbrMetallicRoughness;
                var specular = source.Extensions?.KHR_materials_pbrSpecularGlossiness;
                if (specular != null) m.SetColor(MaterialProperty.BaseColor, specular.DiffuseColor.gamma);
                else if (pbr != null) m.SetColor(MaterialProperty.BaseColor, pbr.BaseColor.gamma);
                TrySetTexture(specular != null ? specular.diffuseTexture : pbr?.BaseColorTexture, m, gltf, MaterialProperty.BaseColorTexture,
                    MaterialProperty.BaseColorTextureScaleTransform, MaterialProperty.BaseColorTextureRotation, MaterialProperty.BaseColorTextureTexCoord);

                m.SetColor(MaterialProperty.EmissiveFactor, source.Emissive);
                TrySetTexture(source.EmissiveTexture, m, gltf, MaterialProperty.EmissiveTexture,
                    MaterialProperty.EmissiveTextureScaleTransform, MaterialProperty.EmissiveTextureRotation, MaterialProperty.EmissiveTextureTexCoord);
                return m;
            }
        }

        static Material NewMaterial(Color color)
        {
            var template = Resources.Load<Material>("EnsoMaterials/EnsoController");
            var m = template != null ? new Material(template) : new Material(Shader.Find("Enso/Controller"));
            m.SetColor(MaterialProperty.BaseColor, color);
            return m;
        }

        /// <summary>A handle and a head, just behind where the ray starts.</summary>
        static GameObject StandIn(string name, Transform origin)
        {
            var root = new GameObject(name + " Stand-in Controller");
            root.SetActive(false);
            root.transform.SetParent(origin, false);
            var mat = NewMaterial(new Color(0.35f, 0.37f, 0.42f));
            Part(PrimitiveType.Sphere, new Vector3(0, -0.008f, -0.03f), Quaternion.identity, new Vector3(0.05f, 0.035f, 0.06f));
            Part(PrimitiveType.Capsule, new Vector3(0, -0.045f, -0.08f), Quaternion.Euler(55, 0, 0), new Vector3(0.032f, 0.055f, 0.032f));
            return root;

            void Part(PrimitiveType type, Vector3 pos, Quaternion rot, Vector3 size)
            {
                var go = GameObject.CreatePrimitive(type);
                Destroy(go.GetComponent<Collider>()); // the ray must not hit your own controller
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = rot;
                go.transform.localScale = size;
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }
    }
}
