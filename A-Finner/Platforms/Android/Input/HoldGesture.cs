using A_Finner.Core.Input;
using Android.OS;
using Android.Views;
using AView = Android.Views.View;

namespace A_Finner.Droid;

/// <summary>Press-and-hold with our own duration. Scrolling cancels it.</summary>
internal static class HoldGesture
{
    public static void Attach(AView view, Action held)
    {
        var listener = new Listener(view, held);
        view.SetOnTouchListener(listener);
        view.SetOnLongClickListener(listener); // TalkBack's double-tap-and-hold
    }

    private sealed class Listener : Java.Lang.Object, AView.IOnTouchListener, AView.IOnLongClickListener
    {
        private readonly Handler _handler = new(Looper.MainLooper!);
        private readonly Java.Lang.Runnable _fire;
        private readonly Action _held;
        private float _x, _y;

        public Listener(AView view, Action held)
        {
            _held = held;
            _fire = new Java.Lang.Runnable(() =>
            {
                if (!view.IsAttachedToWindow) return;
                view.PerformHapticFeedback(FeedbackConstants.LongPress); // needs no permission
                held();
            });
        }

        public bool OnTouch(AView? v, MotionEvent? e)
        {
            switch (e!.ActionMasked)
            {
                case MotionEventActions.Down:
                    (_x, _y) = (e.RawX, e.RawY);
                    _handler.PostDelayed(_fire, HoldRules.DurationMs);
                    break;
                case MotionEventActions.Move:
                    if (HoldRules.Moved(e.RawX - _x, e.RawY - _y, ViewConfiguration.Get(v!.Context)!.ScaledTouchSlop))
                        _handler.RemoveCallbacks(_fire);
                    break;
                case MotionEventActions.Up:
                case MotionEventActions.Cancel:
                case MotionEventActions.PointerDown:
                    _handler.RemoveCallbacks(_fire);
                    break;
            }
            return true; // keep receiving the gesture; a scrolling parent can still take it over
        }

        public bool OnLongClick(AView? v)
        {
            _held();
            return true;
        }
    }
}
