using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting;

namespace CarretaJoy
{
    /// <summary>
    /// Atualizações por dentro do jogo: procura a última versão "unity-vX.Y.Z" no GitHub
    /// (com fallback automático para releases.atom se a API sofrer rate-limit 403 em IP móvel),
    /// baixa dentro do jogo (sem navegador) e instala.
    /// Android: PackageInstaller com receiver explícito (compatível até Android 16 / API 36).
    /// Windows: abre o instalador novo e fecha o jogo.
    /// </summary>
    public class Updater : MonoBehaviour
    {
        const string REPO = "hellisonvidal/Familia-Carreta-Joy";
        const string API = "https://api.github.com/repos/" + REPO + "/releases?per_page=30";
        const string ATOM = "https://github.com/" + REPO + "/releases.atom";

        public string Latest, Url, Status = "";
        public float Progress;
        public bool Busy, Available, Checked, Failed;
        long expectedSize;

        [Preserve, Serializable] class Asset { [Preserve] public string name; [Preserve] public string browser_download_url; [Preserve] public long size; }
        [Preserve, Serializable] class Release { [Preserve] public string tag_name; [Preserve] public bool draft; [Preserve] public Asset[] assets; }
        [Preserve, Serializable] class List { [Preserve] public Release[] items; }

        static string UserAgent => "CarretaJoy3D/" + Application.version;
        static bool IsWindows => Application.platform == RuntimePlatform.WindowsPlayer;

        void Awake()
        {
            // Limpa eventuais instaladores antigos deixados em cache após atualização concluída
            try
            {
                string dir = Path.Combine(IsWindows ? Path.GetTempPath() : Application.persistentDataPath, "atualizacao");
                if (Directory.Exists(dir))
                {
                    foreach (var f in Directory.GetFiles(dir))
                        try { File.Delete(f); } catch { }
                }
            }
            catch { }
        }

        public static Version Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return new Version(0, 0, 0);
            s = s.Trim();
            if (s.StartsWith("unity-v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
            else if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            if (!Version.TryParse(s.Trim(), out var v)) return new Version(0, 0, 0);
            return new Version(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build));
        }

        public void Check() { if (!Busy) StartCoroutine(CheckCo()); }

        IEnumerator CheckCo()
        {
            Busy = true; Failed = false; Status = "Procurando atualização...";
            var cur = Parse(Application.version);
            Version best = cur;
            string bestUrl = null;
            long bestSize = 0;
            bool apiOk = false;
            string apiErr = null;

            using (var r = UnityWebRequest.Get(API))
            {
                r.SetRequestHeader("User-Agent", UserAgent);
                r.SetRequestHeader("Accept", "application/vnd.github+json");
                r.timeout = 20;
                yield return r.SendWebRequest();
                if (r.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(r.downloadHandler.text))
                {
                    try
                    {
                        var list = JsonUtility.FromJson<List>("{\"items\":" + r.downloadHandler.text + "}");
                        foreach (var rel in list?.items ?? new Release[0])
                        {
                            if (rel == null || rel.draft || string.IsNullOrEmpty(rel.tag_name) || !rel.tag_name.StartsWith("unity-v")) continue;
                            var v = Parse(rel.tag_name);
                            if (v <= best) continue;
                            foreach (var a in rel.assets ?? new Asset[0])
                            {
                                if (a == null || string.IsNullOrEmpty(a.name) || string.IsNullOrEmpty(a.browser_download_url)) continue;
                                if (IsWindows ? a.name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                                              : a.name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                                {
                                    best = v; bestUrl = a.browser_download_url; bestSize = a.size;
                                }
                            }
                        }
                        apiOk = true;
                    }
                    catch (Exception e) { apiErr = "JSON: " + e.Message; }
                }
                else
                {
                    apiErr = r.responseCode > 0 ? ("HTTP " + r.responseCode) : r.error;
                }
            }

            // Fallback sem rate-limit: feed Atom público do GitHub (evita HTTP 403 em IP compartilhado 4G/5G)
            if (!apiOk)
            {
                Debug.LogWarning("[Updater] API GitHub falhou (" + apiErr + "), tentando releases.atom...");
                using (var r = UnityWebRequest.Get(ATOM))
                {
                    r.SetRequestHeader("User-Agent", UserAgent);
                    r.timeout = 20;
                    yield return r.SendWebRequest();
                    if (r.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(r.downloadHandler.text))
                    {
                        var matches = Regex.Matches(r.downloadHandler.text, @"releases/tag/(unity-v[0-9]+\.[0-9]+\.[0-9]+)");
                        var cands = new System.Collections.Generic.List<(Version ver, string tag)>();
                        var seen = new System.Collections.Generic.HashSet<string>();
                        foreach (Match m in matches)
                        {
                            string tag = m.Groups[1].Value;
                            if (!seen.Add(tag)) continue;
                            var v = Parse(tag);
                            if (v > cur) cands.Add((v, tag));
                        }
                        cands.Sort((a, b) => b.ver.CompareTo(a.ver));
                        int tries = Mathf.Min(3, cands.Count);
                        for (int i = 0; i < tries; i++)
                        {
                            string verStr = cands[i].tag.Substring("unity-v".Length);
                            string fname = IsWindows ? ("CarretaJoy3D-Setup-v" + verStr + ".exe") : ("CarretaJoy3D-v" + verStr + ".apk");
                            string candUrl = "https://github.com/" + REPO + "/releases/download/" + cands[i].tag + "/" + fname;
                            using (var h = UnityWebRequest.Head(candUrl))
                            {
                                h.SetRequestHeader("User-Agent", UserAgent);
                                h.redirectLimit = 10; h.timeout = 15;
                                yield return h.SendWebRequest();
                                if (h.result == UnityWebRequest.Result.Success)
                                {
                                    best = cands[i].ver;
                                    bestUrl = candUrl;
                                    long.TryParse(h.GetResponseHeader("Content-Length"), out bestSize);
                                    break;
                                }
                            }
                        }
                        apiOk = true;
                    }
                    else
                    {
                        string atomErr = r.responseCode > 0 ? ("HTTP " + r.responseCode) : r.error;
                        Busy = false; Checked = true; Failed = true;
                        Status = "Sem conexão para atualizar (" + atomErr + ")";
                        yield break;
                    }
                }
            }

            Busy = false; Checked = true;
            Available = !string.IsNullOrEmpty(bestUrl);
            Latest = Available ? best.ToString() : null;
            Url = bestUrl;
            expectedSize = bestSize;
            Status = Available
                ? "Nova versão " + Latest + " disponível!"
                : "Você já tem a versão mais nova (" + Application.version + ")";
        }

        public void DownloadAndInstall() { if (!Busy && Available && !string.IsNullOrEmpty(Url)) StartCoroutine(InstallCo()); }

        IEnumerator InstallCo()
        {
            Busy = true; Failed = false; Progress = 0;
            bool win = IsWindows;
            string dir = Path.Combine(win ? Path.GetTempPath() : Application.persistentDataPath, "atualizacao");
            string file = Path.Combine(dir, win ? "CarretaJoy3D-Setup.exe" : "CarretaJoy3D.apk");
            try
            {
                Directory.CreateDirectory(dir);
                if (File.Exists(file)) File.Delete(file);
            }
            catch (Exception e)
            {
                Failed = true; Status = "Erro ao preparar pasta: " + e.Message; Busy = false; yield break;
            }

            Status = "Baixando versão " + Latest + "...";
            using (var r = new UnityWebRequest(Url, UnityWebRequest.kHttpVerbGET))
            {
                r.SetRequestHeader("User-Agent", UserAgent);
                r.downloadHandler = new DownloadHandlerFile(file) { removeFileOnAbort = true };
                r.redirectLimit = 10;
                r.timeout = 0;
                var op = r.SendWebRequest();
                ulong lastBytes = 0;
                float lastProgressT = Time.unscaledTime;
                while (!op.isDone)
                {
                    ulong dl = r.downloadedBytes;
                    if (dl > lastBytes) { lastBytes = dl; lastProgressT = Time.unscaledTime; }
                    else if (Time.unscaledTime - lastProgressT > 45f)
                    {
                        r.Abort();
                        Failed = true; Status = "Download travou (sem resposta). Tente novamente."; Busy = false; yield break;
                    }
                    float p = expectedSize > 0 ? Mathf.Clamp01(dl / (float)expectedSize) : Mathf.Clamp01(r.downloadProgress);
                    Progress = p;
                    float mb = dl / (1024f * 1024f);
                    Status = expectedSize > 0
                        ? $"Baixando {Mathf.RoundToInt(p * 100)}% ({mb:F0}/{expectedSize / (1024f * 1024f):F0} MB)"
                        : $"Baixando {Mathf.RoundToInt(p * 100)}% ({mb:F0} MB)";
                    yield return null;
                }
                if (r.result != UnityWebRequest.Result.Success)
                {
                    Failed = true;
                    Status = "Falha ao baixar (" + (r.responseCode > 0 ? "HTTP " + r.responseCode : r.error) + ")";
                    Busy = false; yield break;
                }
            }

            // Confirma que o arquivo baixado está íntegro antes de acionar o instalador
            try
            {
                var fi = new FileInfo(file);
                if (!fi.Exists || fi.Length < 1024 * 1024 || (expectedSize > 0 && Math.Abs(fi.Length - expectedSize) > 1024))
                {
                    Failed = true;
                    Status = "Download incompleto. Tente novamente.";
                    Busy = false; yield break;
                }
            }
            catch (Exception e)
            {
                Failed = true; Status = "Erro ao verificar arquivo: " + e.Message; Busy = false; yield break;
            }

            Progress = 1;
            if (win)
            {
                Status = "Abrindo o instalador...";
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file)
                    {
                        UseShellExecute = true,
                        WorkingDirectory = dir
                    });
                }
                catch (Exception e)
                {
                    Failed = true; Status = "Erro ao abrir o instalador: " + e.Message; Busy = false; yield break;
                }
                yield return new WaitForSecondsRealtime(0.5f);
                Application.Quit();
                Busy = false; yield break;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidJavaClass up = null, player = null;
            AndroidJavaObject act = null;

            try
            {
                try
                {
                    up = new AndroidJavaClass("com.familia.carretajoy.CarretaUpdater");
                    player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    act = player.GetStatic<AndroidJavaObject>("currentActivity");
                }
                catch (Exception e)
                {
                    Failed = true; Status = "Erro no instalador Android: " + e.Message;
                    yield break;
                }

                // Check initial permission
                bool okPerm = false;
                try { okPerm = up.CallStatic<bool>("canInstall", act); }
                catch { okPerm = false; }

                if (!okPerm)
                {
                    Status = "Permita \"instalar apps\" para Carreta Joy 3D e volte ao jogo";
                    try { up.CallStatic("openInstallPermission", act); } catch { }

                    float t = 0;
                    while (t < 120f && !Failed)
                    {
                        yield return new WaitForSecondsRealtime(0.5f);
                        t += 0.5f;
                        bool canInstall = false;
                        try { canInstall = up.CallStatic<bool>("canInstall", act); } catch { }
                        if (canInstall) { okPerm = true; break; }
                    }
                    if (!okPerm) { Failed = true; Status = "Sem permissão para instalar apps"; }
                }

                if (Failed) yield break;

                // Start installation
                Status = "Preparando instalação...";
                try { up.CallStatic("install", act, file); }
                catch (Exception e) { Failed = true; Status = "Erro ao iniciar instalação: " + e.Message; }

                if (Failed) yield break;

                // Monitor installation
                float w = 0;
                bool instalou = false;
                while (w < 300f && !Failed)
                {
                    string st = "";
                    try { st = up.CallStatic<string>("getStatus") ?? ""; } catch { }

                    if (st == "preparando") Status = "Preparando pacote Android...";
                    else if (st == "instalando") Status = "Instalando atualização...";
                    else if (st == "confirmar") Status = "Toque em ATUALIZAR na janela do Android";
                    else if (st.StartsWith("erro_assinatura:")) { Failed = true; Status = st.Substring("erro_assinatura:".Length).Trim(); break; }
                    else if (st.StartsWith("erro_")) { Failed = true; int idx = st.IndexOf(':'); Status = idx > 0 ? st.Substring(idx + 1).Trim() : st; break; }
                    else if (st.StartsWith("erro")) { Failed = true; Status = "Não instalou: " + st; break; }
                    else if (st == "ok") { Status = "Atualizado! Abra o jogo de novo."; instalou = true; break; }

                    w += 0.5f;
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                if (!Failed && !instalou) { Failed = true; Status = "Instalação demorou demais. Tente novamente."; }
            }
            finally
            {
                act?.Dispose(); player?.Dispose(); up?.Dispose();
                Busy = false;
            }
#else
            Status = "Arquivo baixado em " + file;
            Busy = false;
#endif
        }
    }
}
