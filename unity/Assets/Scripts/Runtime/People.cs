using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CarretaJoy
{
    /// <summary>
    /// Gente da cidade ("Universal Base Characters" da Quaternius, CC0, com roupas pintadas, tons de pele e cabelos sorteados):
    /// passeia pelas calçadas e conversa; quando a carreta passa, uns acenam, outros gritam e chamam,
    /// outros dançam e alguns nem ligam. Passageiros comuns passeiam sentados dentro da carreta.
    /// Só existe perto do jogador (aparece e some fora da vista).
    /// </summary>
    public class People : MonoBehaviour
    {
        class Person
        {
            public GameObject go; public Animator an;
            public PlayableGraph graph; public AnimationPlayableOutput output; public AnimationClipPlayable play; public AnimationClip cur;
            public int mode;            // 0 anda, 1 conversa/parado, 2 sentado na carreta, 3 reage à carreta
            public Vector2[] path; public int seg; public float u, dir = 1, speed;
            public float yaw, think, shoutT; public int seat = -1;
            public int reaction = -1;   // 0 acena, 1 grita/chama, 2 dança, 3 ignora
            public Transform model; public Transform[] soles; public float soleRel, baseY, lift;   // ajuste fino dos pés no chão
        }

        PgCity city; Truck truck;
        readonly List<GameObject> prefabs = new List<GameObject>();
        readonly List<Material> clothesM = new List<Material>(), clothesF = new List<Material>(), hairMats = new List<Material>();
        Material eyeMat, browMat;
        static readonly Color[] HairCols = { new Color(0.12f, 0.08f, 0.06f), new Color(0.3f, 0.18f, 0.1f), new Color(0.55f, 0.36f, 0.2f),
                                             new Color(0.95f, 0.8f, 0.5f), new Color(0.65f, 0.25f, 0.12f), new Color(0.75f, 0.75f, 0.78f), new Color(0.06f, 0.06f, 0.07f) };
        AnimationClip walk, idle, talk, sit, wave, call;
        AnimationClip[] dances;
        AudioClip[] shouts; AudioClip claps, crowd;
        readonly List<Person> street = new List<Person>(), riders = new List<Person>();
        readonly System.Random rnd = new System.Random(7);
        public int MaxStreet = 35;
        float spawnT, crowdT;
        AudioSource voice;

        public void Init(PgCity c, Truck t, AnimationClip[] danceClips)
        {
            city = c; truck = t; dances = danceClips;
            foreach (var go in Resources.LoadAll<GameObject>("People")) if (go.name.StartsWith("Pessoa_")) prefabs.Add(go);
            var baseMat = Resources.Load<Material>("Materials/Lit");
            Material Tex(Texture2D t, Color c, float smooth)
            {
                var m = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                if (t) m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
                return m;
            }
            foreach (var tex in Resources.LoadAll<Texture2D>("People/Roupas"))
                (tex.name.Contains("_F_") ? clothesF : clothesM).Add(Tex(tex, Color.white, 0.12f));
            var h1 = Resources.Load<Texture2D>("People/Cabelo_1"); var h2 = Resources.Load<Texture2D>("People/Cabelo_2");
            foreach (var hc in HairCols) { hairMats.Add(Tex(h1, hc * 1.15f, 0.22f)); hairMats.Add(Tex(h2, hc * 1.15f, 0.22f)); }
            eyeMat = Tex(Resources.Load<Texture2D>("People/Olho"), Color.white, 0.65f);
            browMat = Tex(h1, new Color(0.18f, 0.12f, 0.08f), 0.15f);
            walk = KidClips.Load("Animations/Livres/Passeio_Loop") ?? KidClips.Load("Animations/Walk");
            idle = KidClips.Load("Animations/Idle");
            talk = KidClips.Load("Animations/Livres/Conversa_Loop") ?? idle;
            sit = KidClips.Load("Animations/Livres/Sentado_Loop") ?? idle;
            wave = KidClips.Load("Animations/CMU/Acenar_Loop") ?? idle;
            call = KidClips.Load("Animations/Livres/Chamar_Loop") ?? wave;
            shouts = new[] { Resources.Load<AudioClip>("Sounds/Grito_1"), Resources.Load<AudioClip>("Sounds/Grito_2"), Resources.Load<AudioClip>("Sounds/Uuu") };
            claps = Resources.Load<AudioClip>("Sounds/Palmas"); crowd = Resources.Load<AudioClip>("Sounds/Torcida");
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 1f; // 3D audio para gritos/aplausos
            SeatRiders();
        }

        /// <summary>Carreta nova (trocou a variação): refaz quem vai sentado nela.</summary>
        public void SetTruck(Truck t)
        {
            truck = t;
            foreach (var p in riders) Kill(p);
            riders.Clear();
            SeatRiders();
        }

        void SeatRiders()
        {
            if (truck == null || prefabs.Count == 0) return;
            int n = Mathf.Min(truck.Seats.Count, Settings.Quality == 0 ? 6 : Settings.Quality == 1 ? 10 : 12);
            for (int i = 0; i < n; i++)
            {
                // passageiros comuns sentados DENTRO da carreta (altura 1.50..1.75m para caber sob o teto)
                var p = Spawn(Random(1.50f, 1.75f));
                if (p == null) return;
                p.mode = 2; p.seat = i;
                p.go.transform.SetParent(truck.transform, false);
                Play(p, sit, Random(0, 2f));
                riders.Add(p);
            }
        }

        float Random(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        Person Spawn(float height)
        {
            if (prefabs.Count == 0) return null;
            var prefab = prefabs[rnd.Next(prefabs.Count)];
            bool female = prefab.name.Contains("_F_");
            var root = new GameObject("Pessoa");
            var m = Instantiate(prefab, root.transform);
            m.transform.localPosition = Vector3.zero;
            var clothes = female ? clothesF : clothesM;
            var body = clothes.Count > 0 ? clothes[rnd.Next(clothes.Count)] : null;
            var hair = hairMats.Count > 0 ? hairMats[rnd.Next(hairMats.Count)] : null;
            // Tom sutil e natural (sem tingir pele/rosto de cores artificiais)
            float shade = Random(0.94f, 1.02f);
            Color bodyTint = new Color(shade, shade * Random(0.98f, 1.0f), shade * Random(0.96f, 1.0f), 1f);
            // altura medida pelo Corpo (evita que coques/cabelos altos encolham a proporção corporal)
            Bounds bb = new Bounds(root.transform.position, Vector3.zero); bool any = false;
            Bounds bodyBb = new Bounds(root.transform.position, Vector3.zero); bool hasBody = false;
            foreach (var smr in m.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (smr.sharedMesh == null) continue;
                smr.updateWhenOffscreen = false;
                smr.quality = SkinQuality.Bone4;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                string pn = smr.gameObject.name;
                var mat = pn.StartsWith("Corpo") ? body : pn.StartsWith("Cabelo") ? hair : pn.StartsWith("Olhos") ? eyeMat : pn.StartsWith("Sobr") ? browMat : body;
                if (mat != null)
                {
                    smr.sharedMaterial = mat;
                    if (pn.StartsWith("Corpo"))
                    {
                        var mpb = new MaterialPropertyBlock();
                        mpb.SetColor("_BaseColor", bodyTint);
                        smr.SetPropertyBlock(mpb);
                    }
                }
                if (pn.StartsWith("Corpo")) { bodyBb = smr.bounds; hasBody = true; }
                if (!any) { bb = smr.bounds; any = true; } else bb.Encapsulate(smr.bounds);
            }
            var an = m.GetComponent<Animator>();
            Bounds refBb = hasBody ? bodyBb : bb;
            float h = (hasBody || any) ? refBb.size.y : 0f;
            if ((h < 0.3f || h > 8f) && an != null && an.isHuman)
            {
                var head = an.GetBoneTransform(HumanBodyBones.Head); var foot = an.GetBoneTransform(HumanBodyBones.LeftFoot);
                if (head && foot) h = (head.position.y - foot.position.y) * 1.15f;
            }
            if (h < 0.05f) h = 1.72f;
            float k = height / h;
            float build = Random(0.96f, 1.04f);   // leve variação natural de biotipo
            m.transform.localScale = new Vector3(m.transform.localScale.x * k * build, m.transform.localScale.y * k, m.transform.localScale.z * k * build);
            if (hasBody || any) m.transform.localPosition += Vector3.up * (root.transform.position.y - refBb.min.y) * k;   // pés no chão
            // ossos dos pés/dedos: usados em LateUpdate para encostar a sola no chão durante a animação
            var soleList = new List<Transform>(); bool hasToes = false;
            if (an != null && an.isHuman)
            {
                foreach (var hb in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes })
                {
                    var bt = an.GetBoneTransform(hb);
                    if (bt == null) continue;
                    soleList.Add(bt);
                    if (hb == HumanBodyBones.LeftToes || hb == HumanBodyBones.RightToes) hasToes = true;
                }
            }
            if (soleList.Count == 0)
            {
                foreach (var bt in m.GetComponentsInChildren<Transform>())
                {
                    string bn = bt.name.ToLowerInvariant();
                    if (bn.Contains("toe")) { soleList.Add(bt); hasToes = true; }
                    else if (bn.Contains("foot")) soleList.Add(bt);
                }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            if (an == null) an = m.AddComponent<Animator>();
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.CullCompletely;
            an.runtimeAnimatorController = null;
            var p = new Person { go = root, an = an, model = m.transform, soles = soleList.ToArray(), baseY = m.transform.localPosition.y };
            p.soleRel = (hasToes ? 0.02f : 0.08f) * k;   // altura da sola em relação ao osso mais baixo
            p.graph = PlayableGraph.Create("Pessoa");
            p.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            return p;
        }

        void Play(Person p, AnimationClip clip, float t0 = 0)
        {
            if (clip == null || p.cur == clip) return;
            if (p.play.IsValid()) p.play.Destroy();
            if (!p.graph.IsValid()) return;
            if (!p.output.IsOutputValid()) p.output = AnimationPlayableOutput.Create(p.graph, "o", p.an);
            p.play = AnimationClipPlayable.Create(p.graph, clip);
            p.play.SetTime(t0);
            p.play.SetSpeed(clip == walk && p.speed > 0.1f ? Mathf.Clamp(p.speed / 1.22f, 0.82f, 1.22f) : 1.0);
            p.output.SetSourcePlayable(p.play);
            p.cur = clip;
            if (!p.graph.IsPlaying()) p.graph.Play();
        }

        void Kill(Person p)
        {
            if (p.graph.IsValid()) p.graph.Destroy();
            if (p.go != null) Destroy(p.go);
        }

        void Shout(Vector3 at, float vol)
        {
            if (shouts == null) return;
            var c = shouts[rnd.Next(shouts.Length)];
            if (c != null) AudioSource.PlayClipAtPoint(c, at, vol);
        }

        /// <summary>Palmas e gritos da torcida (combos, festa da turma).</summary>
        public void Cheer(bool big)
        {
            if (voice == null) return;
            var c = big ? (crowd != null ? crowd : claps) : claps;
            if (c != null) voice.PlayOneShot(c, big ? 0.55f : 0.35f);
            if (big && claps != null) voice.PlayOneShot(claps, 0.4f);
        }

        // ---------------- rua ----------------
        static float PointSegDistSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float l2 = ab.sqrMagnitude;
            if (l2 < 1e-6f) return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            return (p - (a + ab * t)).sqrMagnitude;
        }

        /// <summary>Verifica se o ponto está sobre o asfalto de qualquer rua próxima (evita pedestres no meio da rua ou cruzamentos).</summary>
        bool IsOnAsphalt(Vector2 pt, List<PgMap.Road> roads = null)
        {
            var list = roads ?? city.RoadsNear(new Vector3(pt.x, 0f, pt.y), 25f);
            for (int rIdx = 0; rIdx < list.Count; rIdx++)
            {
                var rd = list[rIdx];
                if (rd.pts == null || rd.pts.Length < 2) continue;
                float margin = rd.width * 0.5f + 0.55f;
                float m2 = margin * margin;
                for (int i = 0; i < rd.pts.Length - 1; i++)
                    if (PointSegDistSq(pt, rd.pts[i], rd.pts[i + 1]) < m2) return true;
            }
            return false;
        }

        bool SpawnOnStreet(Vector3 focus)
        {
            // escolhe uma rua carregada, perto mas fora do foco
            var roads = city.RoadsNear(focus, 140f);
            if (roads.Count == 0) return false;
            for (int tries = 0; tries < 12; tries++)
            {
                var r = roads[rnd.Next(roads.Count)];
                if (r.pts.Length < 2 || r.unpaved || !r.sidewalk) continue; // só ruas COM calçada
                int seg = rnd.Next(r.pts.Length - 1);
                float u = Random(0, 1);
                Vector2 a = r.pts[seg], b = r.pts[seg + 1];
                Vector2 pos = Vector2.Lerp(a, b, u);
                float d = Vector2.Distance(pos, new Vector2(focus.x, focus.z));
                if (d < 25f || d > 140f) continue;
                // calçada: faixa externa da calçada (de width/2 até width/2 + 2.2 m), longe do asfalto
                var dir = (b - a).normalized; var nrm = new Vector2(-dir.y, dir.x);
                float side = rnd.Next(2) == 0 ? 1 : -1;
                float sidewalkOffset = r.width / 2f + 1.45f;
                Vector2 spawnPt = pos + nrm * side * sidewalkOffset;
                if (IsOnAsphalt(spawnPt, roads)) continue;
                var p = Spawn(Random(1.55f, 1.85f));
                if (p == null) return false;
                p.path = new Vector2[r.pts.Length];
                for (int i = 0; i < r.pts.Length; i++)
                {
                    Vector2 d0 = i > 0 ? (r.pts[i] - r.pts[i - 1]).normalized : (r.pts[i + 1] - r.pts[i]).normalized;
                    Vector2 d1 = i < r.pts.Length - 1 ? (r.pts[i + 1] - r.pts[i]).normalized : d0;
                    Vector2 dd = d0 + d1;
                    dd = dd.sqrMagnitude > 1e-4f ? dd.normalized : d1;
                    p.path[i] = r.pts[i] + new Vector2(-dd.y, dd.x) * side * sidewalkOffset;
                }
                p.seg = seg; p.u = u; p.dir = rnd.Next(2) == 0 ? 1 : -1;
                p.speed = Random(1.0f, 1.45f);
                p.mode = rnd.NextDouble() < 0.72 ? 0 : 1;
                p.think = Random(4, 14);
                p.go.transform.position = Ground(Vector2.Lerp(p.path[seg], p.path[seg + 1], u));
                p.yaw = Mathf.Atan2(dir.x * p.dir, dir.y * p.dir) * Mathf.Rad2Deg;
                if (p.mode == 1) p.yaw += Random(-120, 120);
                p.go.transform.rotation = Quaternion.Euler(0, p.yaw, 0);
                Play(p, p.mode == 0 ? walk : (rnd.NextDouble() < 0.6 ? talk : idle), Random(0, 2f));
                street.Add(p);
                return true;
            }
            return false;
        }

        /// <summary>Altura da calçada no ponto: raio contra o chão real; se não achar, usa o relevo + espessura da calçada.</summary>
        Vector3 Ground(Vector2 p)
        {
            float h = city.Height(p.x, p.y) + 0.07f;   // a calçada é desenhada 7 cm acima do relevo
            if (Physics.Raycast(new Vector3(p.x, h + 2f, p.y), Vector3.down, out var hit, 4f, 1 << PgCity.GroundLayer, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(hit.point.y - h) < 0.5f)
                h = hit.point.y;
            return new Vector3(p.x, h, p.y);
        }

        public void Tick(Vector3 focus, float dt, bool truckStopped)
        {
            if (city == null) return;
            int max = Settings.Quality == 0 ? MaxStreet / 2 : Settings.Quality == 1 ? MaxStreet : MaxStreet + 15;
            for (int i = street.Count - 1; i >= 0; i--)
            {
                var p = street[i];
                if (p.go == null || (p.go.transform.position - focus).sqrMagnitude > 175f * 175f) { Kill(p); street.RemoveAt(i); }
            }
            spawnT -= dt;
            // Spawn mais frequente quando há poucas pessoas
            float spawnInterval = street.Count < max * 0.5f ? 0.1f : 0.18f;
            if (street.Count < max && spawnT <= 0) { spawnT = spawnInterval; SpawnOnStreet(focus); }

            Vector3 tp = truck != null ? truck.transform.position : new Vector3(1e6f, 0, 0);
            foreach (var p in street) TickStreet(p, dt, tp);
            // dentro da carreta: passageiros comuns ficam sempre sentados nos bancos internos (nunca no teto!)
            float tNow = Time.time;
            for (int i = 0; i < riders.Count; i++)
            {
                var p = riders[i];
                if (p.go == null || truck == null || p.seat < 0 || p.seat >= truck.Seats.Count) continue;
                var s = truck.Seats[p.seat];
                // leve balanço animado no banco ao som da música (nas paradas balança um pouco mais)
                float sway = Mathf.Sin(tNow * (truckStopped ? 6.5f : 4.2f) + i * 1.1f) * (truckStopped ? 4.5f : 2.0f);
                p.go.transform.localPosition = s.pos;
                p.go.transform.localRotation = Quaternion.Euler(0, s.yaw, sway);
                Play(p, sit, Random(0, 1f));
            }
            // torcida nas paradas de festa
            crowdT -= dt;
            if (truckStopped && crowdT <= 0 && (tp - focus).sqrMagnitude < 40f * 40f) { crowdT = 14f; Cheer(false); }
        }

        void TickStreet(Person p, float dt, Vector3 truckPos)
        {
            var tr = p.go.transform;
            float dTruck = (tr.position - truckPos).sqrMagnitude;
            bool near = dTruck < 28f * 28f;
            if (near && p.mode != 3)
            {
                // a carreta da alegria chegou: cada um reage do seu jeito
                if (p.reaction < 0)
                {
                    double x = rnd.NextDouble();
                    p.reaction = x < 0.4 ? 0 : x < 0.62 ? 1 : x < 0.85 ? 2 : 3;
                }
                if (p.reaction != 3)
                {
                    p.mode = 3;
                    var danceClip = (dances != null && dances.Length > 0) ? dances[rnd.Next(dances.Length)] : wave;
                    Play(p, p.reaction == 0 ? wave : p.reaction == 1 ? call : danceClip, Random(0, 1f));
                    p.shoutT = Random(0.2f, 1.5f);
                }
            }
            else if (!near && p.mode == 3) { p.mode = 0; p.reaction = -1; Play(p, walk); }
            else if (!near) p.reaction = -1;

            if (p.mode == 3)
            {
                var look = truckPos - tr.position; look.y = 0;
                if (look.sqrMagnitude > 0.1f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-dt * 5f));
                if (p.reaction == 1)
                {
                    p.shoutT -= dt;
                    if (p.shoutT <= 0) { p.shoutT = Random(2.5f, 5f); Shout(tr.position + Vector3.up * 1.6f, 0.9f); }
                }
                return;
            }
            if (p.mode == 0)
            {
                // anda pela calçada; no fim da rua ou cruzamento dá meia-volta (nunca entra no asfalto)
                int prevSeg = p.seg; float prevU = p.u;
                var a = p.path[p.seg]; var b = p.path[p.seg + 1];
                float L = Mathf.Max(0.01f, Vector2.Distance(a, b));
                p.u += p.dir * p.speed * dt / L;
                if (p.u > 1) { if (p.seg + 2 < p.path.Length) { p.seg++; p.u = 0; } else { p.u = 1; p.dir = -1; } }
                else if (p.u < 0) { if (p.seg > 0) { p.seg--; p.u = 1; } else { p.u = 0; p.dir = 1; } }
                a = p.path[p.seg]; b = p.path[p.seg + 1];
                var pos = Vector2.Lerp(a, b, p.u);
                if (IsOnAsphalt(pos))
                {
                    p.seg = prevSeg; p.u = prevU; p.dir = -p.dir;
                }
                else
                {
                    tr.position = Ground(pos);
                    var d = (b - a) * p.dir;
                    if (d.sqrMagnitude > 0.0001f)
                        tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(new Vector3(d.x, 0, d.y)), 1 - Mathf.Exp(-dt * 6f));
                }
                p.think -= dt;
                if (p.think < 0) { p.think = Random(4, 12); p.mode = 1; Play(p, rnd.NextDouble() < 0.5 ? talk : idle); }
            }
            else if (p.mode == 1)
            {
                p.think -= dt;
                if (p.think < 0) { p.think = Random(6, 16); p.mode = 0; Play(p, walk); }
            }
        }

        /// <summary>Depois da animação: encosta a sola mais baixa na calçada (evita pedestres "flutuando").</summary>
        void LateUpdate()
        {
            float rate = 1f - Mathf.Exp(-Time.deltaTime * 6f);
            foreach (var p in street)
            {
                if (p.go == null || p.model == null || p.soles == null || p.soles.Length == 0) continue;
                if (p.mode == 3 && p.reaction == 2) continue;   // dançando: pode pular
                float low = float.MaxValue;
                foreach (var t in p.soles) if (t != null) low = Mathf.Min(low, t.position.y);
                if (low == float.MaxValue) continue;
                float want = p.go.transform.position.y + p.soleRel;
                p.lift = Mathf.Clamp(p.lift + Mathf.Clamp(want - low, -0.25f, 0.25f) * rate, -0.35f, 0.35f);
                var lp = p.model.localPosition; lp.y = p.baseY + p.lift; p.model.localPosition = lp;
            }
        }

        void OnDestroy()
        {
            foreach (var p in street) if (p.graph.IsValid()) p.graph.Destroy();
            foreach (var p in riders) if (p.graph.IsValid()) p.graph.Destroy();
            foreach (var m in clothesM) if (m != null) Destroy(m);
            foreach (var m in clothesF) if (m != null) Destroy(m);
            foreach (var m in hairMats) if (m != null) Destroy(m);
            if (eyeMat != null) Destroy(eyeMat);
            if (browMat != null) Destroy(browMat);
            clothesM.Clear(); clothesF.Clear(); hairMats.Clear();
        }
    }
}
