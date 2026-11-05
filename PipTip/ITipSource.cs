using Model;

namespace PipTip
{
    // Something the callout can be shown for: a car pip or an engine roster row.
    internal interface ITipSource
    {
        Car Car { get; }

        // Still on screen and enabled.
        bool IsLive { get; }

        // Show the row of car icons for the whole train.
        bool ShowsConsist { get; }
    }
}
