package lt.orai.live

import android.app.PendingIntent
import android.appwidget.AppWidgetManager
import android.content.*
import android.os.Build
import android.graphics.Canvas
import androidx.core.graphics.createBitmap
import android.os.Bundle
import android.util.SizeF
import android.util.TypedValue.COMPLEX_UNIT_DIP
import android.view.View
import android.widget.RemoteViews
import java.time.ZoneId

class ClockWidget : WeatherWidget() {
    override fun onReceive(context: Context, intent: Intent) {
        when (intent.action) {
            Intent.ACTION_DATE_CHANGED, Intent.ACTION_TIME_CHANGED, Intent.ACTION_TIMEZONE_CHANGED ->
                paintClocks(context.applicationContext as OrAI)
            else -> super.onReceive(context,intent)
        }
    }

    override fun onAppWidgetOptionsChanged(context: Context, manager: AppWidgetManager, id: Int, options: Bundle) {
        update(context.applicationContext as OrAI,manager,id,options)
    }

    companion object {
        const val EDIT = "lt.orai.live.EDIT_CLOCK"

        fun paintClocks(app: OrAI) {
            val manager = AppWidgetManager.getInstance(app)
            for (id in manager.getAppWidgetIds(ComponentName(app,ClockWidget::class.java))) {
                update(app,manager,id,manager.getAppWidgetOptions(id))
            }
        }

        @Suppress("DEPRECATION")
        private fun update(app: OrAI, manager: AppWidgetManager, id: Int, options: Bundle) {
            val edit = PendingIntent.getActivity(app,1,
                Intent(app,MainActivity::class.java).setAction(EDIT).addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP),
                PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT)
            fun sized(w: Float,h: Float) = views(app,app.state.value,w,h,measured=app.widgetInk).apply {
                setOnClickPendingIntent(R.id.clockRoot,edit)
            }
            if (Build.VERSION.SDK_INT >= 31) {
                val sizes = options.getParcelableArrayList<SizeF>(AppWidgetManager.OPTION_APPWIDGET_SIZES)
                    ?.filter { it.width>0 && it.height>0 }?.distinct()
                if (!sizes.isNullOrEmpty() && sizes.size <= 16) {
                    manager.updateAppWidget(id,RemoteViews(sizes.associateWith { sized(it.width,it.height) }))
                    return
                }
            }
            fun dim(key:String, fallback:Int) = options.getInt(key).takeIf { it>0 }?.toFloat() ?: fallback.toFloat()
            val w = dim(AppWidgetManager.OPTION_APPWIDGET_MIN_WIDTH,250)
            val h = dim(AppWidgetManager.OPTION_APPWIDGET_MAX_HEIGHT,110)
            manager.updateAppWidget(id,RemoteViews(
                sized(dim(AppWidgetManager.OPTION_APPWIDGET_MAX_WIDTH,w.toInt()),dim(AppWidgetManager.OPTION_APPWIDGET_MIN_HEIGHT,h.toInt())),
                sized(w,h)))
        }

        fun views(ctx: Context, state: State, w: Float, h: Float, mode: Mode = Mode.LIVE, measured: Int? = null): RemoteViews {
            val now = System.currentTimeMillis()
            val data = dialText(state,mode,now,ZoneId.systemDefault(),sky(state.place,now,mode).day>.5f,compact=w<210f)
            val text = when {
                !state.display.enabled -> data.copy(date=state.tr("Redaguoti","Edit"))
                data.empty -> data.copy(temperature="--°")
                else -> data
            }
            val sizes = clockSizes(w,h,text)
            val view = RemoteViews(ctx.packageName,R.layout.clock_widget)
            val ink=Contrast.resolve(state.display.tone,measured)
            for(id in intArrayOf(R.id.clockDate,R.id.clockLight,R.id.clockRegular,R.id.clockBold,R.id.clockTemp))
                view.setTextColor(id,ink)
            fun show(id:Int, visible:Boolean) = view.setViewVisibility(id,if(visible) View.VISIBLE else View.GONE)
            fun size(id:Int, dp:Float) = view.setTextViewTextSize(id,COMPLEX_UNIT_DIP,dp.coerceAtLeast(1f))
            show(R.id.clockDate,text.date!=null)
            size(R.id.clockDate,sizes.date)
            view.setTextViewText(R.id.clockDate,text.date)
            val clocks = listOf(R.id.clockLight,R.id.clockRegular,R.id.clockBold)
            for ((i,id) in clocks.withIndex()) {
                show(id,text.time!=null && state.display.weight.ordinal==i)
                size(id,sizes.time)
            }
            show(R.id.clockWeather,text.temperature!=null)
            size(R.id.clockTemp,sizes.temperature)
            view.setTextViewText(R.id.clockTemp,text.temperature)
            show(R.id.clockIcon,text.symbol!=null)
            if (Build.VERSION.SDK_INT>=31) {
                val icon = sizes.temperature.coerceAtLeast(1f)
                view.setViewLayoutWidth(R.id.clockIcon,icon,COMPLEX_UNIT_DIP)
                view.setViewLayoutHeight(R.id.clockIcon,icon,COMPLEX_UNIT_DIP)
            }
            text.symbol?.let {
                val symbol=when(it) {
                    WeatherSymbol.SUN -> R.drawable.i_sun
                    WeatherSymbol.MOON -> R.drawable.i_moon
                    WeatherSymbol.CLOUD -> R.drawable.i_cloud
                    WeatherSymbol.RAIN -> R.drawable.i_cloudrain
                    WeatherSymbol.SNOW -> R.drawable.i_snowflake
                    WeatherSymbol.FOG -> R.drawable.i_cloudfog
                    WeatherSymbol.STORM -> R.drawable.i_cloudstorm
                }
                val glyph=ctx.getDrawable(symbol)!!.mutate()
                val bitmap=createBitmap(128,128)
                glyph.setTint(ink)
                glyph.setBounds(0,0,128,128)
                glyph.draw(Canvas(bitmap))
                view.setImageViewBitmap(R.id.clockIcon,bitmap)
                view.setContentDescription(R.id.clockIcon,(mode.sample ?: state.weather)?.label(state.lt))
            }
            return view
        }
    }
}
