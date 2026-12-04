package com.familia.carretajoy;

import android.app.Activity;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageInstaller;
import android.os.Build;

/**
 * Receptor explícito declarado no AndroidManifest.xml para resultados do PackageInstaller.
 * Necessário no Android 14+ (targetSdkVersion >= 34), que exige Intent explícito (com ComponentName)
 * quando PendingIntent usa FLAG_MUTABLE.
 */
public class CarretaInstallReceiver extends BroadcastReceiver {
    @Override
    public void onReceive(Context context, Intent intent) {
        if (intent == null) return;
        int st = intent.getIntExtra(PackageInstaller.EXTRA_STATUS, -999);
        if (st == PackageInstaller.STATUS_PENDING_USER_ACTION) {
            final Intent confirm = Build.VERSION.SDK_INT >= 33
                    ? intent.getParcelableExtra(Intent.EXTRA_INTENT, Intent.class)
                    : (Intent) intent.getParcelableExtra(Intent.EXTRA_INTENT);
            if (confirm != null) {
                CarretaUpdater.status = "confirmar";
                final Activity act = CarretaUpdater.getActivity();
                if (act != null && !act.isFinishing() && !act.isDestroyed()) {
                    act.runOnUiThread(new Runnable() {
                        @Override
                        public void run() {
                            try {
                                act.startActivity(confirm);
                            } catch (Exception e) {
                                try {
                                    confirm.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                                    act.getApplicationContext().startActivity(confirm);
                                } catch (Exception ex) {
                                    CarretaUpdater.status = "erro: " + ex.getMessage();
                                }
                            }
                        }
                    });
                } else {
                    try {
                        confirm.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        context.getApplicationContext().startActivity(confirm);
                    } catch (Exception e) {
                        CarretaUpdater.status = "erro: " + e.getMessage();
                    }
                }
            } else {
                CarretaUpdater.status = "erro: tela de confirmação indisponível";
            }
        } else if (st == PackageInstaller.STATUS_SUCCESS) {
            CarretaUpdater.status = "ok";
        } else if (st == PackageInstaller.STATUS_FAILURE_ABORTED) {
            CarretaUpdater.status = "erro_cancelado: Instalação cancelada";
        } else if (st == PackageInstaller.STATUS_FAILURE_INCOMPATIBLE) {
            CarretaUpdater.status = "erro_assinatura: Assinatura diferente da versão instalada. Desinstale a versão antiga uma vez e instale a nova.";
        } else if (st == PackageInstaller.STATUS_FAILURE_STORAGE) {
            CarretaUpdater.status = "erro_espaco: Espaço insuficiente no celular";
        } else if (st == PackageInstaller.STATUS_FAILURE_INVALID) {
            CarretaUpdater.status = "erro_invalido: APK inválido ou incompleto";
        } else if (st == PackageInstaller.STATUS_FAILURE_CONFLICT) {
            CarretaUpdater.status = "erro_conflito: Conflito com app instalado";
        } else {
            String msg = intent.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE);
            CarretaUpdater.status = "erro: (" + st + ") " + (msg == null ? "" : msg);
        }
    }
}
