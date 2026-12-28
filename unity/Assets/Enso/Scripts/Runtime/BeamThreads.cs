// Enso Soundscapes (Unity port) — what happens to the energy beams when a planet runs into them. They hang
// still until it touches them. Then it pushes them out of the way, like a peeled egg dropped on a bunch
// of loose threads: they come apart, slide off to all sides of its front, and stretch. A few stiff ones cut into
// it. Then it explodes, and they spring back.
//
// OrbitModel decides when. This hands the planets to the shaders: NetPush in Energy.cginc is how a thread gives way,
// for the beams (EnsoEnergy.shader) as well as for the thin threads that come loose from them (EnsoBeamThreads.shader).
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class BeamThreads
    {
        const int Threads = 16, Cuts = 4; // EnsoBeamThreads.shader knows these too
        const int Steps = 80;
        const int Most = 6; // Energy.cginc has room for this many planets (MostNets there)

        static readonly int OrbsId = Shader.PropertyToID("_NetOrbs"), HoldsId = Shader.PropertyToID("_NetHolds");
        readonly Vector4[] orbs = new Vector4[Most], holds = new Vector4[Most];
        readonly GameObject[] shapes; // one for each ring
        readonly Material[] mats;
        readonly Mesh mesh;

        public BeamThreads(Transform rings, int count)
        {
            shapes = new GameObject[count];
            mats = new Material[count];
            Send(); // no planets yet
            var shader = Resources.Load<Shader>("EnsoBeamThreads");
            if (shader == null) { Debug.LogWarning("[Enso] EnsoBeamThreads shader not found, so no thin threads come loose from the beams."); return; }
            mesh = EnergyBeams.ThreadMesh(Threads + Cuts, Steps);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (OrbitModel.OuterRadius * 2f + 2f)); // the shader puts them anywhere on the rings
            for (int i = 0; i < count; i++)
            {
                mats[i] = new Material(shader);
                mats[i].SetVector("_Along", OrbitModel.PointAt(OrbitModel.StartAngle, 1f));
                mats[i].SetFloat("_Net", i);
                shapes[i] = new GameObject("Beam Threads " + (i + 1));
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
                float press = r.Muted || OrbitArray.Hidden ? 0f : r.NetPress * r.Shown; // the beams stay in sight when the orbs are hidden, and then nothing pushes them
                orbs[i] = new Vector4(r.NetAt.x, r.NetAt.y, r.NetAt.z, r.NetRadius);
                holds[i] = new Vector4(press, r.NetBurst, r.NetSeed, r.NetSide);
                if (shapes[i] == null) continue;
                bool on = press > 0f;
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
