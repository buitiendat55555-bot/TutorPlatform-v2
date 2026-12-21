package vn.edu.tutorplatform

import android.app.NotificationManager
import android.content.Context
import android.media.AudioAttributes
import android.media.Ringtone
import android.media.RingtoneManager
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.os.VibrationAttributes
import android.os.VibrationEffect
import android.os.Vibrator
import android.os.VibratorManager
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodChannel

/**
 * Kênh `vn.edu.tutorplatform/alarm` (Đợt 10): đồng hồ giải lao reo/rung theo luồng BÁO THỨC (USAGE_ALARM) — vẫn kêu và
 * rung khi máy để im lặng, khác HapticFeedback (chỉ một "tích", phụ thuộc cài đặt phản hồi chạm) và âm thông báo thường
 * (tắt theo chế độ im lặng).
 */
class MainActivity : FlutterActivity() {
    private val handler = Handler(Looper.getMainLooper())
    private var ringtone: Ringtone? = null
    private val stopRunnable = Runnable { stopAlarm() }

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)
        MethodChannel(flutterEngine.dartExecutor.binaryMessenger, "vn.edu.tutorplatform/alarm")
            .setMethodCallHandler { call, result ->
                when (call.method) {
                    "vibrate" -> {
                        val pattern = call.argument<List<Number>>("pattern")
                            ?.map { it.toLong() }?.toLongArray()
                            ?: longArrayOf(0, 800, 400, 800, 400, 1200)
                        result.success(vibrateAlarm(pattern))
                    }
                    "playAlarm" -> result.success(playAlarm(call.argument<Int>("seconds") ?: 6))
                    "stopAlarm" -> {
                        stopAlarm()
                        result.success(null)
                    }
                    "showOverLockScreen" -> {
                        // Chỉ bật khi đồng hồ giải lao đang chạy trong phòng học (Dart gọi), để thông báo toàn màn hình
                        // mở được màn nghỉ trên màn khoá; tắt lại khi rời phòng.
                        val on = call.argument<Boolean>("enabled") ?: false
                        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O_MR1) {
                            setShowWhenLocked(on)
                            setTurnScreenOn(on)
                        }
                        result.success(null)
                    }
                    "canUseFullScreenIntent" -> {
                        val manager = getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager
                        result.success(
                            Build.VERSION.SDK_INT < 34 || manager.canUseFullScreenIntent()
                        )
                    }
                    else -> result.notImplemented()
                }
            }
    }

    private fun vibrateAlarm(pattern: LongArray): Boolean {
        val vibrator: Vibrator = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
            (getSystemService(Context.VIBRATOR_MANAGER_SERVICE) as VibratorManager).defaultVibrator
        } else {
            @Suppress("DEPRECATION")
            getSystemService(Context.VIBRATOR_SERVICE) as Vibrator
        }
        if (!vibrator.hasVibrator()) return false
        when {
            Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU -> vibrator.vibrate(
                VibrationEffect.createWaveform(pattern, -1),
                VibrationAttributes.createForUsage(VibrationAttributes.USAGE_ALARM),
            )
            Build.VERSION.SDK_INT >= Build.VERSION_CODES.O -> @Suppress("DEPRECATION") vibrator.vibrate(
                VibrationEffect.createWaveform(pattern, -1),
                AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_ALARM).build(),
            )
            else -> @Suppress("DEPRECATION") vibrator.vibrate(pattern, -1)
        }
        return true
    }

    private fun playAlarm(seconds: Int): Boolean {
        stopAlarm()
        val uri = RingtoneManager.getActualDefaultRingtoneUri(this, RingtoneManager.TYPE_ALARM)
            ?: RingtoneManager.getDefaultUri(RingtoneManager.TYPE_NOTIFICATION)
            ?: return false
        val tone = RingtoneManager.getRingtone(this, uri) ?: return false
        tone.audioAttributes = AudioAttributes.Builder()
            .setUsage(AudioAttributes.USAGE_ALARM)
            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
            .build()
        tone.play()
        ringtone = tone
        handler.postDelayed(stopRunnable, seconds.coerceIn(1, 30) * 1000L)
        return true
    }

    private fun stopAlarm() {
        handler.removeCallbacks(stopRunnable)
        ringtone?.stop()
        ringtone = null
    }

    override fun onDestroy() {
        stopAlarm()
        super.onDestroy()
    }
}
