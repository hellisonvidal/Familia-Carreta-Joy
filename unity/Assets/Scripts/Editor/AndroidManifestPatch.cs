#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace CarretaJoy.EditorTools
{
    /// <summary>
    /// Permissões e BroadcastReceiver explícito do atualizador no AndroidManifest gerado
    /// (instalar a versão nova do próprio jogo no Android 8 até Android 16).
    /// </summary>
    public class AndroidManifestPatch : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string mf = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(mf)) return;
            string s = File.ReadAllText(mf);

            string[] perms = {
                "android.permission.REQUEST_INSTALL_PACKAGES",
                "android.permission.UPDATE_PACKAGES_WITHOUT_USER_ACTION",
                "android.permission.INTERNET"
            };
            foreach (var p in perms)
            {
                if (s.Contains(p)) continue;
                int i = s.IndexOf("<application");
                if (i < 0) continue;
                s = s.Insert(i, "<uses-permission android:name=\"" + p + "\" />\n  ");
            }

            const string receiverName = "com.familia.carretajoy.CarretaInstallReceiver";
            if (!s.Contains(receiverName))
            {
                int closeApp = s.IndexOf("</application>");
                if (closeApp >= 0)
                {
                    s = s.Insert(closeApp,
                        "  <receiver android:name=\"" + receiverName + "\" android:exported=\"false\" />\n  ");
                }
            }

            File.WriteAllText(mf, s);
            UnityEngine.Debug.Log("[AndroidManifestPatch] Permissões e CarretaInstallReceiver aplicados em " + mf);
        }
    }
}
#endif
