package expo.modules.zakabackgroundupload

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Intent
import android.content.pm.ServiceInfo
import android.os.Build
import android.os.IBinder

/**
 * Maintains the OS foreground execution priority while the authenticated JS batch
 * runs. Does not store documents or credentials or independently replay requests.
 */
class UploadForegroundService : Service() {
  override fun onCreate() {
    super.onCreate()
    val manager = requireNotNull(getSystemService(NotificationManager::class.java))
    val builder = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
      manager.createNotificationChannel(
        NotificationChannel(CHANNEL, "Document imports", NotificationManager.IMPORTANCE_LOW)
      )
      Notification.Builder(this, CHANNEL)
    } else {
      Notification.Builder(this)
    }
    builder.setSmallIcon(android.R.drawable.stat_sys_upload)
      .setContentTitle("ZakaInsights")
      .setContentText("Importing documents")
      .setVisibility(Notification.VISIBILITY_PRIVATE)
      .setOngoing(true)
      .setOnlyAlertOnce(true)
    packageManager.getLaunchIntentForPackage(packageName)?.let { launch ->
      launch.addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP)
      builder.setContentIntent(PendingIntent.getActivity(this, NOTIFICATION_ID, launch,
        PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE))
    }
    val notification = builder.build()
    if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
      startForeground(NOTIFICATION_ID, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC)
    } else {
      startForeground(NOTIFICATION_ID, notification)
    }
  }

  override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int = START_NOT_STICKY

  override fun onBind(intent: Intent?): IBinder? = null

  override fun onDestroy() {
    stopForeground(STOP_FOREGROUND_REMOVE)
    super.onDestroy()
  }

  override fun onTimeout(startId: Int, fgsType: Int) {
    stopSelf(startId)
  }

  companion object {
    private const val CHANNEL = "document_imports"
    private const val NOTIFICATION_ID = 21900
  }
}
