package com.cheeserider.game;

import android.app.ActivityManager;
import android.app.ApplicationExitInfo;
import android.content.SharedPreferences;
import android.os.Build;
import android.os.Bundle;
import android.os.SystemClock;
import android.util.Log;
import android.view.KeyEvent;
import android.window.OnBackInvokedDispatcher;
import com.unity3d.player.UnityPlayerGameActivity;
import java.util.List;

/// Starts the game with Vulkan, and with OpenGL ES on phones whose Vulkan driver has crashed it.
/// Unity itself only falls back when there is no usable Vulkan at all. A driver that crashes would do so at every start.
public class SafeStart extends UnityPlayerGameActivity
{
    private static final int ENOUGH = 2;                 // a crash while starting counts double, one later on counts once
    private static boolean asked, openGl;                // once per process: the activity can be made again

    private SharedPreferences notes() { return getSharedPreferences("graphics", MODE_PRIVATE); }

    @Override protected String updateUnityCommandLineArguments(String line)
    {
        if (line != null && line.contains("-force-")) return line;                       // chosen by a tester
        boolean insist = line != null && line.contains("-insist-vulkan");                 // for tests: Vulkan also where it would not be tried, but still guarded
        if (!insist && (Build.HARDWARE.equals("ranchu") || Build.HARDWARE.equals("goldfish"))) return (line == null ? "" : line + " ") + "-force-gles30";      // Android's emulator: its Vulkan takes the whole emulator down on a Mac
        if (!asked) { asked = true; openGl = failed(); Log.i("SafeStart", openGl ? "OpenGL ES: Vulkan crashed before" : "Vulkan first"); }
        return openGl ? (line == null ? "" : line + " ") + "-force-gles30" : insist ? line + " -force-vulkan" : line;
    }

    private boolean failed()
    {
        SharedPreferences p = notes(); String here = Build.FINGERPRINT;
        try { here += getPackageManager().getPackageInfo(getPackageName(), 0).lastUpdateTime; } catch (Exception e) { }
        if (!here.equals(p.getString("for", ""))) p.edit().clear().putString("for", here).putLong("seen", System.currentTimeMillis()).commit();      // new game or new system: another chance
        int bad = p.getInt("bad", 0); boolean starting = p.getBoolean("starting", false); long seen = p.getLong("seen", 0);
        if (bad < ENOUGH)
        {
            boolean told = false;
            if (Build.VERSION.SDK_INT >= 30)                                             // Android knows how the game ended
            {
                List<ApplicationExitInfo> ends = ((ActivityManager)getSystemService(ACTIVITY_SERVICE)).getHistoricalProcessExitReasons(null, 0, 5);
                for (ApplicationExitInfo e : ends) if (e.getTimestamp() > seen && getPackageName().equals(e.getProcessName()))
                {
                    int why = e.getReason(); told = true;
                    if (why == ApplicationExitInfo.REASON_CRASH_NATIVE || starting && (why == ApplicationExitInfo.REASON_ANR || why == ApplicationExitInfo.REASON_INITIALIZATION_FAILURE)) bad += starting ? ENOUGH : 1;
                }
            }
            if (starting && !told) bad++;                                                // ended without a word while starting: older Android, or the whole phone went down
        }
        p.edit().putInt("bad", bad).putLong("seen", System.currentTimeMillis()).putBoolean("starting", bad < ENOUGH).commit();       // commit: must be on disk before the driver runs
        return bad >= ENOUGH;
    }

    /// The game has been drawing for a while (Pace.cs), or the player has left it alive.
    public void steady() { if (notes().getBoolean("starting", false)) notes().edit().putBoolean("starting", false).commit(); }

    /// Second net under Unity's own back handler: in split screen Unity 6000.6 pauses twice on the way out and then forgets to register it again, so "back" would leave the game.
    /// Unity's has the higher priority; this one is only asked when that is gone.
    @Override protected void onCreate(Bundle state)
    {
        // Unity warns when a phone has no OpenGL ES 3.1. Its game thread then waits for an answer, and Android's main thread waits for the game thread as soon as the player leaves: "not responding".
        // This is what Unity's own box "Disable this warning" + "Continue" stores. Before super: Unity reads it while it starts.
        if (!getPreferences(MODE_PRIVATE).getBoolean("gles-api-check", false)) getPreferences(MODE_PRIVATE).edit().putBoolean("gles-api-check", true).apply();
        super.onCreate(state); if (Build.VERSION.SDK_INT < 33) return;                       // older: the key reaches the game directly
        getOnBackInvokedDispatcher().registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_DEFAULT, () ->
        {
            long now = SystemClock.uptimeMillis(); for (int up = 0; up < 2; up++) dispatchKeyEvent(new KeyEvent(now, now + up, up, KeyEvent.KEYCODE_BACK, 1, 0, -1, 0, 0, 257));      // the same two events as Unity's
        });
    }

    @Override protected void onStop() { steady(); super.onStop(); }
}
