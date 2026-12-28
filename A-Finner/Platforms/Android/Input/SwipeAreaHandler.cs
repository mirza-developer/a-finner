using A_Finner.Core.Input;
using A_Finner.DesignSystem;
using Android.Content;
using Android.Views;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace A_Finner.Droid;

internal sealed class SwipeAreaHandler : ContentViewHandler
{
    protected override ContentViewGroup CreatePlatformView() => new SwipeViewGroup(Context, Swiped)
    {
        CrossPlatformLayout = VirtualView,
    };

    private void Swiped(PageSwipe swipe) => (VirtualView as SwipeArea)?.RaiseSwiped(swipe);

    /// <summary>Takes horizontal drags from its children and leaves taps and vertical scrolling alone.</summary>
    private sealed class SwipeViewGroup(Context context, Action<PageSwipe> swiped) : ContentViewGroup(context)
    {
        private const int MinimumDp = 48;
        private float _x, _y;

        public override bool OnInterceptTouchEvent(MotionEvent? e)
        {
            if (e!.ActionMasked == MotionEventActions.Down) (_x, _y) = (e.RawX, e.RawY);
            else if (e.ActionMasked == MotionEventActions.Move && Claims(e)) return true;
            return false;
        }

        public override bool OnTouchEvent(MotionEvent? e)
        {
            switch (e!.ActionMasked)
            {
                case MotionEventActions.Down:
                    (_x, _y) = (e.RawX, e.RawY);
                    break;
                case MotionEventActions.Move:
                    Claims(e);
                    break;
                case MotionEventActions.Up:
                    var minimum = MinimumDp * Context!.Resources!.DisplayMetrics!.Density;
                    var swipe = SwipeRules.Read(e.RawX - _x, e.RawY - _y, minimum);
                    if (swipe != PageSwipe.None) swiped(swipe);
                    break;
            }
            return true; // also receive drags that start between the buttons
        }

        private bool Claims(MotionEvent e)
        {
            var slop = ViewConfiguration.Get(Context)!.ScaledTouchSlop;
            if (!SwipeRules.Claims(e.RawX - _x, e.RawY - _y, slop)) return false;
            Parent?.RequestDisallowInterceptTouchEvent(true); // the page must not scroll now
            return true;
        }
    }
}
