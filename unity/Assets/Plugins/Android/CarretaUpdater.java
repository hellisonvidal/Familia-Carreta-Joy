package com.familia.carretajoy;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageInstaller;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.lang.ref.WeakReference;

/**
 * Atualizador da Carreta Joy 3D: instala o APK novo pela API oficial do Android (PackageInstaller).
 * Usa BroadcastReceiver explícito (CarretaInstallReceiver) registrado no AndroidManifest para
 * compatibilidade total com Android 8 até Android 16 (targetSdkVersion 36 / FLAG_MUTABLE).
 */
public class CarretaUpdater {
    public static volatile String status = "";
    private static volatile WeakReference<Activity> activityRef = new WeakReference<>(null);

    static Activity getActivity() {
        WeakReference<Activity> ref = activityRef;
        return ref != null ? ref.get() : null;
    }

    public static boolean canInstall(Activity a) {
        if (a == null) return false;
        if (Build.VERSION.SDK_INT >= 26) return a.getPackageManager().canRequestPackageInstalls();
        return true;
    }

    public static void openInstallPermission(Activity a) {
        if (a == null) return;
        try {
            Intent i = new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName()));
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            a.startActivity(i);
        } catch (Exception e) {
            status = "erro: " + e.getMessage();
        }
    }

    public static String getStatus() { return status; }

    public static void install(final Activity a, final String path) {
        if (a == null) {
            status = "erro: Activity indisponível";
            return;
        }
        activityRef = new WeakReference<>(a);
        status = "preparando";
        new Thread(new Runnable() {
            public void run() {
                PackageInstaller pi = null;
                PackageInstaller.Session session = null;
                int sessionId = -1;
                InputStream in = null;
                OutputStream out = null;
                try {
                    File file = new File(path);
                    if (!file.exists() || file.length() < 1024 * 1024) {
                        status = "erro: arquivo APK incompleto ou não encontrado";
                        return;
                    }
                    Context appCtx = a.getApplicationContext();
                    pi = appCtx.getPackageManager().getPackageInstaller();
                    PackageInstaller.SessionParams params =
                            new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
                    params.setAppPackageName(appCtx.getPackageName());
                    params.setSize(file.length());
                    if (Build.VERSION.SDK_INT >= 26) {
                        params.setInstallReason(PackageManager.INSTALL_REASON_USER);
                    }
                    if (Build.VERSION.SDK_INT >= 31) {
                        params.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);
                    }
                    sessionId = pi.createSession(params);
                    session = pi.openSession(sessionId);

                    in = new FileInputStream(file);
                    out = session.openWrite("base.apk", 0, file.length());
                    byte[] buf = new byte[1 << 16];
                    int n;
                    while ((n = in.read(buf)) > 0) {
                        out.write(buf, 0, n);
                    }
                    session.fsync(out);
                    out.close(); out = null;
                    in.close(); in = null;

                    // Intent explícito (com ComponentName): obrigatório para FLAG_MUTABLE no Android 14+ (API 34+)
                    Intent it = new Intent(appCtx, CarretaInstallReceiver.class);
                    it.setAction(appCtx.getPackageName() + ".INSTALL_STATUS");
                    int flags = PendingIntent.FLAG_UPDATE_CURRENT;
                    if (Build.VERSION.SDK_INT >= 31) flags |= PendingIntent.FLAG_MUTABLE;
                    PendingIntent pend = PendingIntent.getBroadcast(appCtx, sessionId, it, flags);

                    status = "instalando";
                    session.commit(pend.getIntentSender());
                    session.close(); session = null;
                } catch (Exception e) {
                    status = "erro: " + e.getMessage();
                    if (session != null) {
                        try { session.abandon(); } catch (Exception ignored) {}
                        try { session.close(); } catch (Exception ignored) {}
                    } else if (pi != null && sessionId >= 0) {
                        try { pi.abandonSession(sessionId); } catch (Exception ignored) {}
                    }
                } finally {
                    if (out != null) { try { out.close(); } catch (Exception ignored) {} }
                    if (in != null) { try { in.close(); } catch (Exception ignored) {} }
                }
            }
        }).start();
    }
}
