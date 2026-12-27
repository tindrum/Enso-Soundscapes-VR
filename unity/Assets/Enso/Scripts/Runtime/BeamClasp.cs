// Enso Soundscapes (Unity port) — filaments that leap from the energy beam to a planet that
// gets close. They land on its front, spread out over it, and hold it back until it is
// crushed. OrbitModel decides when. The shape and crackle are in EnsoBeamClasp.shader.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class BeamClasp
    {
        const int Filaments = 14, Steps = 36;
        /// <summary>In degrees from the middle of the planet's front: the nearest and farthest that they land, and how far they creep just before it is crushed.</summary>
        const float LandFrom = 10f, LandTo = 20f, Creep = 38f;

        readonly GameObject[] shapes; // one for each ring
        readonly Material[] mats;
        readonly Mesh mesh;

        public BeamClasp(Transform rings, int count)
        {
            shapes = new GameObject[count];
            mats = new Material[count];
            var shader = Resources.Load<Shader>("EnsoBeamClasp");
            if (shader == null) { Debug.LogWarning("[Enso] EnsoBeamClasp shader not found, so the beam won't reach for the planets."); return; }
            mesh = EnergyBeams.FilamentMesh(Filaments, Steps);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (OrbitModel.OuterRadius * 2f + 2f)); // the shader puts them anywhere on the rings
            for (int i = 0; i < count; i++)
            {
                mats[i] = new Material(shader);
                mats[i].SetVector("_Along", OrbitModel.PointAt(OrbitModel.StartAngle, 1f));
                mats[i].SetVector("_Land", new Vector4(LandFrom, LandTo, Creep, 0) * Mathf.Deg2Rad);
                shapes[i] = new GameObject("Beam Clasp " + (i + 1));
                shapes[i].transform.SetParent(rings, false);
                shapes[i].AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = shapes[i].AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats[i];
                mr.sortingOrder = 3; // over the planet's glow
                shapes[i].SetActive(false);
            }
        }

        public void Show(OrbitModel model)
        {
            for (int i = 0; i < shapes.Length; i++)
            {
                if (shapes[i] == null) return;
                var r = model.Rings[i];
                float clasp = r.Muted ? 0f : r.Clasp * r.Shown;
                bool on = clasp > 0.01f;
                if (shapes[i].activeSelf != on) shapes[i].SetActive(on);
                if (!on) continue;
                Vector4 orb = r.ClaspAt;
                orb.w = r.ClaspRadius;
                mats[i].SetVector("_Orb", orb);
                mats[i].SetFloat("_Clasp", clasp);
                mats[i].SetFloat("_Clock", model.Clock * Photosensitive.Pace);
            }
        }

        public void Dispose()
        {
            if (mesh != null) Object.Destroy(mesh);
            foreach (var m in mats) if (m != null) Object.Destroy(m);
        }
    }
}
