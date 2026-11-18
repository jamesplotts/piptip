using Model;

namespace PipTip
{
    // Something the callout can be shown for: a car pip.
    internal interface ITipSource
    {
        Car Car { get; }

        // Still on screen and enabled.
        bool IsLive { get; }
    }
}
