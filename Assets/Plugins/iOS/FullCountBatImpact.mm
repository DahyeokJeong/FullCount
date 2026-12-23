#import <UIKit/UIKit.h>

extern "C" void FullCountBatImpact(int sweetSpot)
{
    static UIImpactFeedbackGenerator *light;
    static UIImpactFeedbackGenerator *heavy;
    if (!light) light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    if (!heavy) heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
    UIImpactFeedbackGenerator *impact = sweetSpot ? heavy : light;
    [impact impactOccurred];
}
