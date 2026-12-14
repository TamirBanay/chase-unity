// Taptic Engine feedback for the game (called from Haptics.cs).
#import <UIKit/UIKit.h>

extern "C" void ChaseHaptic(int kind)
{
    // 0 light, 1 medium, 2 heavy, 3 error (game over), 4 success (mission)
    if (kind == 3 || kind == 4)
    {
        UINotificationFeedbackGenerator *n = [[UINotificationFeedbackGenerator alloc] init];
        [n notificationOccurred:(kind == 3 ? UINotificationFeedbackTypeError : UINotificationFeedbackTypeSuccess)];
        return;
    }
    UIImpactFeedbackStyle style = kind == 0 ? UIImpactFeedbackStyleLight
                                : kind == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleHeavy;
    UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
    [g impactOccurred];
}
