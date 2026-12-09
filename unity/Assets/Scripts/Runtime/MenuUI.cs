using UnityEngine;

namespace CarretaJoy
{
    /// <summary>Menus: inicial, personagem, ponto de partida, ajustes, pausa e troca de personagem.</summary>
    public class MenuUI : MonoBehaviour
    {
        public enum Page { None, Main, Chars, Start, Settings, Pause, Picker, Trucks, Combos, Controls }
        public Page page = Page.Main;
        Page back = Page.Main;
        public Game game;
        Texture2D rr, white, grad, glow, confettiTex;
        GUIStyle title, sub, btn, btnSel, lbl, small;
        float u;
        Vector2 scroll;
        Confetti[] confetti;
        float lastConfettiTime;

        /// <summary>Partícula de confete animada para o fundo do menu.</summary>
        class Confetti
        {
            public float x, y, speed, rot, rotSpeed, size;
            public Color color;
            public float waveOffset;

            public Confetti(float W, float H) { Reset(W, H); }

            public void Reset(float W, float H)
            {
                x = UnityEngine.Random.Range(0f, W);
                y = UnityEngine.Random.Range(-H * 0.2f, 0f);
                speed = UnityEngine.Random.Range(30f, 80f);
                rot = UnityEngine.Random.Range(0f, 360f);
                rotSpeed = UnityEngine.Random.Range(-180f, 180f);
                size = UnityEngine.Random.Range(6f, 14f);
                color = Color.HSVToRGB(UnityEngine.Random.Range(0f, 1f), 0.7f, 1f);
                waveOffset = UnityEngine.Random.Range(0f, 6.28f);
            }

            public void Tick(float dt, float W, float H)
            {
                y += speed * dt;
                x += Mathf.Sin((Time.time * 2f) + waveOffset) * 15f * dt;
                rot += rotSpeed * dt;
                if (y > H + size * 2f) Reset(W, H);
            }

            public void Draw(float u)
            {
                var s = size * u;
                var r = new Rect(x - s * 0.5f, y - s * 0.5f, s, s);
                GUI.color = color;
                GUIUtility.RotateAroundPivot(rot, new Vector2(x, y));
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, s * 0.3f);
                GUI.matrix = Matrix4x4.identity;
            }
        }

        void Awake()
        {
            rr = TouchUI.MakeRoundRect(64, 18);
            white = Texture2D.whiteTexture;
            // fundo em degradê ALEGRE: tons quentes e vibrantes (amarelo → laranja → rosa → roxo claro)
            grad = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 128; i++)
            {
                float t = i / 127f;
                Color c;
                if (t < 0.25f) c = Color.Lerp(new Color(1f, 0.9f, 0.3f, 0.95f), new Color(1f, 0.65f, 0.15f, 0.95f), t * 4f);           // amarelo → laranja
                else if (t < 0.5f) c = Color.Lerp(new Color(1f, 0.65f, 0.15f, 0.95f), new Color(1f, 0.35f, 0.55f, 0.95f), (t - 0.25f) * 4f);  // laranja → rosa
                else if (t < 0.75f) c = Color.Lerp(new Color(1f, 0.35f, 0.55f, 0.95f), new Color(0.6f, 0.35f, 0.85f, 0.95f), (t - 0.5f) * 4f);  // rosa → roxo
                else c = Color.Lerp(new Color(0.6f, 0.35f, 0.85f, 0.95f), new Color(0.35f, 0.55f, 0.95f, 0.95f), (t - 0.75f) * 4f);           // roxo → azul claro
                grad.SetPixel(0, i, c);
            }
            grad.Apply();
            glow = TouchUI.MakeCircle(64);
            // partículas de confete para o fundo
            confetti = new Confetti[30];
            for (int i = 0; i < confetti.Length; i++) confetti[i] = new Confetti(W: 1f, H: 1f); // será redimensionado no OnGUI
            unlockTime = Time.unscaledTime + 0.8f;
        }

        int openedFrame = -1;
        float unlockTime;
        bool CanClick => Time.frameCount != openedFrame && Time.unscaledTime >= unlockTime;
        public void Open(Page p)
        {
            openedFrame = Time.frameCount;
            unlockTime = Time.unscaledTime + 0.35f;
            if (p == Page.Settings || p == Page.Chars || p == Page.Start || p == Page.Trucks || p == Page.Combos || p == Page.Controls) back = page;
            page = p;
            scroll = Vector2.zero;
        }

        void Styles()
        {
            var sa = SafeRect(); u = Mathf.Min(sa.width, sa.height) / 100f;
            if (btn == null)
            {
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                sub = new GUIStyle(title) { fontStyle = FontStyle.Normal };
                lbl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                small = new GUIStyle(lbl) { fontStyle = FontStyle.Normal, wordWrap = true };
                btn = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = new RectOffset(18, 18, 18, 18) };
                // botão base: laranja alegre
                btn.normal.background = btn.hover.background = Tex(new Color(1f, 0.55f, 0.1f, 0.95f));
                btn.active.background = Tex(new Color(1f, 0.35f, 0.5f, 1f));
                btn.normal.textColor = btn.hover.textColor = btn.active.textColor = Color.white;
                btnSel = new GUIStyle(btn);
                // botão selecionado: amarelo vibrante
                btnSel.normal.background = btnSel.hover.background = Tex(new Color(1f, 0.85f, 0.15f, 0.98f));
                btnSel.normal.textColor = btnSel.hover.textColor = btnSel.active.textColor = new Color(0.2f, 0.1f, 0.05f);
            }
            title.fontSize = Mathf.RoundToInt(12 * u); sub.fontSize = Mathf.RoundToInt(3.6f * u);
            btn.fontSize = btnSel.fontSize = Mathf.RoundToInt(4 * u);
            lbl.fontSize = Mathf.RoundToInt(3.6f * u); small.fontSize = Mathf.RoundToInt(2.8f * u);
        }

        Texture2D Tex(Color c)
        {
            // botão arredondado colorido
            var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var px = rr.GetPixels();
            for (int i = 0; i < px.Length; i++) px[i] = new Color(c.r, c.g, c.b, c.a * px[i].a);
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>Área segura da tela (sem entalhe/câmera/cantos arredondados), em coordenadas da GUI.</summary>
        static Rect SafeRect()
        {
            var sa = Screen.safeArea;
            if (sa.width < 100 || sa.height < 100) return new Rect(0, 0, Screen.width, Screen.height);
            return new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
        }

        void OnGUI()
        {
            if (page == Page.None || game == null) return;
            Styles();
            GUI.depth = 0;
            float W = Screen.width, H = Screen.height;
            // Fundo alegre: gradiente vibrante em toda a tela
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, W, H), grad);

            // Atualiza e desenha confete animado
            float dt = Time.unscaledDeltaTime;
            foreach (var c in confetti)
            {
                c.Tick(dt, W, H);
                c.Draw(u);
            }
            GUI.color = Color.white;

            // Brilhos pulsantes no topo
            float tt = Time.unscaledTime;
            for (int i = 0; i < 6; i++)
            {
                float hue = Mathf.Repeat(tt * 0.08f + i * 0.16f, 1f);
                GUI.color = Color.HSVToRGB(hue, 0.6f, 1f) * new Color(1, 1, 1, 0.18f + Mathf.Sin(tt * 2f + i) * 0.05f);
                float gx = W * (0.08f + 0.16f * i) + Mathf.Sin(tt * 0.8f + i) * 30f * u;
                float gy = H * 0.06f + Mathf.Cos(tt * 0.6f + i) * 20f * u;
                float gs = 60f * u + Mathf.Sin(tt * 1.5f + i) * 15f * u;
                GUI.DrawTexture(new Rect(gx - gs * 0.5f, gy - gs * 0.5f, gs, gs), glow);
            }
            GUI.color = Color.white;

            // o conteúdo fica todo dentro da área segura
            var g = SafeRect();
            GUI.BeginGroup(g);
            W = g.width; H = g.height;
            switch (page)
            {
                case Page.Main: Main(W, H); break;
                case Page.Chars: case Page.Picker: Chars(W, H); break;
                case Page.Start: StartPage(W, H); break;
                case Page.Settings: SettingsPage(W, H); break;
                case Page.Pause: Pause(W, H); break;
                case Page.Trucks: Trucks(W, H); break;
                case Page.Combos: CombosPage(W, H); break;
                case Page.Controls: ControlsPage(W, H); break;
            }
            GUI.EndGroup();
        }

        bool B(Rect r, string s, bool sel = false)
        {
            var st = sel ? btnSel : btn;
            int fs = st.fontSize;
            st.fontSize = FitSize(s, r.width - 2.5f * u, r.height - 1f * u, fs, st, false);
            bool hit = GUI.Button(r, s, st);
            st.fontSize = fs;
            return hit && CanClick;
        }

        /// <summary>Maior fonte (até max) em que o texto cabe no retângulo — nada fica cortado.</summary>
        int FitSize(string s, float w, float h, int max, GUIStyle st, bool wrap)
        {
            int fs = Mathf.Max(8, max);
            var c = new GUIContent(s ?? "");
            var oldSize = st.fontSize;
            for (; fs > 8; fs--)
            {
                st.fontSize = fs;
                bool ok = wrap ? st.CalcHeight(c, Mathf.Max(1, w)) <= h : st.CalcSize(c).x <= w && st.CalcSize(c).y <= h + 0.5f * u;
                if (ok) break;
            }
            st.fontSize = oldSize;
            return fs;
        }

        /// <summary>Rótulo que encolhe a fonte até caber no retângulo (sem cortar).</summary>
        void Lbl(Rect r, string s, GUIStyle st)
        {
            int old = st.fontSize;
            st.fontSize = FitSize(s, r.width, r.height, old, st, st.wordWrap);
            GUI.Label(r, s, st);
            st.fontSize = old;
        }

        /// <summary>Aviso de versão nova no menu inicial: baixa e instala sem sair do jogo.</summary>
        void UpdateBox(float W, float x, float y, float w)
        {
            var up = game.updater;
            if (up == null || w < 20 * u || !(up.Available || up.Busy || up.Failed)) return;
            var r = new Rect(x, y, w, 7.6f * u);
            if (up.Busy)
            {
                GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(r, rr);
                GUI.color = new Color(0.3f, 0.85f, 0.4f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(up.Progress), r.height), rr);
                GUI.color = Color.white;
                var oldA = small.alignment; small.alignment = TextAnchor.MiddleCenter;
                Lbl(r, up.Status, small);
                small.alignment = oldA;
            }
            else if (up.Available)
            {
                if (B(r, "ATUALIZAR PARA " + up.Latest, true)) up.DownloadAndInstall();
            }
            else if (up.Failed)
            {
                if (B(r, "Tentar procurar versão", false)) up.Check();
            }
            if (!up.Busy && !string.IsNullOrEmpty(up.Status))
                Lbl(new Rect(x, r.yMax + 0.5f * u, w, 7.5f * u), up.Status, small);
        }

        void Title(float W, float y, string t, string s)
        {
            var c = title.normal.textColor;
            // Sombra
            title.normal.textColor = new Color(0, 0, 0, 0.4f);
            Lbl(new Rect(3, y + 3, W, 16 * u), t, title);
            // Título colorido pulsante
            float hue = Mathf.Repeat(Time.unscaledTime * 0.1f, 1f);
            title.normal.textColor = Color.HSVToRGB(hue, 0.45f, 1f);
            Lbl(new Rect(0, y, W, 16 * u), t, title);
            title.normal.textColor = c;
            sub.normal.textColor = new Color(1f, 0.95f, 0.7f);
            if (s != null) Lbl(new Rect(0, y + 15 * u, W, 7 * u), s, sub);
        }

        readonly System.Collections.Generic.Dictionary<string, Texture2D> previews = new System.Collections.Generic.Dictionary<string, Texture2D>();
        Texture2D Preview(string name)
        {
            if (!previews.TryGetValue(name, out var t)) previews[name] = t = Resources.Load<Texture2D>("Previews/" + name);
            return t;
        }

        /// <summary>Cartão com foto, moldura alegre e legenda.</summary>
        bool Card(Rect r, Texture img, string caption, bool sel, bool hover = false, string note = null, bool clickable = true)
        {
            // sombra suave
            GUI.color = new Color(0, 0, 0, 0.3f);
            GUI.DrawTexture(new Rect(r.x + u * 1f, r.y + u * 1.2f, r.width, r.height), rr, ScaleMode.StretchToFill, true, 0, GUI.color, 0, 3f * u);
            // moldura colorida e alegre
            Color frame;
            if (sel)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                frame = Color.Lerp(new Color(1f, 0.65f, 0.1f), new Color(1f, 0.9f, 0.2f), pulse);
            }
            else if (hover)
                frame = new Color(1f, 0.45f, 0.6f);
            else
                frame = new Color(1f, 0.55f, 0.1f, 0.95f);
            GUI.DrawTexture(r, rr, ScaleMode.StretchToFill, true, 0, frame, 0, 3f * u);
            var inner = new Rect(r.x + 1f * u, r.y + 1f * u, r.width - 2f * u, r.height - 2f * u);
            GUI.DrawTexture(inner, rr, ScaleMode.StretchToFill, true, 0, new Color(0.15f, 0.08f, 0.02f, 0.98f), 0, 2.5f * u);
            float capH = Mathf.Max(6f * u, r.height * 0.22f);
            var imgR = new Rect(inner.x, inner.y, inner.width, inner.height - capH);
            GUI.color = Color.white;
            if (img != null) GUI.DrawTexture(imgR, img, ScaleMode.ScaleAndCrop, true, 0, Color.white, 0, 2.5f * u);
            lbl.alignment = TextAnchor.MiddleCenter;
            int fs = lbl.fontSize;
            lbl.fontSize = Mathf.RoundToInt(Mathf.Min(3.6f * u, r.width / Mathf.Max(8, caption.Length) * 1.8f));
            Lbl(new Rect(inner.x, imgR.yMax, inner.width, capH), caption, lbl);
            lbl.fontSize = fs; lbl.alignment = TextAnchor.MiddleLeft;
            if (note != null) { GUI.color = new Color(1f, 0.9f, 0.2f); Lbl(new Rect(imgR.x + u, imgR.y + u, imgR.width, 4 * u), note, small); GUI.color = Color.white; }
            return clickable && GUI.Button(r, GUIContent.none, GUIStyle.none) && CanClick;
        }

        void Main(float W, float H)
        {
            // Layout em duas colunas: esquerda = menu, direita = showcase
            float leftW = Mathf.Min(68 * u, W * 0.42f);
            float x = 4 * u, bw = leftW - 8 * u, bh = 8f * u, gap = 9f * u, y = 30 * u;

            // Título animado e alegre
            var c = title.alignment; title.alignment = TextAnchor.MiddleLeft; sub.alignment = TextAnchor.MiddleLeft;
            // Sombra do título
            title.normal.textColor = new Color(0, 0, 0, 0.4f);
            Lbl(new Rect(x + 3, 3 * u + 3, leftW, 16 * u), "CARRETA JOY", title);
            // Título com cor pulsante arco-íris
            float hue = Mathf.Repeat(Time.unscaledTime * 0.12f, 1f);
            title.normal.textColor = Color.HSVToRGB(hue, 0.4f, 1f);
            Lbl(new Rect(x, 3 * u, leftW, 16 * u), "CARRETA JOY", title);
            // Subtítulo
            sub.normal.textColor = new Color(1f, 0.95f, 0.7f);
            Lbl(new Rect(x + u, 18 * u, leftW, 7 * u), "Ponta Grossa - PR 🎉", sub);
            title.alignment = c; sub.alignment = TextAnchor.MiddleCenter;

            // Botão JOGAR grande e destacado
            if (B(new Rect(x, y, bw, bh * 1.4f), "🎮  JOGAR", true)) game.StartGame();
            y += bh * 1.4f + 2f * u;

            // Botões de configuração com ícones
            if (B(new Rect(x, y, bw, bh), "👤  Personagem: " + game.CharName(Settings.StartChar))) Open(Page.Chars); y += gap;
            if (B(new Rect(x, y, bw, bh), "🚛  Carreta: " + game.TruckName(Settings.Truck))) Open(Page.Trucks); y += gap;
            if (B(new Rect(x, y, bw, bh), "📍  Partida: " + game.StopName(Settings.StartStop))) Open(Page.Start); y += gap;
            if (B(new Rect(x, y, bw / 2 - u * 0.5f, bh), "⚡  Combos")) Open(Page.Combos);
            if (B(new Rect(x + bw / 2 + u * 0.5f, y, bw / 2 - u * 0.5f, bh), "🎮  Controles")) Open(Page.Controls); y += gap;
            if (B(new Rect(x, y, bw / 2 - u * 0.5f, bh), "⚙️  Ajustes")) Open(Page.Settings);
            if (B(new Rect(x + bw / 2 + u * 0.5f, y, bw / 2 - u * 0.5f, bh), "🚪  Sair")) Application.Quit();

            // Showcase à direita: carreta, partida, personagem
            float sx = x + leftW + 4 * u, sw = W - sx - 4 * u;
            if (sw > 45 * u)
            {
                float cw = Mathf.Min(sw, (H - 35 * u) * 1.6f), chh = cw / 1.6f;
                var big = new Rect(sx + (sw - cw) / 2, 8 * u, cw, chh);
                Card(big, Preview(game.TruckFile(Settings.Truck)), game.TruckName(Settings.Truck), false, false, "🎪 Escolha sua carreta!", false);
                float sw2 = (cw - 3 * u) / 2, sh2 = Mathf.Min(H - big.yMax - 16 * u, sw2 / 1.5f);
                if (sh2 > 14 * u)
                {
                    sw2 = Mathf.Min(sw2, sh2 * 1.5f);
                    int st = Mathf.Clamp(Settings.StartStop, 0, Mathf.Max(0, game.StopCount - 1));
                    Card(new Rect(big.x, big.yMax + 3 * u, sw2, sh2), Preview("Partida_" + st), game.StopName(st), false, false, "🎯 Ponto de partida", false);
                    Card(new Rect(big.x + sw2 + 3 * u, big.yMax + 3 * u, sw2, sh2), Portrait(Settings.StartChar), game.CharName(Settings.StartChar), false, false, "🌟 Seu personagem", false);
                }
            }

            // Caixa de atualização
            UpdateBox(W, x, H - 24f * u, bw);
            small.alignment = TextAnchor.LowerRight;
            Lbl(new Rect(W * 0.35f, H - 11 * u, W * 0.65f - 3 * u, 5 * u), "versão " + Application.version, small);
            Lbl(new Rect(W * 0.25f, H - 6 * u, W * 0.75f - 3 * u, 5 * u), (Pad.Connected ? "🎮 Controle: A jogar · Y personagem · X partida · LB carreta   |   " : "") + "🗺️ Mapa: © OpenStreetMap", small);
            small.alignment = TextAnchor.MiddleLeft;
        }

        void Trucks(float W, float H)
        {
            Title(W, 1 * u, "🚛  ESCOLHA A CARRETA", "Toque na sua favorita!");
            int n = game.TruckCount;
            float gx = 4 * u, cw = Mathf.Min((W - 14 * u - gx) / 2, (H - 40 * u) / 2 * 1.5f), ch = cw / 1.5f;
            float x0 = (W - (cw * 2 + gx)) / 2, y0 = 20 * u;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % 2) * (cw + gx), y0 + (i / 2) * (ch + gx), cw, ch);
                string note = i == 0 ? "✨ Original" : i == 1 ? "💜 Neon" : i == 2 ? "🌴 Tropical" : "🪩 Disco";
                if (Card(r, Preview(game.TruckFile(i)), game.TruckName(i), Settings.Truck == i, Pad.Connected && cursor == i, note)) { PickTruck(i); }
            }
            float bw = 50 * u, bh = 9 * u;
            if (B(new Rect((W - bw) / 2, y0 + 2 * (ch + gx) + 2 * u, bw, bh), "⬅  Voltar")) page = back;
        }

        void PickTruck(int i) { Settings.Truck = i; Settings.Save(); game.PreviewStart(); page = back; }

        void CombosPage(float W, float H)
        {
            Title(W, 1 * u, "⚡  COMBOS SECRETOS", "Dois botões rápidos = mágica!");
            float colW = Mathf.Min(70 * u, (W - 8 * u) / 2f);
            float x = (W - colW * 2f) / 2f, y = 22 * u, rowH = 7 * u;
            void Line(float cx, float cy, string a, string b)
            {
                Color bg = new Color(0.2f, 0.1f, 0.35f, 0.9f);
                GUI.color = bg; GUI.DrawTexture(new Rect(cx, cy, colW - 2 * u, rowH - 1f * u), rr, ScaleMode.StretchToFill, true, 0, bg, 0, 1.5f * u);
                lbl.normal.textColor = new Color(1f, 0.9f, 0.5f);
                Lbl(new Rect(cx + 2 * u, cy, colW * 0.55f - 2 * u, rowH - 1f * u), a, lbl);
                lbl.normal.textColor = new Color(1f, 0.85f, 0.2f);
                Lbl(new Rect(cx + colW * 0.55f, cy, colW * 0.45f - 3 * u, rowH - 1f * u), b, lbl);
                lbl.normal.textColor = Color.white;
                GUI.color = Color.white;
            }
            lbl.fontSize = Mathf.RoundToInt(3.2f * u);
            Lbl(new Rect(x, y - 6 * u, colW - 2 * u, 6 * u), "🤸 ACROBACIAS", lbl);
            float yy = y;
            foreach (var c in Game.Combos) { Line(x, yy, Game.BtnName(c.a) + " + " + Game.BtnName(c.b), "✨ " + Kid.TrickTitle(c.move)); yy += rowH; }
            Lbl(new Rect(x + colW, y - 6 * u, colW - 2 * u, 6 * u), "💃 DANÇANDO + BOTÃO", lbl);
            yy = y;
            foreach (var d in Game.DanceCombos)
            {
                Line(x + colW, yy, "💃 DANÇAR + " + Game.BtnName(d.btn), d.move != null ? "✨ " + Kid.TrickTitle(d.move) : "🎭 " + Kid.DanceNames[d.style]);
                yy += rowH;
            }
            Line(x + colW, yy, "💃 DANÇAR de novo", "🔄 troca a dança"); yy += rowH;
            lbl.fontSize = Mathf.RoundToInt(2.8f * u);
            small.normal.textColor = new Color(1f, 0.95f, 0.7f);
            Lbl(new Rect(x, Mathf.Max(yy, y + rowH * Game.Combos.Length) + 2 * u, colW * 2f - 2 * u, 7 * u), "💡 Dica: emende manobras (uma logo após a outra) → SEQUÊNCIA x5 = SUPER COMBO!", small);
            small.normal.textColor = Color.white;
            float bw = 50 * u, bh = 9 * u;
            if (B(new Rect((W - bw) / 2, H - bh - 4 * u, bw, bh), "⬅  Voltar")) page = back;
        }

        readonly System.Collections.Generic.Dictionary<int, Texture2D> portraits = new System.Collections.Generic.Dictionary<int, Texture2D>();
        Texture2D Portrait(int i)
        {
            if (!portraits.TryGetValue(i, out var t)) portraits[i] = t = Resources.Load<Texture2D>("Portraits/" + game.CharId(i));
            return t;
        }
        int cursor;   // seleção pelo controle de videogame

        void Chars(float W, float H)
        {
            bool inGame = page == Page.Picker;
            Title(W, 1 * u, inGame ? "👥  QUEM VAI JOGAR?" : "🌟  ESCOLHA SEU PERSONAGEM", inGame ? "Toque para trocar" : "Escolha quem vai pilotar!");
            int n = game.CharCount, cols = 5;
            float gx = 3 * u, cw = Mathf.Min(32 * u, (W - 10 * u - gx * (cols - 1)) / cols, (H - 35 * u - gx * 2) / (2 * 1.25f)), ch = cw * 1.25f;
            float x0 = (W - (cw * cols + gx * (cols - 1))) / 2, y0 = 20 * u;

            string[] charEmojis = { "👦", "👶", "🎩", "🤡", "🦸", "🎭", "🕷️", "🛡️", "💪" };

            for (int i = 0; i < n; i++)
            {
                int c = i % cols, r = i / cols;
                var rect = new Rect(x0 + c * (cw + gx), y0 + r * (ch + gx), cw, ch);
                bool sel = inGame ? game.PlayerIndex == i && !game.Driving : Settings.StartChar == i;
                bool hover = Pad.Connected && cursor == i;

                // Cartão alegre
                Color frame;
                if (sel) frame = Color.Lerp(new Color(1f, 0.65f, 0.1f), new Color(1f, 0.9f, 0.2f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
                else if (hover) frame = new Color(1f, 0.45f, 0.6f);
                else frame = new Color(1f, 0.55f, 0.1f, 0.95f);

                GUI.color = new Color(0, 0, 0, 0.3f);
                GUI.DrawTexture(new Rect(rect.x + u, rect.y + u * 1.2f, rect.width, rect.height), rr, ScaleMode.StretchToFill, true, 0, GUI.color, 0, 3f * u);
                GUI.color = frame;
                GUI.DrawTexture(rect, rr, ScaleMode.StretchToFill, true, 0, frame, 0, 3f * u);
                var inner = new Rect(rect.x + 1.2f * u, rect.y + 1.2f * u, rect.width - 2.4f * u, rect.height - 2.4f * u);
                GUI.color = new Color(0.15f, 0.08f, 0.02f, 0.98f);
                GUI.DrawTexture(inner, rr, ScaleMode.StretchToFill, true, 0, GUI.color, 0, 2.5f * u);

                var pr = Portrait(i);
                var img = new Rect(inner.x, inner.y, inner.width, inner.width);
                if (pr != null) GUI.DrawTexture(img, pr, ScaleMode.ScaleToFit, true);

                // Emoji do personagem
                GUI.color = Color.white;
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.fontSize = Mathf.RoundToInt(6 * u);
                Lbl(new Rect(inner.x, inner.y + inner.width * 0.1f, inner.width, inner.width * 0.3f), charEmojis[i], lbl);

                lbl.fontSize = Mathf.RoundToInt(Mathf.Min(3.4f * u, cw / Mathf.Max(6, game.CharName(i).Length) * 1.7f));
                Lbl(new Rect(rect.x, img.yMax + 2 * u, rect.width, rect.yMax - img.yMax), game.CharName(i), lbl);
                lbl.alignment = TextAnchor.MiddleLeft;

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && CanClick) PickChar(i);
            }
            GUI.color = Color.white;

            float bw = 50 * u, bh = 10 * u, y = y0 + 2 * (ch + gx) + 2 * u;
            if (inGame)
            {
                if (B(new Rect(W / 2 - bw - u, y, bw, bh), game.Driving ? "🚛  SAIR DA CARRETA" : "🚛  DIRIGIR A CARRETA", true)) { game.ToggleDrive(true); page = Page.None; }
                if (B(new Rect(W / 2 + u, y, bw, bh), "⬅  Voltar")) page = Page.None;
            }
            else if (B(new Rect((W - bw) / 2, y, bw, bh), "⬅  Voltar")) page = back;
        }

        void PickChar(int i)
        {
            if (page == Page.Picker) { game.SelectPlayer(i); page = Page.None; }
            else { Settings.StartChar = i; Settings.Save(); page = back; }
        }

        // ---------------- controle de videogame nos menus ----------------
        void Update()
        {
            if (page == Page.None || game == null || !CanClick) return;
            Pad.Update();
            if (!Pad.Connected) return;
            bool a = Pad.Down(Pad.A), bk = Pad.Down(Pad.B), st = Pad.Start;
            int dx = (Pad.DRight || StickEdge(1) ? 1 : 0) - (Pad.DLeft || StickEdge(2) ? 1 : 0);
            int dy = (Pad.DDown || StickEdge(3) ? 1 : 0) - (Pad.DUp || StickEdge(4) ? 1 : 0);
            switch (page)
            {
                case Page.Main:
                    if (a || st) game.StartGame();
                    else if (Pad.Down(Pad.Y)) { cursor = Settings.StartChar; Open(Page.Chars); }
                    else if (Pad.Down(Pad.X)) { cursor = Settings.StartStop; Open(Page.Start); }
                    else if (Pad.Down(Pad.LB)) { cursor = Settings.Truck; Open(Page.Trucks); }
                    break;
                case Page.Trucks:
                    cursor = Mathf.Clamp(cursor + dx + dy * 2, 0, Mathf.Max(0, game.TruckCount - 1));
                    if (a) PickTruck(cursor);
                    else if (bk) page = back;
                    break;
                case Page.Combos: case Page.Controls:
                    if (a || bk || st) page = back;
                    break;
                case Page.Chars: case Page.Picker:
                    cursor = Mathf.Clamp(cursor + dx + dy * 5, 0, Mathf.Max(0, game.CharCount - 1));
                    if (a) PickChar(cursor);
                    else if (bk) page = page == Page.Picker ? Page.None : back;
                    break;
                case Page.Start:
                    cursor = Mathf.Clamp(cursor + dx + dy * 5, 0, Mathf.Max(0, game.StopCount - 1));
                    if (a) { Settings.StartStop = cursor; Settings.Save(); game.PreviewStart(); page = back; }
                    else if (bk) page = back;
                    break;
                case Page.Settings:
                    if (bk || a || st) { Settings.Save(); game.ApplySettings(); page = back; }
                    break;
                case Page.Pause:
                    if (a || bk || st) page = Page.None;
                    else if (Pad.Down(Pad.Y)) { cursor = game.PlayerIndex; Open(Page.Picker); }
                    break;
            }
        }

        float stickT;
        bool StickEdge(int dir)
        {
            // empurrar o analógico também move a seleção (com intervalo)
            var v = Pad.Left; bool on = dir == 1 ? v.x > 0.6f : dir == 2 ? v.x < -0.6f : dir == 3 ? v.y < -0.6f : v.y > 0.6f;
            if (!on || Time.unscaledTime < stickT) return false;
            stickT = Time.unscaledTime + 0.25f; return true;
        }

        void StartPage(float W, float H)
        {
            Title(W, 1 * u, "📍  PONTO DE PARTIDA", "Onde a festa começa!");
            int n = game.StopCount, cols = 5;
            float gx = 3 * u, cw = Mathf.Min((W - 10 * u - gx * (cols - 1)) / cols, ((H - 38 * u) / 2) * 1.5f), ch = cw / 1.5f;
            float x0 = (W - (cw * cols + gx * (cols - 1))) / 2, y0 = 20 * u;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % cols) * (cw + gx), y0 + (i / cols) * (ch + gx), cw, ch);
                string note = i == 0 ? "⛪ Catedral" : i == 1 ? "🚂 Estação" : i == 2 ? "🏘️ Vila Hilda" : "🏟️ Estádio";
                if (Card(r, Preview("Partida_" + i), game.StopName(i), Settings.StartStop == i, Pad.Connected && cursor == i, note))
                { Settings.StartStop = i; Settings.Save(); game.PreviewStart(); page = back; }
            }
            float bw = 50 * u, bh = 9 * u;
            if (B(new Rect((W - bw) / 2, y0 + ((n + cols - 1) / cols) * (ch + gx) + 2 * u, bw, bh), "⬅  Voltar")) page = back;
        }

        void SettingsPage(float W, float H)
        {
            Title(W, 1.5f * u, "⚙️  AJUSTES", "Personalize sua diversão!");
            float gap = 5 * u, colW = Mathf.Min((W - 10 * u - gap) / 2, 68 * u);
            float x0 = (W - (colW * 2 + gap)) / 2, y0 = 22 * u, cellH = 13 * u, ctrlH = 7 * u;
            int cell = 0;
            Rect Cell(string name)
            {
                int col = cell / 4, row = cell % 4; cell++;
                float cx = x0 + col * (colW + gap), cy = y0 + row * cellH;
                lbl.normal.textColor = new Color(1f, 0.95f, 0.7f);
                Lbl(new Rect(cx, cy, colW, 5 * u), name, lbl);
                lbl.normal.textColor = Color.white;
                return new Rect(cx, cy + 5.5f * u, colW, ctrlH);
            }
            int Choice(string name, int cur, string[] opts)
            {
                var r = Cell(name);
                float w = r.width / opts.Length;
                for (int i = 0; i < opts.Length; i++)
                    if (B(new Rect(r.x + i * w, r.y, w - 1f * u, r.height), opts[i], cur == i)) cur = i;
                return cur;
            }
            Settings.Music = Slider(Cell("🎵  Música"), Settings.Music);
            Settings.Quality = Choice("🎨  Gráficos", Settings.Quality, Settings.QualityNames);
            Settings.Fps = Choice("⚡  FPS", Settings.Fps == 30 ? 0 : 1, new[] { "30 (economia)", "60 (suave)" }) == 0 ? 30 : 60;
            Settings.CamMode = Choice("📷  Câmera", Settings.CamMode, Settings.CamNames);
            Settings.CrewMode = Choice("👥  Turma", Settings.CrewMode, Settings.CrewNames);
            Settings.TruckSpeed = Choice("🚛  Vel. Carreta", Settings.TruckSpeed, Settings.TruckSpeedNames);
            Settings.SafeDrive = Choice("🛡️  Dirigir", Settings.SafeDrive ? 0 : 1, new[] { "Modo seguro", "Livre" }) == 0;
            var sr = Cell("🎯  Sensibilidade");
            Settings.Sensitivity = Mathf.Lerp(0.4f, 2f, Slider(sr, Mathf.InverseLerp(0.4f, 2f, Settings.Sensitivity)));

            float by = y0 + 4 * cellH + 2 * u, bh = 9 * u;
            var up = game.updater;
            float okW = 40 * u, upW = 52 * u, tot = okW + (up != null ? upW + 4 * u : 0), bx = (W - tot) / 2;
            if (B(new Rect(bx, by, okW, bh), "✅  OK", true)) { Settings.Save(); game.ApplySettings(); page = back; }
            if (up != null)
            {
                var ur = new Rect(bx + okW + 4 * u, by, upW, bh);
                if (up.Busy)
                {
                    GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(ur, rr);
                    GUI.color = new Color(0.2f, 0.9f, 0.3f);
                    GUI.DrawTexture(new Rect(ur.x, ur.y, ur.width * Mathf.Clamp01(up.Progress), ur.height), rr);
                    GUI.color = Color.white;
                    var oldA = small.alignment; small.alignment = TextAnchor.MiddleCenter;
                    Lbl(ur, up.Progress > 0 ? Mathf.RoundToInt(up.Progress * 100) + "%" : "...", small);
                    small.alignment = oldA;
                }
                else if (B(ur, up.Available ? "🔄  ATUALIZAR " + up.Latest : "🔍  Procurar versão", up.Available))
                {
                    if (up.Available) up.DownloadAndInstall(); else up.Check();
                }
                var oa = small.alignment; small.alignment = TextAnchor.UpperCenter;
                small.normal.textColor = new Color(1f, 0.95f, 0.7f);
                Lbl(new Rect(W * 0.1f, by + bh + 1.5f * u, W * 0.8f, 8 * u), "versão " + Application.version + (string.IsNullOrEmpty(up.Status) ? "" : "  ·  " + up.Status), small);
                small.normal.textColor = Color.white;
                small.alignment = oa;
            }
        }

        float Slider(Rect r, float v)
        {
            // barra grande, fácil de usar com o dedo
            GUI.color = new Color(1, 1, 1, 0.25f); GUI.DrawTexture(new Rect(r.x, r.center.y - u, r.width, 2 * u), white);
            GUI.color = new Color(0.95f, 0.45f, 0.1f); GUI.DrawTexture(new Rect(r.x, r.center.y - u, r.width * v, 2 * u), white);
            GUI.color = Color.white;
            float kx = r.x + r.width * v; GUI.DrawTexture(new Rect(kx - 3 * u, r.center.y - 3 * u, 6 * u, 6 * u), rr);
            var e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && new Rect(r.x - 3 * u, r.y, r.width + 6 * u, r.height).Contains(e.mousePosition))
            { v = Mathf.Clamp01((e.mousePosition.x - r.x) / r.width); e.Use(); }
            return v;
        }

        void Pause(float W, float H)
        {
            Title(W, 2 * u, "⏸️  PAUSA", "O jogo está esperando você!");
            float bw = Mathf.Min(72 * u, W * 0.85f), bh = 8.5f * u, x = (W - bw) / 2, y = 18 * u, gap = 10 * u, half = bw / 2 - 1 * u;
            if (B(new Rect(x, y, bw, bh * 1.2f), "▶️  CONTINUAR", true)) { page = Page.None; game.Resume(); }
            y += gap + u;
            if (B(new Rect(x, y, bw, bh), "👤  Trocar de personagem")) { cursor = game.PlayerIndex; Open(Page.Picker); }
            y += gap;
            if (B(new Rect(x, y, half, bh), "⚙️  Ajustes")) Open(Page.Settings);
            if (B(new Rect(x + half + 1.5f * u, y, half, bh), game.TruckManual ? "🤖  Carreta: piloto auto" : "🔄  Recomeçar"))
            { if (game.TruckManual) game.TruckAuto(); else game.StartGame(); page = Page.None; game.Resume(); }
            y += gap;
            if (B(new Rect(x, y, half, bh), "⚡  Combos")) Open(Page.Combos);
            if (B(new Rect(x + half + 1.5f * u, y, half, bh), "🎮  Controles")) Open(Page.Controls);
            y += gap;
            if (B(new Rect(x, y, half, bh), "🎵  Próxima música")) game.NextMusic();
            if (B(new Rect(x + half + 1.5f * u, y, half, bh), "🏠  Menu principal")) game.GoMenu();
            y += gap;
            if (B(new Rect(x, y, half, bh), game.IsNight ? "☀️  Mudar para o dia" : "🌙  Mudar para a noite")) { game.ToggleNight(); page = Page.None; game.Resume(); }
            if (B(new Rect(x + half + 1.5f * u, y, half, bh), "📷  Câmera: " + Settings.CamNames[Mathf.Clamp(Settings.CamMode, 0, Settings.CamNames.Length - 1)])) game.NextCamera();
            if (game.MusicTitle != "")
            {
                var oa = small.alignment; small.alignment = TextAnchor.UpperCenter;
                small.normal.textColor = new Color(1f, 0.95f, 0.6f);
                Lbl(new Rect(x, y + bh + 1.2f * u, bw, 6 * u), "♪ " + game.MusicTitle, small);
                small.alignment = oa; small.normal.textColor = Color.white;
            }
        }

        // ---------------- tela de controles (toque, teclado e controle) ----------------
        void ControlsPage(float W, float H)
        {
            Title(W, 1 * u, "🎮  CONTROLES", "Tudo que você precisa saber!");
            float gap = 3 * u, colW = Mathf.Min((W - 8 * u - gap * 2) / 3, 48 * u), x0 = (W - (colW * 3 + gap * 2)) / 2, y0 = 22 * u;
            float rowH = 6.2f * u, headH = 7 * u;
            void Col(int i, string head, Color hc, (string k, string v)[] rows)
            {
                float cx = x0 + i * (colW + gap);
                // Cabeçalho colorido
                GUI.color = hc; GUI.DrawTexture(new Rect(cx, y0, colW, headH), rr, ScaleMode.StretchToFill, true, 0, hc, 0, 1.8f * u);
                var oa = lbl.alignment; lbl.alignment = TextAnchor.MiddleCenter;
                lbl.normal.textColor = new Color(0.1f, 0.05f, 0.02f);
                Lbl(new Rect(cx, y0, colW, headH), head, lbl);
                lbl.normal.textColor = Color.white; lbl.alignment = oa;

                for (int r = 0; r < rows.Length; r++)
                {
                    float cy = y0 + headH + 1.5f * u + r * rowH;
                    Color rowBg = (r % 2 == 0) ? new Color(0.15f, 0.08f, 0.02f, 0.9f) : new Color(0.2f, 0.1f, 0.03f, 0.9f);
                    GUI.color = rowBg; GUI.DrawTexture(new Rect(cx, cy, colW, rowH - 0.8f * u), rr, ScaleMode.StretchToFill, true, 0, rowBg, 0, 1.5f * u);
                    GUI.color = new Color(1f, 0.9f, 0.3f);
                    Lbl(new Rect(cx + 1.5f * u, cy, colW * 0.38f, rowH - 0.8f * u), rows[r].k, lbl);
                    GUI.color = Color.white;
                    Lbl(new Rect(cx + colW * 0.4f, cy, colW * 0.6f, rowH - 0.8f * u), rows[r].v, lbl);
                }
            }
            Col(0, "👆 TOQUE", new Color(0.2f, 0.55f, 0.95f, 1f), new[] {
                ("👆 Joystick", "mover (lado esquerdo)"), ("👉 Arrastar", "girar a câmera (direita)"), ("🦘 PULAR", "pular / parkour"),
                ("🏃 CORRER", "alterna correr/andar"), ("⚡ MANOBRAS", "abre acrobacias e dança"), ("🚛 SUBIR/DIRIGIR", "perto da carreta"),
                ("⏸ II", "pausa, troca, câmera, dia/noite"), ("🗺️ Mapa", "toque para ampliar") });
            Col(1, "⌨️ TECLADO", new Color(0.15f, 0.7f, 0.4f, 1f), new[] {
                ("WASD / setas", "mover"), ("Mouse (dir.)", "câmera"), ("Espaço", "pular / parkour"), ("Shift", "correr / andar"),
                ("Q  E  R", "mortal, flip, pirueta"), ("Z  X  T", "rolar, deslizar, ninja"), ("G  F  V", "dançar, subir, dirigir"),
                ("C  N  Tab  Esc", "câmera, dia/noite, trocar, pausa") });
            Col(2, "🎮 CONTROLE", new Color(0.95f, 0.35f, 0.6f, 1f), new[] {
                ("Analógicos", "mover / câmera"), ("A / ✕", "pular / parkour"), ("B / ○", "dançar / subir / buzina"), ("X/□  Y/△", "mortal, flip"),
                ("RB / R1", "correr / andar"), ("LB+L1 + A B X Y", "rolar, deslizar, pirueta, ninja"), ("D-pad", "↑dançar ↓dirigir ←câmera →trocar"),
                ("Start / Select", "pausa / dia e noite") });
            float bw = 50 * u, bh = 10 * u;
            if (B(new Rect((W - bw) / 2, H - bh - 3 * u, bw, bh), "⬅  Voltar")) page = back;
        }
    }
}
