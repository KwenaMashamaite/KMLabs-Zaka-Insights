package expo.modules.zakabackgroundupload

import android.content.Context
import android.content.Intent
import android.os.Build
import expo.modules.kotlin.modules.Module
import expo.modules.kotlin.modules.ModuleDefinition

class ZakaBackgroundUploadModule : Module() {
  private var activeContext: Context? = null

  override fun definition() = ModuleDefinition {
    Name("ZakaBackgroundUpload")

    Function("start") {
      val context = requireNotNull(appContext.reactContext).applicationContext
      val intent = Intent(context, UploadForegroundService::class.java)
      if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
        context.startForegroundService(intent)
      } else {
        context.startService(intent)
      }
      activeContext = context
    }

    Function("stop") { release() }
    OnDestroy { release() }
  }

  private fun release() {
    val context = activeContext ?: return
    activeContext = null
    context.stopService(Intent(context, UploadForegroundService::class.java))
  }
}
