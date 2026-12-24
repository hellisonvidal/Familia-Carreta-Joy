using UnityEngine;

namespace CarretaJoy
{
    /// <summary>Menus: inicial, personagem, ponto de partida, ajustes, pausa e troca de personagem.
    /// Visual moderno: fundo em degradê suave, painéis de vidro, botões em pílula e cartões arredondados.</summary>
    public class MenuUI : MonoBehaviour
    {
        public enum Page { None, Main, Setup, Chars, Start, Settings, Pause, Picker, Trucks, Combos, Controls }
        public Page page = Page.Main;
        Page back = Page.Main;
        public Game game;
        Texture2D white, grad, glow;
        GUIStyle lbl, small;
        float u;
        int cursor;   // seleção pelo controle de videogame

        // ---- paleta ----
        static readonly Color Accent = new Color(1f, 0.72f, 0.16f);
        static readonly Color AccentDark = new Color(0.20f, 0.11f, 0.02f);
        static readonly Color Pink = new Color(1f, 0.42f, 0.62f);
        static readonly Color Cyan = new Color(0.30f, 0.78f, 0.96f);
        static readonly Color Surface = new Color(0.15f, 0.16f, 0.38f, 1f);
        static readonly Color Soft = new Color(1f, 1f, 1f, 0.72f);
        static readonly Color Glass = new Color(1f, 1f, 1f, 0.09f);

        enum Kind { Primary, Secondary, Ghost }

        void Awake()
        {
            white = Texture2D.whiteTexture;
            glow = TouchUI.MakeCircle(64);
            // fundo: azul-noite no pé, violeta no meio, índigo no topo
            grad = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color bot = new Color(0.05f, 0.06f, 0.19f), mid = new Color(0.20f, 0.12f, 0.38f), top = new Color(0.12f, 0.17f, 0.42f);
            for (int i = 0; i < 128; i++)
            {
                float t = i / 127f;
                Color c = t < 0.5f ? Color.Lerp(bot, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
                c.a = 1f;
                grad.SetPixel(0, i, c);
            }
            grad.Apply();
            unlockTime = Time.unscaledTime + 0.8f;
        }

        int openedFrame = -1;
        float unlockTime;
        bool CanClick => Time.frameCount != openedFrame && Time.unscaledTime >= unlockTime;
        public void Open(Page p)
        {
            openedFrame = Time.frameCount;
            unlockTime = Time.unscaledTime + 0.35f;
            if (p == Page.Setup || p == Page.Settings || p == Page.Chars || p == Page.Start || p == Page.Trucks || p == Page.Combos || p == Page.Controls) back = page;
            page = p;
        }

        void Styles()
        {
            var sa = SafeRect(); u = Mathf.Min(sa.width, sa.height) / 100f;
            if (lbl == null)
            {
                lbl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, wordWrap = false, normal = { textColor = Color.white } };
                small = new GUIStyle(lbl) { fontStyle = FontStyle.Normal, wordWrap = true };
            }
        }

        /// <summary>Área segura da tela (sem entalhe/câmera/cantos arredondados), em coordenadas da GUI.</summary>
        static Rect SafeRect()
        {
            var sa = Screen.safeArea;
            if (sa.width < 100 || sa.height < 100) return new Rect(0, 0, Screen.width, Screen.height);
            return new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
        }

        // ---------------- fundo ----------------
        void Background(float W, float H)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, W, H), grad);
            float t = Time.unscaledTime;
            Color[] cols = { Pink, Cyan, Accent, new Color(0.55f, 0.35f, 0.95f) };
            for (int i = 0; i < cols.Length; i++)
            {
                float s = (62f + 10f * Mathf.Sin(t * 0.5f + i)) * u;
                float cx = W * (0.12f + 0.26f * i) + Mathf.Sin(t * 0.25f + i * 1.7f) * 12f * u;
                float cy = H * (i % 2 == 0 ? 0.18f : 0.86f) + Mathf.Cos(t * 0.21f + i) * 8f * u;
                var c = cols[i]; c.a = 0.10f;
                GUI.color = c;
                GUI.DrawTexture(new Rect(cx - s / 2, cy - s / 2, s, s), glow);
            }
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (page == Page.None || game == null) return;
            Styles();
            GUI.depth = 0;
            Background(Screen.width, Screen.height);
            var g = SafeRect();
            GUI.BeginGroup(g);
            float W = g.width, H = g.height;
            switch (page)
            {
                case Page.Main: Main(W, H); break;
                case Page.Setup: Setup(W, H); break;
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

        // ---------------- peças de desenho ----------------
        void Round(Rect r, Color c, float radius)
        {
            GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, 0f, Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f));
        }

        void Outline(Rect r, Color c, float bw, float radius)
        {
            GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, bw, Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f));
        }

        void Shadow(Rect r, float radius)
        {
            Round(new Rect(r.x - 0.2f * u, r.y + 0.7f * u, r.width + 0.4f * u, r.height + 0.4f * u), new Color(0, 0, 0, 0.28f), radius);
        }

        void Panel(Rect r, float radius = -1f)
        {
            if (radius < 0) radius = 2.4f * u;
            Shadow(r, radius);
            Round(r, Glass, radius);
            Outline(r, new Color(1, 1, 1, 0.12f), 0.18f * u, radius);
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

        /// <summary>Texto que encolhe até caber no retângulo.</summary>
        void Txt(Rect r, string s, float sizeU, TextAnchor a, Color col, bool bold = true, bool wrap = false)
        {
            var st = bold ? lbl : small;
            var oa = st.alignment; var oc = st.normal.textColor; int of = st.fontSize; bool ow = st.wordWrap;
            st.alignment = a; st.normal.textColor = col; st.wordWrap = wrap;
            st.fontSize = FitSize(s, r.width, r.height, Mathf.RoundToInt(sizeU * u), st, wrap);
            GUI.Label(r, s, st);
            st.alignment = oa; st.normal.textColor = oc; st.fontSize = of; st.wordWrap = ow;
        }

        bool Pressed(Rect r) => Event.current.type == EventType.Repaint && Input.GetMouseButton(0) && r.Contains(Event.current.mousePosition);

        /// <summary>Botão em pílula. Retorna true quando clicado.</summary>
        bool Btn(Rect r, string s, Kind kind = Kind.Secondary, float sizeU = 3.8f)
        {
            bool press = Pressed(r);
            var d = press ? new Rect(r.x + 0.25f * u, r.y + 0.25f * u, r.width - 0.5f * u, r.height - 0.5f * u) : r;
            float rad = d.height / 2f;
            Color tc;
            if (kind == Kind.Primary)
            {
                Shadow(d, rad);
                Round(d, press ? new Color(0.92f, 0.60f, 0.08f) : Accent, rad);
                Round(new Rect(d.x + 0.6f * u, d.y + 0.35f * u, d.width - 1.2f * u, d.height * 0.42f), new Color(1, 1, 1, 0.16f), rad);   // brilho
                tc = AccentDark;
            }
            else if (kind == Kind.Secondary)
            {
                Shadow(d, rad);
                Round(d, new Color(1, 1, 1, press ? 0.26f : 0.14f), rad);
                Outline(d, new Color(1, 1, 1, 0.22f), 0.2f * u, rad);
                tc = Color.white;
            }
            else
            {
                Round(d, new Color(1, 1, 1, press ? 0.18f : 0.07f), rad);
                tc = Soft;
            }
            Txt(new Rect(d.x + 1.5f * u, d.y, d.width - 3f * u, d.height), s, sizeU, TextAnchor.MiddleCenter, tc);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && CanClick;
        }

        /// <summary>Cabeçalho das telas: botão Voltar à esquerda, título e subtítulo no centro. Retorna true se tocou em Voltar.</summary>
        bool Header(float W, string t, string s, bool showBack = true)
        {
            bool b = showBack && Btn(new Rect(0, 1.5f * u, 22 * u, 8 * u), "Voltar", Kind.Secondary, 3.4f);
            float tw = W - 48 * u;
            Txt(new Rect(24 * u, 0.8f * u, tw, 8.6f * u), t, 6.4f, TextAnchor.MiddleCenter, Color.white);
            if (s != null) Txt(new Rect(24 * u, 9f * u, tw, 4.6f * u), s, 3f, TextAnchor.MiddleCenter, Soft, false);
            Round(new Rect(W / 2 - 5 * u, 14.2f * u, 10 * u, 0.7f * u), Accent, 0.35f * u);
            return b;
        }

        readonly System.Collections.Generic.Dictionary<string, Texture2D> previews = new System.Collections.Generic.Dictionary<string, Texture2D>();
        Texture2D Preview(string name)
        {
            if (!previews.TryGetValue(name, out var t)) previews[name] = t = Resources.Load<Texture2D>("Previews/" + name);
            return t;
        }

        readonly System.Collections.Generic.Dictionary<int, Texture2D> portraits = new System.Collections.Generic.Dictionary<int, Texture2D>();
        Texture2D Portrait(int i)
        {
            if (!portraits.TryGetValue(i, out var t)) portraits[i] = t = Resources.Load<Texture2D>("Portraits/" + game.CharId(i));
            return t;
        }

        /// <summary>Cartão com foto arredondada e legenda. portrait=true: foto quadrada em cima e nome embaixo.</summary>
        bool Card(Rect r, Texture img, string caption, bool sel, bool hover = false, string tag = null, bool clickable = true, bool portrait = false)
        {
            float rad = 2.6f * u;
            Shadow(r, rad);
            Round(r, Surface, rad);
            if (portrait)
            {
                var ir = new Rect(r.x + 0.9f * u, r.y + 0.9f * u, r.width - 1.8f * u, r.width - 1.8f * u);
                Round(ir, new Color(1, 1, 1, 0.07f), 2f * u);
                if (img != null) GUI.DrawTexture(ir, img, ScaleMode.ScaleToFit, true);
                Txt(new Rect(r.x + 0.8f * u, ir.yMax, r.width - 1.6f * u, r.yMax - ir.yMax - 0.4f * u), caption, 3.3f, TextAnchor.MiddleCenter, Color.white);
            }
            else
            {
                if (img != null) GUI.DrawTexture(r, img, ScaleMode.ScaleAndCrop, true, 0f, Color.white, 0f, rad);
                float capH = Mathf.Max(5.6f * u, r.height * 0.17f);
                var bar = new Rect(r.x + 1f * u, r.yMax - capH - 1f * u, r.width - 2f * u, capH);
                Round(bar, new Color(0.04f, 0.05f, 0.16f, 0.74f), capH / 2f);
                Txt(new Rect(bar.x + 1.2f * u, bar.y, bar.width - 2.4f * u, bar.height), caption, 3.4f, TextAnchor.MiddleCenter, Color.white);
            }
            if (tag != null)
            {
                float tw = Mathf.Min(r.width * 0.7f, (tag.Length * 1.7f + 4f) * u);
                var tr = new Rect(r.x + 1.2f * u, r.y + 1.2f * u, tw, 4.4f * u);
                Round(tr, Accent, tr.height / 2f);
                Txt(tr, tag, 2.5f, TextAnchor.MiddleCenter, AccentDark);
            }
            if (sel)
            {
                Outline(r, Accent, 0.7f * u, rad);
                var br = new Rect(r.xMax - 13f * u, r.y + 1.2f * u, 11.8f * u, 4.4f * u);
                Round(br, Accent, br.height / 2f);
                Txt(br, "ATUAL", 2.4f, TextAnchor.MiddleCenter, AccentDark);
            }
            else if (hover)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7f);
                Outline(r, new Color(1f, 1f, 1f, pulse), 0.6f * u, rad);
            }
            return clickable && GUI.Button(r, GUIContent.none, GUIStyle.none) && CanClick;
        }

        /// <summary>Calcula uma grade de cartões que sempre cabe na tela.</summary>
        void GridLayout(float W, float H, int n, int cols, float aspect, float gap, float top, float bottomPad, out float cw, out float ch, out float x0)
        {
            int rows = Mathf.Max(1, (n + cols - 1) / cols);
            float byW = (W - 6 * u - gap * (cols - 1)) / cols;
            float byH = ((H - top - bottomPad - gap * (rows - 1)) / rows) * aspect;
            cw = Mathf.Max(8 * u, Mathf.Min(byW, byH)); ch = cw / aspect;
            int used = Mathf.Max(1, Mathf.Min(cols, n));
            x0 = (W - (cw * used + gap * (used - 1))) / 2f;
        }

        /// <summary>Aviso de versão nova: baixa e instala sem sair do jogo. Retorna a altura usada.</summary>
        float UpdateBox(float x, float y, float w)
        {
            var up = game.updater;
            if (up == null || w < 20 * u || !(up.Available || up.Busy || up.Failed)) return 0f;
            var r = new Rect(x, y, w, 8f * u);
            if (up.Busy)
            {
                Round(r, new Color(0, 0, 0, 0.45f), r.height / 2f);
                float pw = Mathf.Max(r.height, r.width * Mathf.Clamp01(up.Progress));
                Round(new Rect(r.x, r.y, pw, r.height), new Color(0.25f, 0.85f, 0.5f), r.height / 2f);
                Txt(r, up.Status, 3f, TextAnchor.MiddleCenter, Color.white);
            }
            else if (up.Available)
            {
                if (Btn(r, "Atualizar para " + up.Latest, Kind.Primary, 3.6f)) up.DownloadAndInstall();
            }
            else if (up.Failed)
            {
                if (Btn(r, "Procurar versão de novo", Kind.Secondary, 3.4f)) up.Check();
            }
            float used = r.height;
            if (!up.Busy && !string.IsNullOrEmpty(up.Status))
            {
                Txt(new Rect(x, r.yMax + 0.6f * u, w, 5f * u), up.Status, 2.6f, TextAnchor.MiddleCenter, Soft, false, true);
                used += 5.6f * u;
            }
            return used;
        }

        // ---------------- menu inicial ----------------
        void Logo(float x, float y, float maxW, float sizeU)
        {
            int fs = Mathf.RoundToInt(sizeU * u);
            var oa = lbl.alignment; int of = lbl.fontSize;
            lbl.alignment = TextAnchor.MiddleLeft; lbl.fontSize = fs;
            float total = lbl.CalcSize(new GUIContent("Carreta Joy")).x;
            if (total > maxW) { fs = Mathf.RoundToInt(fs * maxW / total); lbl.fontSize = fs; }
            float w1 = lbl.CalcSize(new GUIContent("Carreta")).x + fs * 0.32f;
            float hh = fs * 1.35f;
            var oc = lbl.normal.textColor;
            lbl.normal.textColor = new Color(0, 0, 0, 0.35f);
            GUI.Label(new Rect(x + 0.3f * u, y + 0.5f * u, maxW + 4 * u, hh), "Carreta", lbl);
            lbl.normal.textColor = Color.white;
            GUI.Label(new Rect(x, y, maxW + 4 * u, hh), "Carreta", lbl);
            lbl.normal.textColor = new Color(0, 0, 0, 0.35f);
            GUI.Label(new Rect(x + w1 + 0.3f * u, y + 0.5f * u, maxW, hh), "Joy", lbl);
            lbl.normal.textColor = Accent;
            GUI.Label(new Rect(x + w1, y, maxW, hh), "Joy", lbl);
            lbl.normal.textColor = oc; lbl.alignment = oa; lbl.fontSize = of;
        }

        /// <summary>Linha de escolha do menu inicial: legenda pequena, valor em destaque e um botão "Trocar".</summary>
        bool Selector(Rect r, string cap, string val)
        {
            bool press = Pressed(r);
            float rad = 2.4f * u;
            Shadow(r, rad);
            Round(r, new Color(1, 1, 1, press ? 0.20f : 0.11f), rad);
            Outline(r, new Color(1, 1, 1, 0.16f), 0.18f * u, rad);
            Round(new Rect(r.x + 1.1f * u, r.y + r.height * 0.22f, 0.8f * u, r.height * 0.56f), Accent, 0.4f * u);
            Txt(new Rect(r.x + 3f * u, r.y + 0.9f * u, r.width - 22f * u, 3.2f * u), cap.ToUpper(), 2.2f, TextAnchor.MiddleLeft, Accent);
            Txt(new Rect(r.x + 3f * u, r.y + 3.8f * u, r.width - 22f * u, r.height - 4.6f * u), val, 3.9f, TextAnchor.MiddleLeft, Color.white);
            var chip = new Rect(r.xMax - 16f * u, r.center.y - 2.6f * u, 14f * u, 5.2f * u);
            Round(chip, new Color(1, 1, 1, 0.16f), chip.height / 2f);
            Txt(chip, "Trocar", 2.6f, TextAnchor.MiddleCenter, Color.white);
            return GUI.Button(r, GUIContent.none, GUIStyle.none) && CanClick;
        }

        // ---------------- tela 1: modos de jogo e configurações ----------------
        void Main(float W, float H)
        {
            float leftW = Mathf.Min(70 * u, W * 0.44f);
            float x = 3 * u, bw = leftW - 3 * u;

            // etiqueta + logo
            var tagR = new Rect(x, 3f * u, 31 * u, 4.6f * u);
            Round(tagR, new Color(1, 1, 1, 0.10f), tagR.height / 2f);
            Txt(tagR, "PONTA GROSSA · PR", 2.5f, TextAnchor.MiddleCenter, Accent);
            Logo(x, 8f * u, bw, 11.5f);
            Round(new Rect(x + 0.3f * u, 23.5f * u, 12 * u, 0.9f * u), Accent, 0.45f * u);

            // modos de jogo (levam para a tela 2: configurar partida)
            float y = 27f * u;
            Txt(new Rect(x, y, bw, 3.6f * u), "MODOS DE JOGO", 2.4f, TextAnchor.MiddleLeft, Soft);
            y += 4.2f * u;
            if (Btn(new Rect(x, y, bw, 12f * u), "MODO LIVRE (PERSONAGENS)", Kind.Primary, 4.2f))
            {
                Settings.StartDriving = false; Settings.Save(); Open(Page.Setup);
            }
            y += 12f * u + 2.4f * u;
            if (Btn(new Rect(x, y, bw, 10.5f * u), "MODO MOTORISTA (CARRETA)", Kind.Secondary, 3.8f))
            {
                Settings.StartDriving = true; Settings.Save(); Open(Page.Setup);
            }
            y += 10.5f * u + 4.0f * u;

            // configurações e extras
            Txt(new Rect(x, y, bw, 3.6f * u), "CONFIGURAÇÕES", 2.4f, TextAnchor.MiddleLeft, Soft);
            y += 4.2f * u;
            float halfW = (bw - 1.8f * u) / 2f, bh = 8.4f * u;
            if (Btn(new Rect(x, y, halfW, bh), "Ajustes", Kind.Ghost, 3.2f)) Open(Page.Settings);
            if (Btn(new Rect(x + halfW + 1.8f * u, y, halfW, bh), "Combos", Kind.Ghost, 3.2f)) Open(Page.Combos);
            y += bh + 1.8f * u;
            if (Btn(new Rect(x, y, halfW, bh), "Controles", Kind.Ghost, 3.2f)) Open(Page.Controls);
            if (Btn(new Rect(x + halfW + 1.8f * u, y, halfW, bh), "Sair", Kind.Ghost, 3.2f)) Application.Quit();

            // vitrine à direita: carreta, partida e personagem
            float sx = x + leftW + 3 * u, sw = W - sx - 3 * u;
            float top = 4 * u;
            if (sw > 45 * u)
            {
                top += UpdateBox(sx, top, Mathf.Min(sw, 90 * u)) * 1f;
                if (top > 4 * u) top += 2.5f * u;
                float availH = H - top - 8 * u;
                float bigH = availH * 0.64f, cw = Mathf.Min(sw, bigH * 1.6f), chh = cw / 1.6f;
                var big = new Rect(sx + (sw - cw) / 2, top, cw, chh);
                Card(big, Preview(game.TruckFile(Settings.Truck)), game.TruckName(Settings.Truck), false, false, "Sua carreta", false);
                float gap = 2.5f * u, sw2 = (cw - gap) / 2, sh2 = Mathf.Min(availH - chh - gap, sw2 / 1.5f);
                if (sh2 > 14 * u)
                {
                    sw2 = Mathf.Min(sw2, sh2 * 1.5f);
                    int st = Mathf.Clamp(Settings.StartStop, 0, Mathf.Max(0, game.StopCount - 1));
                    Card(new Rect(big.x, big.yMax + gap, sw2, sh2), Preview("Partida_" + st), game.StopName(st), false, false, "Partida", false);
                    Card(new Rect(big.x + sw2 + gap, big.yMax + gap, sw2, sh2), Portrait(Settings.StartChar), game.CharName(Settings.StartChar), false, false, "Personagem", false);
                }
            }
            else UpdateBox(x, H - 16 * u, bw);

            // rodapé
            Txt(new Rect(W * 0.35f, H - 10.5f * u, W * 0.65f - 3 * u, 4.5f * u), "versão " + Application.version, 2.6f, TextAnchor.MiddleRight, Soft, false);
            Txt(new Rect(W * 0.25f, H - 6f * u, W * 0.75f - 3 * u, 4.5f * u),
                (Pad.Connected ? "Controle: A configurar · Y personagem · X partida · LB carreta   |   " : "") + "Mapa: © OpenStreetMap", 2.6f, TextAnchor.MiddleRight, Soft, false);
        }

        // ---------------- tela 2: configurações de jogo (partida) ----------------
        void Setup(float W, float H)
        {
            if (Header(W, "Configurar partida", "Escolha personagem, carreta e como jogar")) { page = Page.Main; return; }
            float pad = 3 * u, top = 16.5f * u;
            bool wide = W > H * 1.15f;
            float colW = wide ? (W - pad * 3) * 0.5f : W - pad * 2;
            float xL = pad, y = top;
            float rh = 9.2f * u, rg = 1.8f * u;

            // controlar personagens ou carreta
            Txt(new Rect(xL, y, colW, 3.5f * u), "CONTROLAR AO INICIAR", 2.3f, TextAnchor.MiddleLeft, Accent);
            y += 4f * u;
            float hw = (colW - 1.6f * u) / 2f;
            if (Btn(new Rect(xL, y, hw, 7.6f * u), "Personagens", !Settings.StartDriving ? Kind.Primary : Kind.Ghost, 3.1f)) { Settings.StartDriving = false; Settings.Save(); }
            if (Btn(new Rect(xL + hw + 1.6f * u, y, hw, 7.6f * u), "Carreta", Settings.StartDriving ? Kind.Primary : Kind.Ghost, 3.1f)) { Settings.StartDriving = true; Settings.Save(); }
            y += 7.6f * u + 2.4f * u;

            // escolhas principais
            if (Selector(new Rect(xL, y, colW, rh), "Personagem", game.CharName(Settings.StartChar))) Open(Page.Chars); y += rh + rg;
            if (Selector(new Rect(xL, y, colW, rh), "Carreta", game.TruckName(Settings.Truck))) Open(Page.Trucks); y += rh + rg;
            if (Selector(new Rect(xL, y, colW, rh), "Ponto de partida", game.StopName(Settings.StartStop))) Open(Page.Start); y += rh + 2.4f * u;

            float xR = wide ? pad * 2 + colW : pad;
            float yR = wide ? top : y;

            // turma e ritmo da carreta
            Txt(new Rect(xR, yR, colW, 3.5f * u), "COMPORTAMENTO DA TURMA", 2.3f, TextAnchor.MiddleLeft, Accent);
            yR += 4f * u;
            float cw3 = (colW - 2 * 1.2f * u) / 3f;
            for (int i = 0; i < Settings.CrewNames.Length; i++)
                if (Btn(new Rect(xR + i * (cw3 + 1.2f * u), yR, cw3, 7.2f * u), Settings.CrewNames[i], Settings.CrewMode == i ? Kind.Primary : Kind.Ghost, 2.5f))
                { Settings.CrewMode = i; Settings.Save(); }
            yR += 7.2f * u + 2.6f * u;

            Txt(new Rect(xR, yR, colW, 3.5f * u), "VELOCIDADE DA CARRETA", 2.3f, TextAnchor.MiddleLeft, Accent);
            yR += 4f * u;
            for (int i = 0; i < Settings.TruckSpeedNames.Length; i++)
                if (Btn(new Rect(xR + i * (cw3 + 1.2f * u), yR, cw3, 7.2f * u), Settings.TruckSpeedNames[i], Settings.TruckSpeed == i ? Kind.Primary : Kind.Ghost, 2.6f))
                { Settings.TruckSpeed = i; Settings.Save(); }
            yR += 7.2f * u + 3.2f * u;

            // botão grande JOGAR
            if (Btn(new Rect(xR, yR, colW, 13f * u), "JOGAR!", Kind.Primary, 6f)) game.StartGame();
        }

        // ---------------- carretas ----------------
        void Trucks(float W, float H)
        {
            if (Header(W, "Escolha a carreta", "Toque na sua favorita")) page = back;
            int n = game.TruckCount, cols = 2;
            float gap = 3.5f * u; GridLayout(W, H, n, cols, 1.6f, gap, 18 * u, 4 * u, out float cw, out float ch, out float x0);
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % cols) * (cw + gap), 18 * u + (i / cols) * (ch + gap), cw, ch);
                if (Card(r, Preview(game.TruckFile(i)), game.TruckName(i), Settings.Truck == i, Pad.Connected && cursor == i)) PickTruck(i);
            }
        }

        void PickTruck(int i) { Settings.Truck = i; Settings.Save(); game.PreviewStart(); page = back; }

        // ---------------- combos ----------------
        void CombosPage(float W, float H)
        {
            if (Header(W, "Combos secretos", "Dois botões rápidos = mágica!")) page = back;
            float colW = Mathf.Min(74 * u, (W - 8 * u) / 2f);
            float x = (W - colW * 2f) / 2f, y = 24f * u;
            int rowsL = Game.Combos.Length, rowsR = Game.DanceCombos.Length + 1;
            float rowH = Mathf.Min(7.4f * u, (H - y - 14 * u) / Mathf.Max(rowsL, rowsR));
            void Line(float cx, float cy, string a, string b)
            {
                var rr2 = new Rect(cx, cy, colW - 2 * u, rowH - 1f * u);
                Round(rr2, Glass, rr2.height / 2f);
                Outline(rr2, new Color(1, 1, 1, 0.10f), 0.16f * u, rr2.height / 2f);
                Txt(new Rect(cx + 2.4f * u, cy, colW * 0.52f - 2 * u, rowH - 1f * u), a, 3.1f, TextAnchor.MiddleLeft, Color.white);
                Txt(new Rect(cx + colW * 0.54f, cy, colW * 0.46f - 4.5f * u, rowH - 1f * u), b, 3.1f, TextAnchor.MiddleLeft, Accent);
            }
            Txt(new Rect(x + 1 * u, y - 5.6f * u, colW - 2 * u, 5 * u), "ACROBACIAS", 3f, TextAnchor.MiddleLeft, Cyan);
            float yy = y;
            foreach (var c in Game.Combos) { Line(x, yy, Game.BtnName(c.a) + " + " + Game.BtnName(c.b), Kid.TrickTitle(c.move)); yy += rowH; }
            float yl = yy;
            Txt(new Rect(x + colW + 1 * u, y - 5.6f * u, colW - 2 * u, 5 * u), "DANÇANDO + BOTÃO", 3f, TextAnchor.MiddleLeft, Pink);
            yy = y;
            foreach (var d in Game.DanceCombos)
            {
                Line(x + colW, yy, "Dançar + " + Game.BtnName(d.btn), d.move != null ? Kid.TrickTitle(d.move) : Kid.DanceNames[d.style]);
                yy += rowH;
            }
            Line(x + colW, yy, "Dançar de novo", "troca a dança"); yy += rowH;
            var tip = new Rect(x, Mathf.Max(yy, yl) + 2 * u, colW * 2f - 2 * u, 7.5f * u);
            Round(tip, new Color(Accent.r, Accent.g, Accent.b, 0.16f), tip.height / 2f);
            Txt(new Rect(tip.x + 3 * u, tip.y, tip.width - 6 * u, tip.height), "Dica: emende manobras (uma logo após a outra) e some SEQUÊNCIA x5 = SUPER COMBO!", 3f, TextAnchor.MiddleCenter, Accent);
        }

        // ---------------- personagens ----------------
        void Chars(float W, float H)
        {
            bool inGame = page == Page.Picker;
            if (Header(W, inGame ? "Quem vai jogar?" : "Escolha seu personagem", inGame ? "Toque para trocar" : "Escolha quem vai pilotar!")) page = inGame ? Page.None : back;
            int n = game.CharCount, cols = 5;
            float gap = 3f * u; GridLayout(W, H, n, cols, 0.8f, gap, 18 * u, inGame ? 13 * u : 4 * u, out float cw, out float ch, out float x0);
            float y0 = 18 * u;
            for (int i = 0; i < n; i++)
            {
                var rect = new Rect(x0 + (i % cols) * (cw + gap), y0 + (i / cols) * (ch + gap), cw, ch);
                bool sel = inGame ? game.PlayerIndex == i && !game.Driving : Settings.StartChar == i;
                if (Card(rect, Portrait(i), game.CharName(i), sel, Pad.Connected && cursor == i, null, true, true)) PickChar(i);
            }
            if (inGame)
            {
                float bw = 62 * u, bh = 9.5f * u;
                if (Btn(new Rect((W - bw) / 2, H - bh - 1.5f * u, bw, bh), game.Driving ? "Sair da carreta" : "Dirigir a carreta", Kind.Primary, 4f)) { game.ToggleDrive(true); page = Page.None; }
            }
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

        // ---------------- ponto de partida ----------------
        void StartPage(float W, float H)
        {
            if (Header(W, "Ponto de partida", "Onde a festa começa!")) page = back;
            int n = game.StopCount, cols = 5;
            float gap = 3f * u; GridLayout(W, H, n, cols, 1.5f, gap, 18 * u, 4 * u, out float cw, out float ch, out float x0);
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + (i % cols) * (cw + gap), 18 * u + (i / cols) * (ch + gap), cw, ch);
                if (Card(r, Preview("Partida_" + i), game.StopName(i), Settings.StartStop == i, Pad.Connected && cursor == i))
                { Settings.StartStop = i; Settings.Save(); game.PreviewStart(); page = back; }
            }
        }

        // ---------------- ajustes ----------------
        void SettingsPage(float W, float H)
        {
            if (Header(W, "Ajustes", "Personalize sua diversão!")) { Settings.Save(); game.ApplySettings(); page = back; }
            float gap = 3f * u, colW = Mathf.Min((W - 8 * u - gap) / 2, 80 * u);
            float x0 = (W - (colW * 2 + gap)) / 2, y0 = 17.5f * u, cellH = 14f * u, cellGap = 2f * u;
            int cell = 0;
            Rect Cell(string name)
            {
                int col = cell / 4, row = cell % 4; cell++;
                var cr = new Rect(x0 + col * (colW + gap), y0 + row * (cellH + cellGap), colW, cellH);
                Panel(cr);
                Txt(new Rect(cr.x + 2.4f * u, cr.y + 0.8f * u, cr.width - 4 * u, 4f * u), name, 2.9f, TextAnchor.MiddleLeft, Soft);
                return new Rect(cr.x + 2f * u, cr.y + 5.4f * u, cr.width - 4f * u, 7.2f * u);
            }
            int Choice(string name, int cur, string[] opts)
            {
                var r = Cell(name);
                Round(r, new Color(0, 0, 0, 0.25f), r.height / 2f);
                float w = r.width / opts.Length;
                for (int i = 0; i < opts.Length; i++)
                {
                    var seg = new Rect(r.x + i * w + 0.3f * u, r.y + 0.3f * u, w - 0.6f * u, r.height - 0.6f * u);
                    bool on = cur == i;
                    if (on) Round(seg, Accent, seg.height / 2f);
                    Txt(new Rect(seg.x + 0.8f * u, seg.y, seg.width - 1.6f * u, seg.height), opts[i], 3.2f, TextAnchor.MiddleCenter, on ? AccentDark : Color.white);
                    if (GUI.Button(seg, GUIContent.none, GUIStyle.none) && CanClick) cur = i;
                }
                return cur;
            }
            Settings.Music = Slider(Cell("Música"), Settings.Music);
            Settings.Quality = Choice("Gráficos", Settings.Quality, Settings.QualityNames);
            Settings.Fps = Choice("FPS", Settings.Fps == 30 ? 0 : 1, new[] { "30 (economia)", "60 (suave)" }) == 0 ? 30 : 60;
            Settings.CamMode = Choice("Câmera", Settings.CamMode, Settings.CamNames);
            Settings.CrewMode = Choice("Turma", Settings.CrewMode, Settings.CrewNames);
            Settings.TruckSpeed = Choice("Velocidade da carreta", Settings.TruckSpeed, Settings.TruckSpeedNames);
            Settings.SafeDrive = Choice("Dirigir", Settings.SafeDrive ? 0 : 1, new[] { "Modo seguro", "Livre" }) == 0;
            var sr = Cell("Sensibilidade");
            Settings.Sensitivity = Mathf.Lerp(0.4f, 2f, Slider(sr, Mathf.InverseLerp(0.4f, 2f, Settings.Sensitivity)));

            float by = y0 + 4 * (cellH + cellGap) + 1.5f * u, bh = 9f * u;
            var up = game.updater;
            float okW = 42 * u, upW = 56 * u, tot = okW + (up != null ? upW + 3 * u : 0), bx = (W - tot) / 2;
            if (Btn(new Rect(bx, by, okW, bh), "Salvar e voltar", Kind.Primary, 3.8f)) { Settings.Save(); game.ApplySettings(); page = back; }
            if (up != null)
            {
                var ur = new Rect(bx + okW + 3 * u, by, upW, bh);
                if (up.Busy)
                {
                    Round(ur, new Color(0, 0, 0, 0.45f), ur.height / 2f);
                    Round(new Rect(ur.x, ur.y, Mathf.Max(ur.height, ur.width * Mathf.Clamp01(up.Progress)), ur.height), new Color(0.25f, 0.85f, 0.5f), ur.height / 2f);
                    Txt(ur, up.Progress > 0 ? Mathf.RoundToInt(up.Progress * 100) + "%" : "...", 3.4f, TextAnchor.MiddleCenter, Color.white);
                }
                else if (Btn(ur, up.Available ? "Atualizar para " + up.Latest : "Procurar versão", up.Available ? Kind.Primary : Kind.Secondary, 3.6f))
                {
                    if (up.Available) up.DownloadAndInstall(); else up.Check();
                }
                Txt(new Rect(W * 0.1f, by + bh + 1f * u, W * 0.8f, 4.6f * u), "versão " + Application.version + (string.IsNullOrEmpty(up.Status) ? "" : "  ·  " + up.Status), 2.6f, TextAnchor.MiddleCenter, Soft, false);
            }
        }

        float Slider(Rect r, float v)
        {
            // trilho fino com bolinha grande (fácil de usar com o dedo)
            float th = 1.5f * u, knob = 5f * u;
            var track = new Rect(r.x + knob / 2, r.center.y - th / 2, r.width - knob, th);
            Round(track, new Color(1, 1, 1, 0.22f), th / 2f);
            Round(new Rect(track.x, track.y, track.width * v, th), Accent, th / 2f);
            float kx = track.x + track.width * v;
            var kr = new Rect(kx - knob / 2, r.center.y - knob / 2, knob, knob);
            Round(new Rect(kr.x, kr.y + 0.4f * u, kr.width, kr.height), new Color(0, 0, 0, 0.3f), knob / 2f);
            Round(kr, Color.white, knob / 2f);
            Round(new Rect(kr.x + knob * 0.3f, kr.y + knob * 0.3f, knob * 0.4f, knob * 0.4f), Accent, knob);
            Txt(new Rect(r.xMax - 12 * u, r.y - 5f * u, 12 * u, 4f * u), Mathf.RoundToInt(v * 100) + "%", 2.8f, TextAnchor.MiddleRight, Accent);
            var e = Event.current;
            if (CanClick && track.width > 0.001f && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && new Rect(r.x - 3 * u, r.y - 1f * u, r.width + 6 * u, r.height + 2f * u).Contains(e.mousePosition))
            { v = Mathf.Clamp01((e.mousePosition.x - track.x) / track.width); e.Use(); }
            return v;
        }

        // ---------------- pausa ----------------
        void Pause(float W, float H)
        {
            Txt(new Rect(0, 1.5f * u, W, 10 * u), "Pausa", 8f, TextAnchor.MiddleCenter, Color.white);
            Txt(new Rect(0, 11.5f * u, W, 5 * u), "O jogo está esperando você", 3.2f, TextAnchor.MiddleCenter, Soft, false);
            Round(new Rect(W / 2 - 5 * u, 17.2f * u, 10 * u, 0.7f * u), Accent, 0.35f * u);
            float bw = Mathf.Min(78 * u, W * 0.88f), bh = 8.2f * u, x = (W - bw) / 2, y = 20.5f * u, gap = 1.8f * u, half = (bw - gap) / 2;
            if (Btn(new Rect(x, y, bw, bh * 1.3f), "Continuar", Kind.Primary, 4.8f)) { page = Page.None; game.Resume(); }
            y += bh * 1.3f + gap + 1.2f * u;
            if (Btn(new Rect(x, y, bw, bh), "Trocar de personagem")) { cursor = game.PlayerIndex; Open(Page.Picker); }
            y += bh + gap;
            if (Btn(new Rect(x, y, half, bh), "Ajustes")) Open(Page.Settings);
            if (Btn(new Rect(x + half + gap, y, half, bh), game.TruckManual ? "Carreta: piloto auto" : "Recomeçar"))
            { if (game.TruckManual) game.TruckAuto(); else game.StartGame(); page = Page.None; game.Resume(); }
            y += bh + gap;
            if (Btn(new Rect(x, y, half, bh), "Combos")) Open(Page.Combos);
            if (Btn(new Rect(x + half + gap, y, half, bh), "Controles")) Open(Page.Controls);
            y += bh + gap;
            if (Btn(new Rect(x, y, half, bh), "Próxima música")) game.NextMusic();
            if (Btn(new Rect(x + half + gap, y, half, bh), "Menu principal")) game.GoMenu();
            y += bh + gap;
            if (Btn(new Rect(x, y, half, bh), game.IsNight ? "Mudar para o dia" : "Mudar para a noite")) { game.ToggleNight(); page = Page.None; game.Resume(); }
            if (Btn(new Rect(x + half + gap, y, half, bh), "Câmera: " + Settings.CamNames[Mathf.Clamp(Settings.CamMode, 0, Settings.CamNames.Length - 1)])) game.NextCamera();
            if (game.MusicTitle != "")
                Txt(new Rect(x, y + bh + 1.5f * u, bw, 5f * u), "Tocando: " + game.MusicTitle, 2.9f, TextAnchor.MiddleCenter, Accent, false);
        }

        // ---------------- tela de controles (toque, teclado e controle) ----------------
        void ControlsPage(float W, float H)
        {
            if (Header(W, "Controles", "Tudo que você precisa saber")) page = back;
            float gap = 3 * u, colW = Mathf.Min((W - 8 * u - gap * 2) / 3, 62 * u), x0 = (W - (colW * 3 + gap * 2)) / 2, y0 = 18f * u;
            float headH = 7f * u, rowH = Mathf.Min(7f * u, (H - y0 - headH - 5 * u) / 8f);
            void Col(int i, string head, Color hc, (string k, string v)[] rows)
            {
                float cx = x0 + i * (colW + gap);
                var hr = new Rect(cx, y0, colW, headH);
                Shadow(hr, headH / 2f);
                Round(hr, hc, headH / 2f);
                Txt(hr, head, 3.6f, TextAnchor.MiddleCenter, new Color(0.08f, 0.06f, 0.12f));
                for (int r = 0; r < rows.Length; r++)
                {
                    float cy = y0 + headH + 1.6f * u + r * rowH;
                    var rr2 = new Rect(cx, cy, colW, rowH - 0.9f * u);
                    Round(rr2, r % 2 == 0 ? Glass : new Color(1, 1, 1, 0.05f), 1.6f * u);
                    Txt(new Rect(cx + 1.6f * u, cy, colW * 0.38f, rowH - 0.9f * u), rows[r].k, 2.9f, TextAnchor.MiddleLeft, hc);
                    Txt(new Rect(cx + colW * 0.41f, cy, colW * 0.57f, rowH - 0.9f * u), rows[r].v, 2.8f, TextAnchor.MiddleLeft, Color.white, false);
                }
            }
            Col(0, "TOQUE", Cyan, new[] {
                ("Joystick", "mover (lado esquerdo)"), ("Arrastar", "girar a câmera (direita)"), ("PULAR", "pular / parkour"),
                ("CORRER", "alterna correr/andar"), ("MANOBRAS", "abre acrobacias e dança"), ("SUBIR/DIRIGIR", "perto da carreta"),
                ("Botão II", "pausa, troca, câmera, dia/noite"), ("Mapa", "toque para ampliar") });
            Col(1, "TECLADO", new Color(0.40f, 0.85f, 0.55f), new[] {
                ("WASD / setas", "mover"), ("Mouse (dir.)", "câmera"), ("Espaço", "pular / parkour"), ("Shift", "correr / andar"),
                ("Q  E  R", "mortal, flip, pirueta"), ("Z  X  T", "rolar, deslizar, ninja"), ("G  F  V", "dançar, subir, dirigir"),
                ("C N Tab Esc", "câmera, dia/noite, trocar, pausa") });
            Col(2, "CONTROLE", Pink, new[] {
                ("Analógicos", "mover / câmera"), ("A", "pular / parkour"), ("B", "dançar / subir / buzina"), ("X  Y", "mortal, flip"),
                ("RB", "correr / andar"), ("LB + A B X Y", "rolar, deslizar, pirueta, ninja"), ("D-pad", "cima dança · baixo dirige · esq. câmera · dir. troca"),
                ("Start / Select", "pausa / dia e noite") });
        }

        void OnDestroy()
        {
            if (glow != null) Destroy(glow);
            if (grad != null) Destroy(grad);
        }
    }
}
