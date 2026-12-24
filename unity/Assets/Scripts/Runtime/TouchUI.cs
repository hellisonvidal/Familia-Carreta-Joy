using System.Collections.Generic;
using UnityEngine;

namespace CarretaJoy
{
    /// <summary>
    /// Controles de tela (multitoque): joystick que aparece onde o dedo encosta, botões grandes,
    /// arrastar no lado direito gira a câmera, minimapa (toque para ampliar).
    /// No computador: WASD/setas, espaço pula, Q mortal, E flip, R pirueta, Shift corre, F sobe/desce,
    /// G dança, V dirige, H buzina, C câmera, M mapa, Tab troca, N dia/noite, Esc pausa; mouse gira a câmera.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // lê os toques antes do jogo usar (resposta no mesmo quadro)
    public class TouchUI : MonoBehaviour
    {
        public class Btn
        {
            public string id, label; public Rect r; public bool round; public Color color; public bool visible = true; public bool toggled;
            public bool pressed, held; public int finger = -1;
        }

        public bool Active = true;         // falso quando um menu está aberto
        public Vector2 Move;               // -1..1
        public Vector2 CamDelta;           // graus neste quadro
        public float Zoom;                 // roda do mouse / pinça
        public float Throttle;             // dirigir: frente/ré (joystick + gatilhos do controle)
        public readonly Dictionary<string, Btn> B = new Dictionary<string, Btn>();
        public string Toast; float toastT;
        public string Score = "0", Info = "", Who = "";
        public float Festa;                // 0..1: medidor da festa da turma (enche com as acrobacias)
        public bool FestaOn;               // festa da turma acontecendo
        public float Fps;

        // minimapa
        public Texture MapTex; public Rect MapWorld; public Vector2 MapCenter; public float MapHeading;
        public readonly List<(Vector2 pos, Color c, float size)> Dots = new List<(Vector2, Color, float)>();
        public bool BigMap;
        Rect miniRect, bigRect;

        public enum Mode { Touch, Keys, Pad }
        /// <summary>Como o jogador está jogando agora: toque na tela, teclado/mouse ou controle (muda a interface sozinha).</summary>
        public Mode InputMode { get; private set; } = Mode.Touch;
        float touchUntil;
        bool rtWas, ltWas;
        int joyFinger = -1, camFinger = -1; Vector2 joyOrigin, joyPos, camLast;
        Vector2 mouseLast; bool mouseCam;
        Texture2D circle, rrect, arrow;
        GUIStyle label, big, small;
        float u;

        void Awake()
        {
            circle = MakeCircle(128);
            rrect = MakeRoundRect(64, 18);
            arrow = MakeArrow(64);
            Add("pular", "PULAR", true, new Color(0.15f, 0.75f, 0.35f));
            Add("mortal", "MORTAL", true, new Color(0.95f, 0.35f, 0.25f));
            Add("flip", "FLIP", true, new Color(0.25f, 0.55f, 0.95f));
            Add("pirueta", "PIRUETA", true, new Color(0.75f, 0.35f, 0.95f));
            Add("correr", "CORRER", true, new Color(1f, 0.6f, 0.1f));
            Add("andar", "ANDAR", true, new Color(0.3f, 0.7f, 0.6f));
            Add("manobras", "MANOBRAS", true, new Color(0.85f, 0.3f, 0.55f));
            Add("rolar", "ROLAR", true, new Color(0.2f, 0.75f, 0.55f));
            Add("deslizar", "DESLIZAR", true, new Color(0.95f, 0.55f, 0.15f));
            Add("ninja", "NINJA", true, new Color(0.35f, 0.35f, 0.4f));
            Add("estrela", "ESTRELINHA", true, new Color(0.95f, 0.72f, 0.15f));
            Add("dirigir", "DIRIGIR", false, new Color(0.95f, 0.45f, 0.1f));
            Add("buzina", "BUZINA", true, new Color(0.95f, 0.8f, 0.1f));
            Add("seguro", "SEGURO", true, new Color(0.2f, 0.7f, 0.35f));
            Add("dancar", "DANÇAR", false, new Color(0.95f, 0.25f, 0.6f));
            Add("subir", "SUBIR", false, new Color(0.15f, 0.78f, 0.45f));
            Add("trocar", "TROCAR", false, new Color(0.2f, 0.2f, 0.3f));
            Add("camera", "CÂMERA", false, new Color(0.2f, 0.2f, 0.3f));
            Add("dia", "NOITE", false, new Color(0.2f, 0.2f, 0.45f));
            Add("pausa", "II", false, new Color(0.2f, 0.2f, 0.3f));
        }

        void Add(string id, string l, bool round, Color c) { B[id] = new Btn { id = id, label = l, round = round, color = c }; }

        public bool Pressed(string id) => B.TryGetValue(id, out var b) && b.pressed;
        public void ShowToast(string s) { Toast = s; toastT = 1.6f; }

        float ox, oy, sw, sh;   // área segura (sem o entalhe/câmera do celular)
        void Layout()
        {
            var sa = Screen.safeArea;
            if (sa.width < 100 || sa.height < 100) sa = new Rect(0, 0, Screen.width, Screen.height);
            float W = sa.width, H = sa.height;
            ox = sa.x; oy = Screen.height - sa.yMax; sw = W; sh = H;
            u = Mathf.Min(W, H) / 100f;
            // botões de ação um pouco menores (k), ancorados no canto de baixo à direita
            float k = 0.78f;
            Rect A(float x, float y, float sz) => new Rect(W - x * k * u, H - y * k * u, sz * k * u, sz * k * u);
            B["pular"].r = A(30, 30, 24);
            B["correr"].r = A(52, 22, 17);
            B["andar"].r = A(52, 22, 17);
            B["manobras"].r = A(49, 42, 17);
            B["dancar"].r = A(73, 17, 15);
            // manobras (abrem num leque acima do botão MANOBRAS)
            B["mortal"].r = A(76, 40, 14);
            B["flip"].r = A(71, 57, 14);
            B["pirueta"].r = A(54, 62, 14);
            B["rolar"].r = A(93, 30, 14);
            B["deslizar"].r = A(92, 47, 14);
            B["ninja"].r = A(87, 64, 14);
            B["estrela"].r = A(68, 74, 14);
            B["buzina"].r = A(30, 30, 22);
            B["seguro"].r = A(52, 22, 17);
            float bw = 20 * u, bh = 9 * u;
            B["subir"].r = new Rect(W / 2 - bw - 1 * u, H - bh - 3 * u, bw, bh);
            B["dirigir"].r = new Rect(W / 2 + 1 * u, H - bh - 3 * u, bw, bh);
            B["trocar"].r = new Rect(3 * u, 13 * u, 34 * u, 9 * u);
            B["pausa"].r = new Rect(W - 13 * u, 3 * u, 10 * u, 9 * u);
            B["dia"].r = new Rect(W - 37 * u, 3 * u, 22 * u, 9 * u);
            float ms = 32 * u;
            miniRect = new Rect(W - ms - 3 * u, 14 * u, ms, ms);
            float bs = Mathf.Min(W, H) * 0.86f;
            bigRect = new Rect((W - bs) / 2, (H - bs) / 2, bs, bs);
            // tudo dentro da área segura
            foreach (var b in B.Values) { b.r.x += ox; b.r.y += oy; }
            miniRect.x += ox; miniRect.y += oy; bigRect.x += ox; bigRect.y += oy;
        }

        /// <summary>Botões que a tela não mostra: em teclado/controle somem (só a pausa fica) e no toque ficam só os essenciais.</summary>
        bool Hidden(Btn b)
        {
            if (b.id == "pausa") return false;
            if (InputMode != Mode.Touch) return true;
            switch (b.id)
            {
                case "andar": case "camera": case "dia": return true;      // andar/correr é um botão só; câmera e noite ficam na pausa
                case "dancar": return !B["manobras"].toggled;               // dança entra no leque de MANOBRAS
            }
            return false;
        }

        Btn HitButton(Vector2 p)
        {
            foreach (var b in B.Values)
            {
                if (!b.visible || Hidden(b)) continue;
                var r = b.r;
                if (b.round) { if ((p - r.center).magnitude < r.width * 0.62f) return b; }
                else if (new Rect(r.x - u, r.y - u, r.width + 2 * u, r.height + 2 * u).Contains(p)) return b;
            }
            return null;
        }

        bool HitMap(Vector2 p) => MapTex != null && (BigMap || miniRect.Contains(p));

        void Update()
        {
            Pad.Update();
            if (Application.isMobilePlatform && Input.touchCount > 0) touchUntil = Time.unscaledTime + 8f;
            InputMode = Time.unscaledTime < touchUntil || (!Pad.Connected && Application.isMobilePlatform) ? Mode.Touch : Pad.Connected ? Mode.Pad : Mode.Keys;
            Layout();
            foreach (var b in B.Values) b.pressed = false;
            CamDelta = Vector2.zero; Move = Vector2.zero; Zoom = 0;
            if (toastT > 0) toastT -= Time.unscaledDeltaTime;
            if (!Active) { joyFinger = camFinger = -1; foreach (var b in B.Values) { b.held = false; b.finger = -1; } return; }
            float W = Screen.width, H = Screen.height;

            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                var p = new Vector2(t.position.x, H - t.position.y); // coordenadas da tela (de cima)
                if (t.phase == TouchPhase.Began)
                {
                    if (HitMap(p)) { BigMap = !BigMap; continue; }
                    var b = HitButton(p);
                    if (b != null) { b.pressed = true; b.held = true; b.finger = t.fingerId; }
                    else if (p.x < W * 0.45f && p.y > H * 0.3f && joyFinger < 0) { joyFinger = t.fingerId; joyOrigin = joyPos = p; }
                    else if (camFinger < 0) { camFinger = t.fingerId; camLast = p; }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == joyFinger) joyPos = p;
                    else if (t.fingerId == camFinger) { var d = p - camLast; camLast = p; CamDelta += d * (0.22f * Settings.Sensitivity * 1000f / Mathf.Max(600, H)); }
                }
                else
                {
                    if (t.fingerId == joyFinger) joyFinger = -1;
                    if (t.fingerId == camFinger) camFinger = -1;
                    foreach (var b in B.Values) if (b.finger == t.fingerId) { b.held = false; b.finger = -1; }
                }
            }
            if (joyFinger >= 0)
            {
                float R = 10.5f * u;
                var d = joyPos - joyOrigin;
                if (d.magnitude > R) { joyOrigin = joyPos - d.normalized * R; d = joyPos - joyOrigin; } // a base segue o dedo
                Move = new Vector2(d.x, -d.y) / R;
                float m = Move.magnitude; if (m < 0.07f) Move = Vector2.zero; else Move *= Mathf.Clamp01((m - 0.07f) / 0.8f) / m;
            }

            // teclado e mouse (computador)
            if (Input.touchCount == 0)
            {
                if (joyFinger >= 0 || camFinger >= 0) { joyFinger = camFinger = -1; }
                foreach (var b in B.Values) if (b.finger >= 0) { b.held = false; b.finger = -1; }
                Vector2 k = new Vector2((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                                        (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
                if (k != Vector2.zero) Move = k.normalized;
                void K(KeyCode c, string id) { if (Input.GetKeyDown(c) && B[id].visible) B[id].pressed = true; }
                K(KeyCode.Space, "pular"); K(KeyCode.Q, "mortal"); K(KeyCode.E, "flip"); K(KeyCode.R, "pirueta");
                string runId = B["correr"].toggled ? "andar" : "correr";
                if (Input.GetKeyDown(KeyCode.LeftShift) && B[runId].visible) B[runId].pressed = true;
                K(KeyCode.F, "subir"); K(KeyCode.G, "dancar"); K(KeyCode.V, "dirigir");
                K(KeyCode.H, "buzina"); K(KeyCode.Z, "rolar"); K(KeyCode.X, "deslizar"); K(KeyCode.T, "ninja"); K(KeyCode.Y, "estrela"); K(KeyCode.C, "camera"); K(KeyCode.Tab, "trocar"); K(KeyCode.N, "dia"); K(KeyCode.Escape, "pausa"); K(KeyCode.B, "seguro");
                B["buzina"].held = Input.GetKey(KeyCode.H) || (B["buzina"].held && Input.GetMouseButton(0));
                if (Input.GetKeyDown(KeyCode.M)) BigMap = !BigMap;
                var mp = new Vector2(Input.mousePosition.x, H - Input.mousePosition.y);
                if (Input.GetMouseButtonDown(0))
                {
                    if (HitMap(mp)) BigMap = !BigMap;
                    else { var b = HitButton(mp); if (b != null) { b.pressed = true; b.held = true; } else { mouseCam = true; mouseLast = mp; } }
                }
                if (Input.GetMouseButtonDown(1)) { mouseCam = true; mouseLast = mp; }
                if (Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1)) { mouseCam = false; foreach (var b in B.Values) if (b.finger < 0) b.held = false; }
                if (mouseCam && (Input.GetMouseButton(0) || Input.GetMouseButton(1))) { var d = mp - mouseLast; mouseLast = mp; CamDelta += d * 0.25f * Settings.Sensitivity; }
                Zoom = Input.mouseScrollDelta.y;
            }

            // correr/andar é um botão só: tocar de novo alterna
            if (B["correr"].pressed && B["correr"].toggled && B["andar"].visible) { B["correr"].pressed = false; B["andar"].pressed = true; }

            // controle de videogame
            if (Pad.Connected)
            {
                if (Move == Vector2.zero) Move = Pad.Left;
                CamDelta += Pad.Right * 150f * Time.unscaledDeltaTime * Settings.Sensitivity;
                void P(bool down, string id) { if (down && B[id].visible) B[id].pressed = true; }
                // LB segurado = segunda camada: A rolar, B deslizar, X pirueta, Y ninja
                bool mod = Pad.Held(Pad.LB);
                if (mod)
                {
                    P(Pad.Down(Pad.A), "rolar"); P(Pad.Down(Pad.B), "deslizar"); P(Pad.Down(Pad.X), "pirueta"); P(Pad.Down(Pad.Y), "ninja");
                }
                else
                {
                    P(Pad.Down(Pad.A), "pular"); P(Pad.Down(Pad.B), B["subir"].visible ? "subir" : "dancar");
                    P(Pad.Down(Pad.X), "mortal"); P(Pad.Down(Pad.Y), "flip"); P(Pad.Down(Pad.Y), "seguro");
                }
                P(Pad.Down(9), "ninja");
                // gatilhos: a pé rolam/deslizam; dirigindo aceleram/freiam
                if (!B["buzina"].visible) { P(Pad.RT > 0.6f && !rtWas, "rolar"); P(Pad.LT > 0.6f && !ltWas, "deslizar"); }
                rtWas = Pad.RT > 0.6f; ltWas = Pad.LT > 0.6f;
                if (Pad.Down(Pad.RB)) P(true, B["correr"].toggled ? "andar" : "correr");
                P(Pad.DUp, "dancar"); P(Pad.DDown || Pad.Down(Pad.L3W), "dirigir"); P(Pad.DLeft, "camera"); P(Pad.DRight, "trocar");
                P(Pad.Start, "pausa"); P(Pad.Select, "dia");
                if (B["buzina"].visible && Pad.Held(Pad.B)) B["buzina"].held = true;
                else if (B["buzina"].finger < 0 && !Input.GetKey(KeyCode.H) && !Input.GetMouseButton(0)) B["buzina"].held = false;
            }
            Throttle = Mathf.Clamp(Move.y + Pad.RT - Pad.LT, -1f, 1f);
        }

        public bool Dragging => camFinger >= 0 || mouseCam;

        // ---------------- desenho ----------------
        void OnGUI()
        {
            if (u <= 0f) Layout();
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow, normal = { textColor = Color.white } };
                big = new GUIStyle(label); small = new GUIStyle(label) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal };
            }
            big.fontSize = Mathf.RoundToInt(7f * u); small.fontSize = Mathf.RoundToInt(2.6f * u);
            GUI.depth = 10;
            if (!Active) return;

            foreach (var b in B.Values)
            {
                if (!b.visible || Hidden(b)) continue;
                DrawButton(b);
            }

            // joystick moderno: anel de vidro + manete com brilho
            if (joyFinger >= 0)
            {
                float R = 13 * u;
                Glass(new Rect(joyOrigin.x - R, joyOrigin.y - R, 2 * R, 2 * R), new Color(1, 1, 1, 0.10f), new Color(1, 1, 1, 0.55f), 0.35f * u);
                var k = joyOrigin + new Vector2(Move.x, -Move.y) * R;
                float ks = 5.5f * u;
                Glass(new Rect(k.x - ks, k.y - ks, 2 * ks, 2 * ks), new Color(1, 1, 1, 0.80f), new Color(1, 1, 1, 0.95f), 0.25f * u);
            }
            else if (Application.isMobilePlatform)
            {
                float R = 11 * u; var o = new Vector2(ox + 20 * u, oy + sh - 22 * u);
                Glass(new Rect(o.x - R, o.y - R, 2 * R, 2 * R), new Color(1, 1, 1, 0.05f), new Color(1, 1, 1, 0.22f), 0.3f * u);
                Glass(new Rect(o.x - 3.5f * u, o.y - 3.5f * u, 7 * u, 7 * u), new Color(1, 1, 1, 0.16f), new Color(1, 1, 1, 0.0f), 0f);
            }

            label.fontSize = Mathf.RoundToInt(3.4f * u);
            Shadowed(new Rect(ox + 3 * u, oy + 2 * u, 40 * u, 10 * u), Score, big, TextAnchor.MiddleLeft);
            // medidor da festa da turma
            {
                var fr = new Rect(ox + sw / 2f - 26 * u, oy + 8.5f * u, 52 * u, 3.2f * u);
                GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(fr, rrect, ScaleMode.StretchToFill, true, 0, GUI.color, 0, 1.6f * u);
                float f = Mathf.Clamp01(Festa);
                var fc = FestaOn ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.5f, 1f), 0.8f, 1f) : Color.Lerp(new Color(1f, 0.35f, 0.7f), new Color(1f, 0.85f, 0.2f), f);
                if (f > 0.01f) GUI.DrawTexture(new Rect(fr.x, fr.y, fr.width * f, fr.height), rrect, ScaleMode.StretchToFill, true, 0, fc, 0, 1.6f * u);
                GUI.color = Color.white;
                small.alignment = TextAnchor.MiddleCenter;
                GUI.Label(fr, FestaOn ? "FESTA DA TURMA!" : f >= 1f ? "FESTA CHEIA!" : "FESTA " + Mathf.RoundToInt(f * 100) + "%", small);
                small.alignment = TextAnchor.UpperLeft;
            }
            Shadowed(new Rect(ox + sw / 2 - 40 * u, oy + 2 * u, 80 * u, 6 * u), ModeText(Info), label);
            if (InputMode != Mode.Touch) DrawLegend();
            Shadowed(new Rect(ox + sw - 60 * u, oy + 4 * u, 20 * u, 4 * u), Mathf.RoundToInt(Fps) + " FPS", small);
            DrawMap(BigMap ? bigRect : miniRect, BigMap ? 3000f : 520f);
            if (toastT > 0)
            {
                var c = GUI.color; GUI.color = new Color(1, 1, 1, Mathf.Clamp01(toastT * 2));
                Shadowed(new Rect(0, Screen.height * 0.28f, Screen.width, 10 * u), Toast, big);
                GUI.color = c;
            }
        }

        // retângulo/círculo arredondado nítido em qualquer tamanho (raio = metade do menor lado => pílula/círculo)
        static void Glass(Rect r, Color fill, Color ring, float ringW)
        {
            float rad = Mathf.Min(r.width, r.height) * 0.5f;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, 0, rad);
            if (ringW > 0 && ring.a > 0.01f)
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, ring, ringW, rad);
        }

        void DrawButton(Btn b)
        {
            var acc = b.color;
            var r = b.r;
            if (b.held) { float sh2 = r.width * 0.05f; r = new Rect(r.x + sh2, r.y + sh2, r.width - 2 * sh2, r.height - 2 * sh2); }
            // sombra suave
            Glass(new Rect(r.x, r.y + 0.8f * u, r.width, r.height), new Color(0, 0, 0, 0.22f), Color.clear, 0);
            // vidro escuro com leve tom da cor do botão
            var dark = Color.Lerp(new Color(0.05f, 0.06f, 0.11f), acc, b.toggled ? 0.55f : b.held ? 0.38f : 0.16f);
            dark.a = b.held ? 0.80f : 0.55f;
            var ring = Color.Lerp(acc, Color.white, b.held || b.toggled ? 0.35f : 0.1f); ring.a = 0.95f;
            Glass(r, dark, ring, Mathf.Max(1.5f, 0.5f * u));
            // brilho superior discreto
            float hh = r.height * 0.40f, inset = Mathf.Min(r.width, r.height) * 0.14f;
            Glass(new Rect(r.x + inset, r.y + r.height * 0.07f, r.width - 2 * inset, hh), new Color(1, 1, 1, 0.07f), Color.clear, 0);
            GUI.color = Color.white;
            // o texto cabe sempre em uma linha
            float maxW = r.width * (b.round ? 0.84f : 0.88f);
            label.fontSize = Mathf.RoundToInt(Mathf.Min(3.4f * u, maxW / Mathf.Max(3, b.label.Length) * 1.65f));
            Shadowed(r, b.label, label);
        }

        string ModeText(string t)
        {
            if (string.IsNullOrEmpty(t) || InputMode == Mode.Touch) return t;
            bool pad = InputMode == Mode.Pad;
            return t.Replace("Toque ", "Aperte ").Replace("DESCER", pad ? "B (descer)" : "F (descer)").Replace("SUBIR", pad ? "B (subir)" : "F (subir)")
                    .Replace("DIRIGIR", pad ? "↓ (dirigir)" : "V (dirigir)");
        }

        // faixa de dicas contextual (teclado/controle): mostra só o que serve agora, a pé ou dirigindo
        void DrawLegend()
        {
            bool driving = B["buzina"].visible;
            bool pad = InputMode == Mode.Pad;
            (string k, string v)[] items = pad
                ? (driving ? new[] { ("RT", "Acelerar"), ("LT", "Frear/Ré"), ("Analógico", "Virar"), ("B", "Buzina"), ("Y", "Modo seguro"), ("↓", "Sair"), ("Start", "Pausa") }
                           : new[] { ("A", "Pular"), ("B", "Dançar/Subir"), ("X", "Mortal"), ("Y", "Flip"), ("RB", "Correr"), ("LB + A B X Y", "Rolar Deslizar Pirueta Ninja"), ("↓", "Dirigir"), ("Start", "Pausa") })
                : (driving ? new[] { ("W S", "Acelerar/Ré"), ("A D", "Virar"), ("H", "Buzina"), ("B", "Modo seguro"), ("V", "Sair"), ("C", "Câmera"), ("Esc", "Pausa") }
                           : new[] { ("WASD", "Mover"), ("Espaço", "Pular"), ("Shift", "Correr"), ("Q E R", "Mortal Flip Pirueta"), ("Z X T", "Rolar Deslizar Ninja"), ("G", "Dançar"), ("F", "Subir"), ("V", "Dirigir"), ("Esc", "Pausa") });
            int fs = Mathf.RoundToInt(2.5f * u);
            int oldFs = small.fontSize; var oldAl = small.alignment; bool oldWrap = small.wordWrap; var oldCol = small.normal.textColor;
            small.fontSize = fs; small.alignment = TextAnchor.MiddleLeft; small.wordWrap = false;
            float h = 4.6f * u, pad2 = 1.1f * u, gapX = 1.2f * u;
            float maxW = sw - 6 * u;
            // mede e quebra em linhas
            var rows = new List<List<(string k, string v, float kw, float vw)>>(); var cur = new List<(string, string, float, float)>(); float cw = 0;
            foreach (var it in items)
            {
                float kw = small.CalcSize(new GUIContent(it.k)).x + 2 * pad2, vw = small.CalcSize(new GUIContent(it.v)).x + pad2;
                float w = kw + vw + gapX;
                if (cw + w > maxW && cur.Count > 0) { rows.Add(cur); cur = new List<(string, string, float, float)>(); cw = 0; }
                cur.Add((it.k, it.v, kw, vw)); cw += w;
            }
            if (cur.Count > 0) rows.Add(cur);
            float y = oy + sh - 2f * u - rows.Count * (h + 0.6f * u);
            foreach (var row in rows)
            {
                float tw = 0; foreach (var c in row) tw += c.kw + c.vw + gapX; tw -= gapX;
                float x = ox + (sw - tw) / 2;
                foreach (var c in row)
                {
                    Glass(new Rect(x - 0.4f * u, y - 0.2f * u, c.kw + c.vw + 0.8f * u, h + 0.4f * u), new Color(0, 0, 0, 0.38f), Color.clear, 0);
                    Glass(new Rect(x, y, c.kw, h), new Color(1f, 0.85f, 0.25f, 0.92f), Color.clear, 0);
                    small.normal.textColor = new Color(0.1f, 0.08f, 0.02f); small.alignment = TextAnchor.MiddleCenter;
                    GUI.Label(new Rect(x, y, c.kw, h), c.k, small);
                    small.normal.textColor = Color.white; small.alignment = TextAnchor.MiddleLeft;
                    GUI.Label(new Rect(x + c.kw + pad2 * 0.6f, y, c.vw, h), c.v, small);
                    x += c.kw + c.vw + gapX;
                }
                y += h + 0.6f * u;
            }
            small.fontSize = oldFs; small.alignment = oldAl; small.wordWrap = oldWrap; small.normal.textColor = oldCol;
        }

        void DrawMap(Rect r, float span)
        {
            if (MapTex == null || MapWorld.width <= 0f || MapWorld.height <= 0f) return;
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(new Rect(r.x - 0.8f * u, r.y - 0.8f * u, r.width + 1.6f * u, r.height + 1.6f * u), rrect);
            GUI.color = Color.white;
            // recorte do mapa de cores em volta do jogador (norte para cima)
            float uw = span / MapWorld.width, vh = span / MapWorld.height;
            float cu = (MapCenter.x - MapWorld.xMin) / MapWorld.width, cv = (MapCenter.y - MapWorld.yMin) / MapWorld.height;
            GUI.DrawTextureWithTexCoords(r, MapTex, new Rect(cu - uw / 2, cv - vh / 2, uw, vh));
            foreach (var d in Dots)
            {
                var off = (d.pos - MapCenter) / span;
                if (Mathf.Abs(off.x) > 0.5f || Mathf.Abs(off.y) > 0.5f) continue;
                var c = r.center + new Vector2(off.x * r.width, -off.y * r.height);
                float s = d.size * u;
                GUI.color = Color.black; GUI.DrawTexture(new Rect(c.x - s / 2 - 1, c.y - s / 2 - 1, s + 2, s + 2), circle);
                GUI.color = d.c; GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), circle);
            }
            // seta do jogador (centro)
            var pc = r.center; float a = 4.5f * u;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(MapHeading, pc);
            GUI.color = Color.white; GUI.DrawTexture(new Rect(pc.x - a / 2, pc.y - a / 2, a, a), arrow);
            GUI.matrix = m; GUI.color = Color.white;
            if (BigMap) Shadowed(new Rect(r.x, r.yMax + 0.5f * u, r.width, 4 * u), "Toque para fechar o mapa", small, TextAnchor.UpperCenter);
        }

        static void Shadowed(Rect r, string s, GUIStyle st, TextAnchor? a = null)
        {
            var old = st.alignment; if (a.HasValue) st.alignment = a.Value;
            var c = st.normal.textColor;
            st.normal.textColor = new Color(0, 0, 0, 0.6f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
            st.normal.textColor = c;
            GUI.Label(r, s, st);
            st.alignment = old;
        }

        public static Texture2D MakeCircle(int s)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float R = s / 2f - 1;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = new Vector2(x - s / 2f + 0.5f, y - s / 2f + 0.5f).magnitude;
                    float a = Mathf.Clamp01(R - d);
                    float rim = Mathf.Clamp01(1 - Mathf.Abs(d - (R - 3)) / 2.5f) * 0.35f;
                    t.SetPixel(x, y, new Color(1, 1, 1, a) + new Color(rim, rim, rim, 0));
                }
            t.Apply();
            return t;
        }

        public static Texture2D MakeRoundRect(int s, int rad)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, rad, s - rad), cy = Mathf.Clamp(y + 0.5f, rad, s - rad);
                    float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
                    t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(rad - d)));
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeArrow(int s)
        {
            // triângulo apontando para cima (topo da textura = cima na tela)
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float fy = 1f - (y + 0.5f) / s;                 // 0 em cima
                    float half = fy * 0.5f;                          // largura cresce para baixo
                    float dx = Mathf.Abs((x + 0.5f) / s - 0.5f);
                    bool inside = dx < half && fy < 0.95f;
                    bool edge = inside && (half - dx < 0.06f || fy > 0.85f);
                    t.SetPixel(x, y, inside ? (edge ? new Color(0.1f, 0.1f, 0.1f, 1) : new Color(1f, 0.85f, 0.2f, 1)) : new Color(0, 0, 0, 0));
                }
            t.Apply();
            return t;
        }

        void OnDestroy()
        {
            if (circle != null) Destroy(circle);
            if (rrect != null) Destroy(rrect);
            if (arrow != null) Destroy(arrow);
        }
    }
}
