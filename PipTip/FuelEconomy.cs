using System.Collections.Generic;
using Model;

namespace PipTip
{
    // Fuel used per mile, from the engine's odometer and what's left in its bunkers. A fill-up
    // starts the count again; the last figure stays on the tag until a mile has been run.
    internal static class FuelEconomy
    {
        private const float MilesPerKm = 0.6213712f;
        private const float MinMiles = 1f;
        private const float WindowMiles = 10f;

        private sealed class Track
        {
            public float StartKm;
            public float StartQuantity;
            public float? PerMile;
        }

        private static readonly Dictionary<string, Track> Tracks = new Dictionary<string, Track>();

        // Units of this load used per mile, or null until the engine has run a mile on it.
        public static float? PerMile(Car engine, string loadId, float quantity)
        {
            float km = engine.OdometerActual;
            string key = engine.id + "/" + loadId;
            if (!Tracks.TryGetValue(key, out Track track) || quantity > track.StartQuantity || km < track.StartKm)
            {
                Tracks[key] = new Track { StartKm = km, StartQuantity = quantity, PerMile = track?.PerMile };
                return track?.PerMile;
            }
            float miles = (km - track.StartKm) * MilesPerKm;
            if (miles < MinMiles)
                return track.PerMile;
            track.PerMile = (track.StartQuantity - quantity) / miles;
            if (miles >= WindowMiles)
            {
                track.StartKm = km;
                track.StartQuantity = quantity;
            }
            return track.PerMile;
        }

        public static void Clear() => Tracks.Clear();
    }
}
