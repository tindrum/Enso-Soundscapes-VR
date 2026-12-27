// Enso Soundscapes (Unity port) — the net that the energy beams make when a planet comes near. The
// beams spread out like the ropes of a hammock, thin threads weave between them, and together they close
// softly round the planet's front and cradle it, until it explodes and blows them apart.
//
// OrbitModel decides when. This hands the planets to the shaders: NetPlace in Energy.cginc is the shape
// of the net, for the beams (EnsoEnergy.shader) as well as for the threads (EnsoBeamNet.shader).
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class BeamNet
    {
        const int Threads = 12, Steps = 72;
        const int Most = 6; // Energy.cginc has room for this many (MostNets there)

        static readonly int OrbsId = Shader.PropertyToID("_NetOrbs"), HoldsId = Shader.PropertyToID("_NetHolds");
        readonly Vector4[] orbs = new Vector4[Most], holds = new Vector4[Most];
        readonly GameObject[] shapes; // one for each ring
        readonly Material[] mats;
        readonly Mesh mesh;

        public BeamNet(Transform rings, int count)
        {
            shapes = new GameObject[count];
            mats = new Material[count];
            Send(); // none yet
            var shader = Resources.Load<Shader>("EnsoBeamNet");
            if (shader == null) { Debug.LogWarning("[Enso] EnsoBeamNet shader not found, so the beams' net has no threads."); return; }
            mesh = EnergyBeams.ThreadMesh(Threads, Steps);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (OrbitModel.OuterRadius * 2f + 2f)); // the shader puts them anywhere on the rings
            for (int i = 0; i < count; i++)
            {
                mats[i] = new Material(shader);
                mats[i].SetVector("_Along", OrbitModel.PointAt(OrbitModel.StartAngle, 1f));
                mats[i].SetFloat("_Net", i);
                shapes[i] = new GameObject("Beam Net " + (i + 1));
                shapes[i].transform.SetParent(rings, false);
                shapes[i].AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = shapes[i].AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats[i];
                mr.sortingOrder = 3; // over the planet's glow
                shapes[i].SetActive(false);
            }
        }

        void Send()
        {
            Shader.SetGlobalVectorArray(OrbsId, orbs);
            Shader.SetGlobalVectorArray(HoldsId, holds);
        }

        public void Show(OrbitModel model)
        {
            for (int i = 0; i < shapes.Length; i++)
            {
                var r = model.Rings[i];
                float open = r.Muted || OrbitArray.Hidden ? 0f : r.NetOpen * r.Shown; // the beams stay in sight when the orbs are hidden, so they mustn't close round nothing
                orbs[i] = new Vector4(r.NetAt.x, r.NetAt.y, r.NetAt.z, r.NetRadius);
                holds[i] = new Vector4(open, r.NetWrap, r.NetBurst, 0);
                if (shapes[i] == null) continue;
                bool on = open > 0.01f;
                if (shapes[i].activeSelf != on) shapes[i].SetActive(on);
                if (on) mats[i].SetFloat("_Clock", model.Clock * Photosensitive.Pace);
            }
            Send();
        }

        public void Dispose()
        {
            if (mesh != null) Object.Destroy(mesh);
            foreach (var m in mats) if (m != null) Object.Destroy(m);
        }
    }
}
