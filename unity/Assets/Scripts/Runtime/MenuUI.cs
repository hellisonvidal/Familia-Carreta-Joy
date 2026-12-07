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
        Texture2D rr, white, grad, glow;
        GUIStyle title, sub, btn, btnSel, lbl, small;
        float u;
        Vector2 scroll;

        void Awake()
        {
            rr = TouchUI.MakeRoundRect(64, 18);
            white = Texture2D.whiteTexture;
            // fundo em degradê (roxo da noite até o rosa do neon) e brilho suave
            grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 64; i++) { float t = i / 63f; grad.SetPixel(0, i, Color.Lerp(new Color(0.35f, 0.05f, 0.35f, 0.85f), new Color(0.04f, 0.02f, 0.12f, 0.92f), t)); }
            grad.Apply();
            glow = TouchUI.MakeCircle(64);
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
                btn.normal.background = btn.hover.background = Tex(new Color(0.22f, 0.12f, 0.38f, 0.92f));
                btn.active.background = Tex(new Color(0.95f, 0.25f, 0.6f, 1f));
                btn.normal.textColor = btn.hover.textColor = btn.active.textColor = Color.white;
                btnSel = new GUIStyle(btn);
                btnSel.normal.background = btnSel.hover.background = Tex(new Color(0.95f, 0.45f, 0.1f, 0.95f));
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
            // fundo escurecido
            if (page == Page.Main) { GUI.color = new Color(1, 1, 1, 0.55f); GUI.DrawTexture(new Rect(0, 0, W * 0.5f, H), grad); }
            else { GUI.color = Color.white; GUI.DrawTexture(new Rect(0, 0, W, H), grad); }
            // luzes de festa ao fundo
            float tt = Time.unscaledTime;
            for (int i = 0; i < 5; i++)
            {
                GUI.color = Color.HSVToRGB(Mathf.Repeat(tt * 0.05f + i * 0.2f, 1f), 0.8f, 1f) * new Color(1, 1, 1, 0.10f);
                float gx = W * (0.1f + 0.2f * i) + Mathf.Sin(tt * 0.6f + i) * 40 * u, gs = 50 * u;
                GUI.DrawTexture(new Rect(gx - gs / 2, H * 0.08f - gs / 2, gs, gs), glow);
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
            title.normal.textColor = new Color(0, 0, 0, 0.5f); Lbl(new Rect(4, y + 4, W, 14 * u), t, title);
            title.normal.textColor = new Color(1f, 0.85f, 0.2f); Lbl(new Rect(0, y, W, 14 * u), t, title);
            title.normal.textColor = c;
            sub.normal.textColor = Color.white;
            if (s != null) Lbl(new Rect(0, y + 13 * u, W, 6 * u), s, sub);
        }

        readonly System.Collections.Generic.Dictionary<string, Texture2D> previews = new System.Collections.Generic.Dictionary<string, Texture2D>();
        Texture2D Preview(string name)
        {
            if (!previews.TryGetValue(name, out var t)) previews[name] = t = Resources.Load<Texture2D>("Previews/" + name);
            return t;
        }

        /// <summary>Cartão com foto, moldura neon e legenda.</summary>
        bool Card(Rect r, Texture img, string caption, bool sel, bool hover = false, string note = null, bool clickable = true)
        {
            // sombra
            GUI.color = new Color(0, 0, 0, 0.45f);
            GUI.DrawTexture(new Rect(r.x + u * 0.8f, r.y + u * 1.0f, r.width, r.height), rr, ScaleMode.StretchToFill, true, 0, GUI.color, 0, 2.2f * u);
            // moldura
            Color frame = sel ? new Color(1f, 0.55f, 0.1f) : hover ? new Color(0.95f, 0.25f, 0.6f) : new Color(0.3f, 0.18f, 0.5f, 0.95f);
            if (sel) frame = Color.Lerp(frame, new Color(1f, 0.85f, 0.2f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f));
            GUI.DrawTexture(r, rr, ScaleMode.StretchToFill, true, 0, frame, 0, 2.2f * u);
            var inner = new Rect(r.x + 0.7f * u, r.y + 0.7f * u, r.width - 1.4f * u, r.height - 1.4f * u);
            GUI.DrawTexture(inner, rr, ScaleMode.StretchToFill, true, 0, new Color(0.08f, 0.04f, 0.14f, 1f), 0, 1.8f * u);
            float capH = Mathf.Max(5.5f * u, r.height * 0.2f);
            var imgR = new Rect(inner.x, inner.y, inner.width, inner.height - capH);
            GUI.color = Color.white;
            if (img != null) GUI.DrawTexture(imgR, img, ScaleMode.ScaleAndCrop, true, 0, Color.white, 0, 1.8f * u);
            lbl.alignment = TextAnchor.MiddleCenter;
            int fs = lbl.fontSize;
            lbl.fontSize = Mathf.RoundToInt(Mathf.Min(3.4f * u, r.width / Mathf.Max(8, caption.Length) * 1.7f));
            Lbl(new Rect(inner.x, imgR.yMax, inner.width, capH), caption, lbl);
            lbl.fontSize = fs; lbl.alignment = TextAnchor.MiddleLeft;
            if (note != null) { GUI.color = new Color(1, 0.85f, 0.2f); Lbl(new Rect(imgR.x + u, imgR.y + u, imgR.width, 4 * u), note, small); GUI.color = Color.white; }
            return clickable && GUI.Button(r, GUIContent.none, GUIStyle.none) && CanClick;
        }

        void Main(float W, float H)
        {
            // coluna da esquerda: botões; direita: vitrine visual da carreta, personagem e local escolhidos
            float x = 5 * u, bw = Mathf.Min(60 * u, W * 0.38f), bh = 7.2f * u, gap = 8.6f * u, y = 24 * u;
            var c = title.alignment; title.alignment = TextAnchor.MiddleLeft; sub.alignment = TextAnchor.MiddleLeft;
            title.normal.textColor = new Color(0, 0, 0, 0.5f); Lbl(new Rect(x + 4, 4 * u + 4, bw + 8 * u, 14 * u), "CARRETA JOY", title);
            title.normal.textColor = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.08f, 1f), 0.35f, 1f); Lbl(new Rect(x, 4 * u, bw + 8 * u, 14 * u), "CARRETA JOY", title);
            sub.normal.textColor = Color.white; Lbl(new Rect(x + u, 17 * u, bw, 6 * u), "Ponta Grossa - PR", sub);
            title.alignment = c; sub.alignment = TextAnchor.MiddleCenter;
            if (B(new Rect(x, y, bw, bh * 1.2f), "JOGAR", true)) game.StartGame();
            y += bh * 1.2f + 1.6f * u;
            if (B(new Rect(x, y, bw, bh), "Personagem: " + game.CharName(Settings.StartChar))) Open(Page.Chars); y += gap;
            if (B(new Rect(x, y, bw, bh), "Carreta: " + game.TruckName(Settings.Truck))) Open(Page.Trucks); y += gap;
            if (B(new Rect(x, y, bw, bh), "Partida: " + game.StopName(Settings.StartStop))) Open(Page.Start); y += gap;
            if (B(new Rect(x, y, bw / 2 - u * 0.5f, bh), "Combos")) Open(Page.Combos);
            if (B(new Rect(x + bw / 2 + u * 0.5f, y, bw / 2 - u * 0.5f, bh), "Controles")) Open(Page.Controls); y += gap;
            if (B(new Rect(x, y, bw / 2 - u * 0.5f, bh), "Ajustes")) Open(Page.Settings);
            if (B(new Rect(x + bw / 2 + u * 0.5f, y, bw / 2 - u * 0.5f, bh), "Sair")) Application.Quit();

            // vitrine apenas visual (evita abrir a seleção de carreta por toque acidental ao abrir o jogo)
            float sx = x + bw + 5 * u, sw = W - sx - 4 * u;
            if (sw > 40 * u)
            {
                float cw = Mathf.Min(sw, (H - 30 * u) * 1.6f), chh = cw / 1.6f;
                var big = new Rect(sx + (sw - cw) / 2, 6 * u, cw, chh);
                Card(big, Preview(game.TruckFile(Settings.Truck)), game.TruckName(Settings.Truck), false, false, null, false);
                float sw2 = (cw - 2 * u) / 2, sh2 = Mathf.Min(H - big.yMax - 14 * u, sw2 / 1.6f);
                if (sh2 > 12 * u)
                {
                    sw2 = Mathf.Min(sw2, sh2 * 1.6f);
                    int st = Mathf.Clamp(Settings.StartStop, 0, Mathf.Max(0, game.StopCount - 1));
                    Card(new Rect(big.x, big.yMax + 2 * u, sw2, sh2), Preview("Partida_" + st), game.StopName(st), false, false, null, false);
                    Card(new Rect(big.xMax - sh2 * 0.85f, big.yMax + 2 * u, sh2 * 0.85f, sh2), Portrait(Settings.StartChar), game.CharName(Settings.StartChar), false, false, null, false);
                }
            }
            UpdateBox(W, x, H - 21f * u, bw);
            small.alignment = TextAnchor.LowerRight;
            Lbl(new Rect(W * 0.4f, H - 10 * u, W * 0.6f - 3 * u, 4.5f * u), "versão " + Application.version, small);
            Lbl(new Rect(W * 0.3f, H - 5.5f * u, W * 0.7f - 3 * u, 5 * u), (Pad.Connected ? "Controle: A jogar · Y personagem · X partida · LB carreta   |   " : "") + "Mapa: © colaboradores do OpenStreetMap", small);
            small.alignment = TextAnchor.MiddleLeft;
        }

        void Trucks(float W, float H)
        {
            Title(W, 1 * u, "ESCOLHA A CARRETA", null);
            int n = game.TruckCount;
            float gx = 3 * u, cw = Mathf.Min((W - 12 * u - gx) / 2, (H - 36 * u) / 2 * 1.6f), ch = cw / 1.6f;
            float x0 = (W - (cw * 2 + gx)) / 2, y0 = 15 * u;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % 2) * (cw + gx), y0 + (i / 2) * (ch + gx), cw, ch);
                if (Card(r, Preview(game.TruckFile(i)), game.TruckName(i), Settings.Truck == i, Pad.Connected && cursor == i)) { PickTruck(i); }
            }
            float bw = 40 * u, bh = 8 * u;
            if (B(new Rect((W - bw) / 2, y0 + 2 * (ch + gx), bw, bh), "Voltar")) page = back;
        }

        void PickTruck(int i) { Settings.Truck = i; Settings.Save(); game.PreviewStart(); page = back; }

        void CombosPage(float W, float H)
        {
            Title(W, 1 * u, "COMBOS", "Aperte os dois botões em seguida (menos de 1 segundo)");
            float colW = Mathf.Min(62 * u, (W - 6 * u) / 2f);
            float x = (W - colW * 2f) / 2f, y = 21 * u, rowH = 6.4f * u;
            void Line(float cx, float cy, string a, string b)
            {
                GUI.DrawTexture(new Rect(cx, cy, colW - 2 * u, rowH - 0.8f * u), rr, ScaleMode.StretchToFill, true, 0, new Color(0.25f, 0.12f, 0.4f, 0.85f), 0, 1.4f * u);
                Lbl(new Rect(cx + 1.8f * u, cy, colW * 0.54f - 2 * u, rowH - 0.8f * u), a, lbl);
                GUI.color = new Color(1f, 0.85f, 0.2f);
                Lbl(new Rect(cx + colW * 0.54f, cy, colW * 0.46f - 2.5f * u, rowH - 0.8f * u), b, lbl);
                GUI.color = Color.white;
            }
            int fs = lbl.fontSize; lbl.fontSize = Mathf.RoundToInt(2.9f * u);
            Lbl(new Rect(x, y - 5 * u, colW - 2 * u, 5 * u), "ACROBACIAS", lbl);
            float yy = y;
            foreach (var c in Game.Combos) { Line(x, yy, Game.BtnName(c.a) + " + " + Game.BtnName(c.b), Kid.TrickTitle(c.move)); yy += rowH; }
            Lbl(new Rect(x + colW, y - 5 * u, colW - 2 * u, 5 * u), "DANÇANDO + BOTÃO", lbl);
            yy = y;
            foreach (var d in Game.DanceCombos)
            {
                Line(x + colW, yy, "DANÇAR + " + Game.BtnName(d.btn), d.move != null ? Kid.TrickTitle(d.move) : Kid.DanceNames[d.style]);
                yy += rowH;
            }
            Line(x + colW, yy, "DANÇAR de novo", "troca a dança"); yy += rowH;
            lbl.fontSize = fs;
            Lbl(new Rect(x, Mathf.Max(yy, y + rowH * Game.Combos.Length) + u, colW * 2f - 2 * u, 6 * u), "Manobras emendadas (uma logo depois da outra) contam SEQUÊNCIA; 5 seguidas = SUPER COMBO!", small);
            float bw = 40 * u, bh = 8 * u;
            if (B(new Rect((W - bw) / 2, H - bh - 3 * u, bw, bh), "Voltar")) page = back;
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
            Title(W, 1 * u, inGame ? "QUEM VAI JOGAR?" : "ESCOLHA O PERSONAGEM", null);
            int n = game.CharCount, cols = 5;
            float gx = 2 * u, cw = Mathf.Min(30 * u, (W - 8 * u - gx * (cols - 1)) / cols, (H - 30 * u - gx * 2) / (2 * 1.22f)), ch = cw * 1.22f;
            float x0 = (W - (cw * cols + gx * (cols - 1))) / 2, y0 = 15 * u;
            for (int i = 0; i < n; i++)
            {
                int c = i % cols, r = i / cols;
                var rect = new Rect(x0 + c * (cw + gx), y0 + r * (ch + gx), cw, ch);
                bool sel = inGame ? game.PlayerIndex == i && !game.Driving : Settings.StartChar == i;
                bool hover = Pad.Connected && cursor == i;
                // cartão com a foto
                GUI.color = sel ? new Color(0.95f, 0.45f, 0.1f) : hover ? new Color(0.95f, 0.25f, 0.6f) : new Color(0.22f, 0.12f, 0.38f, 0.95f);
                GUI.DrawTexture(rect, rr, ScaleMode.StretchToFill, true, 0, GUI.color, 0, 2.5f * u);
                GUI.color = Color.white;
                var pr = Portrait(i);
                var img = new Rect(rect.x + u, rect.y + u, rect.width - 2 * u, rect.width - 2 * u);
                if (pr != null) GUI.DrawTexture(img, pr, ScaleMode.ScaleToFit, true);
                lbl.alignment = TextAnchor.MiddleCenter; lbl.fontSize = Mathf.RoundToInt(Mathf.Min(3.4f * u, cw / Mathf.Max(6, game.CharName(i).Length) * 1.7f));
                Lbl(new Rect(rect.x, img.yMax, rect.width, rect.yMax - img.yMax), game.CharName(i), lbl);
                lbl.alignment = TextAnchor.MiddleLeft;
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && CanClick) PickChar(i);
            }
            float bw = 46 * u, bh = 9 * u, y = y0 + 2 * (ch + gx) + u;
            if (inGame)
            {
                if (B(new Rect(W / 2 - bw - u, y, bw, bh), game.Driving ? "SAIR DA CARRETA" : "DIRIGIR A CARRETA", true)) { game.ToggleDrive(true); page = Page.None; }
                if (B(new Rect(W / 2 + u, y, bw, bh), "Voltar")) page = Page.None;
            }
            else if (B(new Rect((W - bw) / 2, y, bw, bh), "Voltar")) page = back;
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
            Title(W, 1 * u, "PONTO DE PARTIDA", null);
            int n = game.StopCount, cols = 5;
            float gx = 2 * u, cw = Mathf.Min((W - 8 * u - gx * (cols - 1)) / cols, ((H - 34 * u) / 2) * 1.45f), ch = cw / 1.45f;
            float x0 = (W - (cw * cols + gx * (cols - 1))) / 2, y0 = 15 * u;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % cols) * (cw + gx), y0 + (i / cols) * (ch + gx), cw, ch);
                if (Card(r, Preview("Partida_" + i), game.StopName(i), Settings.StartStop == i, Pad.Connected && cursor == i))
                { Settings.StartStop = i; Settings.Save(); game.PreviewStart(); page = back; }
            }
            float bw = 40 * u, bh = 8 * u;
            if (B(new Rect((W - bw) / 2, y0 + ((n + cols - 1) / cols) * (ch + gx) + u, bw, bh), "Voltar")) page = back;
        }

        void SettingsPage(float W, float H)
        {
            Title(W, 1.5f * u, "AJUSTES", null);
            // duas colunas: rótulo em cima, controle embaixo — tudo cabe sem cortar em qualquer tela
            float gap = 4 * u, colW = Mathf.Min((W - 8 * u - gap) / 2, 62 * u);
            float x0 = (W - (colW * 2 + gap)) / 2, y0 = 16 * u, cellH = 12.2f * u, ctrlH = 6.6f * u;
            int cell = 0;
            Rect Cell(string name)
            {
                int col = cell / 4, row = cell % 4; cell++;
                float cx = x0 + col * (colW + gap), cy = y0 + row * cellH;
                Lbl(new Rect(cx, cy, colW, 4.4f * u), name, lbl);
                return new Rect(cx, cy + 4.6f * u, colW, ctrlH);
            }
            int Choice(string name, int cur, string[] opts)
            {
                var r = Cell(name);
                float w = r.width / opts.Length;
                for (int i = 0; i < opts.Length; i++)
                    if (B(new Rect(r.x + i * w, r.y, w - 0.8f * u, r.height), opts[i], cur == i)) cur = i;
                return cur;
            }
            Settings.Music = Slider(Cell("Música"), Settings.Music);
            Settings.Quality = Choice("Gráficos", Settings.Quality, Settings.QualityNames);
            Settings.Fps = Choice("Quadros por segundo", Settings.Fps == 30 ? 0 : 1, new[] { "30 (economia)", "60 (suave)" }) == 0 ? 30 : 60;
            Settings.CamMode = Choice("Câmera", Settings.CamMode, Settings.CamNames);
            Settings.CrewMode = Choice("Turma", Settings.CrewMode, Settings.CrewNames);
            Settings.TruckSpeed = Choice("Velocidade da carreta", Settings.TruckSpeed, Settings.TruckSpeedNames);
            Settings.SafeDrive = Choice("Dirigir", Settings.SafeDrive ? 0 : 1, new[] { "Modo seguro", "Livre" }) == 0;
            var sr = Cell("Sensibilidade da câmera");
            Settings.Sensitivity = Mathf.Lerp(0.4f, 2f, Slider(sr, Mathf.InverseLerp(0.4f, 2f, Settings.Sensitivity)));

            float by = y0 + 4 * cellH + 1.5f * u, bh = 8.2f * u;
            var up = game.updater;
            float okW = 34 * u, upW = 46 * u, tot = okW + (up != null ? upW + 3 * u : 0), bx = (W - tot) / 2;
            if (B(new Rect(bx, by, okW, bh), "OK", true)) { Settings.Save(); game.ApplySettings(); page = back; }
            if (up != null)
            {
                var ur = new Rect(bx + okW + 3 * u, by, upW, bh);
                if (up.Busy)
                {
                    GUI.color = new Color(0, 0, 0, 0.55f); GUI.DrawTexture(ur, rr);
                    GUI.color = new Color(0.3f, 0.85f, 0.4f);
                    GUI.DrawTexture(new Rect(ur.x, ur.y, ur.width * Mathf.Clamp01(up.Progress), ur.height), rr);
                    GUI.color = Color.white;
                    var oldA = small.alignment; small.alignment = TextAnchor.MiddleCenter;
                    Lbl(ur, up.Progress > 0 ? Mathf.RoundToInt(up.Progress * 100) + "%" : "...", small);
                    small.alignment = oldA;
                }
                else if (B(ur, up.Available ? "ATUALIZAR " + up.Latest : "Procurar versão nova", up.Available))
                {
                    if (up.Available) up.DownloadAndInstall(); else up.Check();
                }
                var oa = small.alignment; small.alignment = TextAnchor.UpperCenter;
                Lbl(new Rect(W * 0.1f, by + bh + 1f * u, W * 0.8f, 7f * u), "versão " + Application.version + (string.IsNullOrEmpty(up.Status) ? "" : "  ·  " + up.Status), small);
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
            Title(W, 3 * u, "PAUSA", null);
            float bw = Mathf.Min(66 * u, W * 0.8f), bh = 7.6f * u, x = (W - bw) / 2, y = 17 * u, gap = 9.2f * u, half = bw / 2 - 0.6f * u;
            if (B(new Rect(x, y, bw, bh * 1.1f), "Continuar", true)) { page = Page.None; game.Resume(); }
            y += gap + u;
            if (B(new Rect(x, y, bw, bh), "Trocar de personagem")) { cursor = game.PlayerIndex; Open(Page.Picker); }
            y += gap;
            if (B(new Rect(x, y, half, bh), "Ajustes")) Open(Page.Settings);
            if (B(new Rect(x + half + 1.2f * u, y, half, bh), game.TruckManual ? "Carreta: piloto auto" : "Recomeçar")) { if (game.TruckManual) game.TruckAuto(); else game.StartGame(); page = Page.None; game.Resume(); }
            y += gap;
            if (B(new Rect(x, y, half, bh), "Combos")) Open(Page.Combos);
            if (B(new Rect(x + half + 1.2f * u, y, half, bh), "Controles")) Open(Page.Controls);
            y += gap;
            if (B(new Rect(x, y, half, bh), "Próxima música")) game.NextMusic();
            if (B(new Rect(x + half + 1.2f * u, y, half, bh), "Menu principal")) game.GoMenu();
            y += gap;
            if (B(new Rect(x, y, half, bh), game.IsNight ? "Mudar para o dia" : "Mudar para a noite")) { game.ToggleNight(); page = Page.None; game.Resume(); }
            if (B(new Rect(x + half + 1.2f * u, y, half, bh), "Câmera: " + Settings.CamNames[Mathf.Clamp(Settings.CamMode, 0, Settings.CamNames.Length - 1)])) game.NextCamera();
            if (game.MusicTitle != "")
            {
                var oa = small.alignment; small.alignment = TextAnchor.UpperCenter;
                Lbl(new Rect(x, y + bh + 0.8f * u, bw, 5 * u), "♪ " + game.MusicTitle, small);
                small.alignment = oa;
            }
        }

        // ---------------- tela de controles (toque, teclado e controle) ----------------
        void ControlsPage(float W, float H)
        {
            Title(W, 1 * u, "CONTROLES", "A tela mostra só o essencial; no teclado e no controle os botões somem");
            float gap = 2 * u, colW = Mathf.Min((W - 6 * u - gap * 2) / 3, 40 * u), x0 = (W - (colW * 3 + gap * 2)) / 2, y0 = 21 * u;
            float rowH = 5.6f * u, headH = 6 * u;
            void Col(int i, string head, Color hc, (string k, string v)[] rows)
            {
                float cx = x0 + i * (colW + gap);
                GUI.DrawTexture(new Rect(cx, y0, colW, headH), rr, ScaleMode.StretchToFill, true, 0, hc, 0, 1.6f * u);
                var oa = lbl.alignment; lbl.alignment = TextAnchor.MiddleCenter;
                Lbl(new Rect(cx, y0, colW, headH), head, lbl); lbl.alignment = oa;
                for (int r = 0; r < rows.Length; r++)
                {
                    float cy = y0 + headH + 1.2f * u + r * rowH;
                    GUI.DrawTexture(new Rect(cx, cy, colW, rowH - 0.7f * u), rr, ScaleMode.StretchToFill, true, 0, new Color(0.25f, 0.12f, 0.4f, 0.85f), 0, 1.2f * u);
                    GUI.color = new Color(1f, 0.85f, 0.2f);
                    Lbl(new Rect(cx + 1.2f * u, cy, colW * 0.40f, rowH - 0.7f * u), rows[r].k, lbl);
                    GUI.color = Color.white;
                    Lbl(new Rect(cx + colW * 0.42f, cy, colW * 0.57f, rowH - 0.7f * u), rows[r].v, lbl);
                }
            }
            Col(0, "TOQUE", new Color(0.2f, 0.55f, 0.95f, 0.9f), new[] {
                ("Joystick", "mover (lado esquerdo)"), ("Arrastar", "girar a câmera (direita)"), ("PULAR", "pular"),
                ("CORRER", "alterna correr/andar"), ("MANOBRAS", "abre manobras e dança"), ("SUBIR/DIRIGIR", "aparecem perto da carreta"),
                ("II", "pausa, troca, câmera, noite"), ("Mapa", "toque para ampliar") });
            Col(1, "TECLADO", new Color(0.15f, 0.7f, 0.4f, 0.9f), new[] {
                ("WASD / setas", "mover"), ("Mouse", "câmera (botão direito)"), ("Espaço", "pular"), ("Shift", "correr / andar"),
                ("Q  E  R", "mortal, flip, pirueta"), ("Z  X  T", "rolar, deslizar, ninja"), ("G  F  V", "dançar, subir, dirigir"),
                ("C  N  Tab  Esc", "câmera, noite, trocar, pausa") });
            Col(2, "CONTROLE", new Color(0.95f, 0.35f, 0.6f, 0.9f), new[] {
                ("Analógicos", "mover / câmera"), ("A", "pular"), ("B", "dançar / subir / buzina"), ("X  Y", "mortal, flip"),
                ("RB", "correr / andar"), ("LB + A B X Y", "rolar, deslizar, pirueta, ninja"), ("D-pad", "↑dançar ↓dirigir ←câmera →trocar"),
                ("Start / Select", "pausa / dia e noite") });
            float bw = 40 * u, bh = 8 * u;
            if (B(new Rect((W - bw) / 2, H - bh - 2.5f * u, bw, bh), "Voltar")) page = back;
        }
    }
}
