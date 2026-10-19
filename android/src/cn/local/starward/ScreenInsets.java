package cn.local.starward;

import android.app.Activity;
import android.graphics.Color;
import android.graphics.Insets;
import android.os.Build;
import android.view.DisplayCutout;
import android.view.View;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.widget.FrameLayout;

/** Insets the parent, so fixed HTML controls share the same safe viewport as native controls. */
final class ScreenInsets {
    private static final String HOST_TAG = "starward-safe-window";

    static void setContent(Activity activity, View content) {
        Window window = activity.getWindow();
        if (Build.VERSION.SDK_INT >= 28) {
            WindowManager.LayoutParams attrs = window.getAttributes();
            // Default/never can consume cutout data before it reaches the view on older Android.
            // Ask for that data, then keep all interactive content outside it ourselves.
            attrs.layoutInDisplayCutoutMode = Build.VERSION.SDK_INT >= 30
                ? WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_ALWAYS
                : WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES;
            window.setAttributes(attrs);
        }
        if (Build.VERSION.SDK_INT >= 30) {
            window.setDecorFitsSystemWindows(false);
        } else {
            View decor = window.getDecorView();
            decor.setSystemUiVisibility(decor.getSystemUiVisibility()
                | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN
                | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        }
        FrameLayout host = new FrameLayout(activity);
        host.setTag(HOST_TAG);
        host.setFitsSystemWindows(false);
        host.setBackgroundColor(Color.rgb(240, 245, 239));
        host.addView(content, new FrameLayout.LayoutParams(-1, -1));
        host.setOnApplyWindowInsetsListener((view, insets) -> {
            int[] safe = safeArea(insets);
            // Some decor implementations consume fields during dispatch; the root retains them.
            WindowInsets root = view.getRootWindowInsets();
            if (root != null) merge(safe, safeArea(root));
            if (view.getPaddingLeft() != safe[0] || view.getPaddingTop() != safe[1]
                || view.getPaddingRight() != safe[2] || view.getPaddingBottom() != safe[3]) {
                view.setPadding(safe[0], safe[1], safe[2], safe[3]);
            }
            // Children must receive zero updates too, including when the keyboard closes.
            if (Build.VERSION.SDK_INT >= 30) {
                int bars = WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout();
                return new WindowInsets.Builder(insets)
                    .setInsets(bars | WindowInsets.Type.ime(), Insets.NONE)
                    .setInsetsIgnoringVisibility(bars, Insets.NONE)
                    .setDisplayCutout(null).build();
            }
            WindowInsets child = insets.replaceSystemWindowInsets(0, 0, 0, 0).consumeStableInsets();
            return Build.VERSION.SDK_INT >= 28 ? child.consumeDisplayCutout() : child;
        });
        activity.setContentView(host);
        host.post(() -> {
            if (Build.VERSION.SDK_INT >= 30) {
                WindowInsetsController controller = window.getInsetsController();
                if (controller != null) {
                    int light = WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS
                        | WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS;
                    controller.setSystemBarsAppearance(light, light);
                }
            }
            host.requestApplyInsets();
        });
    }

    private static int[] safeArea(WindowInsets value) {
        int[] safe;
        if (Build.VERSION.SDK_INT >= 30) {
            int bars = WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout();
            Insets visible = value.getInsets(bars | WindowInsets.Type.ime());
            Insets stable = value.getInsetsIgnoringVisibility(bars);
            safe = new int[]{visible.left, visible.top, visible.right, visible.bottom};
            merge(safe, new int[]{stable.left, stable.top, stable.right, stable.bottom});
        } else {
            // adjustResize already removes the keyboard from the old window's bounds.
            // Legacy systemWindowInsetBottom can include the keyboard; don't subtract it twice.
            safe = new int[]{Math.max(value.getSystemWindowInsetLeft(), value.getStableInsetLeft()),
                Math.max(value.getSystemWindowInsetTop(), value.getStableInsetTop()),
                Math.max(value.getSystemWindowInsetRight(), value.getStableInsetRight()),
                value.getStableInsetBottom()};
        }
        if (Build.VERSION.SDK_INT >= 28) {
            DisplayCutout cutout = value.getDisplayCutout();
            if (cutout != null) {
                merge(safe, new int[]{cutout.getSafeInsetLeft(), cutout.getSafeInsetTop(),
                    cutout.getSafeInsetRight(), cutout.getSafeInsetBottom()});
                if (Build.VERSION.SDK_INT >= 30) {
                    Insets waterfall = cutout.getWaterfallInsets();
                    merge(safe, new int[]{waterfall.left, waterfall.top, waterfall.right, waterfall.bottom});
                }
            }
        }
        return safe;
    }

    private static void merge(int[] a, int[] b) {
        for (int i = 0; i < 4; i++) a[i] = Math.max(a[i], Math.max(0, b[i]));
    }

    static void refresh(Activity activity) {
        View decor = activity.getWindow().getDecorView();
        decor.post(() -> {
            View host = decor.findViewWithTag(HOST_TAG);
            if (host != null) {
                WindowInsets root = decor.getRootWindowInsets();
                if (root != null) host.dispatchApplyWindowInsets(root);
                host.requestApplyInsets();
            } else decor.requestApplyInsets();
        });
    }
}
