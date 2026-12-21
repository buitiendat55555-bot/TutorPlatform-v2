package vn.edu.tutorplatform

import android.appwidget.AppWidgetManager
import android.content.Context
import android.content.SharedPreferences
import android.net.Uri
import android.widget.RemoteViews
import es.antonborri.home_widget.HomeWidgetLaunchIntent
import es.antonborri.home_widget.HomeWidgetProvider

/**
 * Widget "Buổi học tới": hiện dữ liệu app ghi qua home_widget
 * (khoá tp_* trong lib/features/home_widget/data/plugin_home_widget_gateway.dart).
 * Buổi đã kết thúc mà app chưa mở lại ⇒ nhắc mở app thay vì hiện giờ cũ.
 */
class NextSessionWidgetProvider : HomeWidgetProvider() {
    override fun onUpdate(
        context: Context,
        appWidgetManager: AppWidgetManager,
        appWidgetIds: IntArray,
        widgetData: SharedPreferences,
    ) {
        val heading = widgetData.getString("tp_heading", null)
            ?: context.getString(R.string.next_session_heading)
        var title = widgetData.getString("tp_title", null)
            ?: context.getString(R.string.next_session_empty_title)
        var detail = widgetData.getString("tp_detail", null)
            ?: context.getString(R.string.next_session_empty_detail)
        val endsAt = widgetData.getString("tp_ends_at", "")?.toLongOrNull()
        if (endsAt != null && endsAt < System.currentTimeMillis()) {
            title = context.getString(R.string.next_session_stale_title)
            detail = context.getString(R.string.next_session_empty_detail)
        }
        val route = widgetData.getString("tp_route", "") ?: ""

        appWidgetIds.forEach { widgetId ->
            val views = RemoteViews(context.packageName, R.layout.next_session_widget).apply {
                setTextViewText(R.id.widget_heading, heading)
                setTextViewText(R.id.widget_title, title)
                setTextViewText(R.id.widget_detail, detail)
                val open = HomeWidgetLaunchIntent.getActivity(
                    context,
                    MainActivity::class.java,
                    Uri.parse("tutorplatform://widget?route=" + Uri.encode(route)),
                )
                setOnClickPendingIntent(R.id.widget_root, open)
            }
            appWidgetManager.updateAppWidget(widgetId, views)
        }
    }
}
