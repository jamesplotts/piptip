using System.Collections.Generic;
using System.Linq;
using Game.State;
using Model;
using Model.AI;
using Model.Definition.Data;
using Model.Ops;
using Model.Ops.Definition;
using UnityEngine;

namespace PipTip
{
    // The extra lines PipTip puts on the floating car tags (Tab), under the game's own
    // destination or train line.
    internal static class TagInfo
    {
        private const string Dot = " · ";
        private const string Red = "#FF6A5C";

        public static string Text(Car car, string vanilla)
        {
            Settings settings = Settings.Current;
            List<string> lines = new List<string>();
            if (!string.IsNullOrEmpty(vanilla))
                lines.Add(vanilla);
            Car tender = car.IsLocomotive ? Consist.Partner(car) : null;

            List<string> status = new List<string>();
            int mph = Mathf.RoundToInt(car.VelocityMphAbs);
            if (settings.tagSpeed && mph > 0)
                status.Add(mph + " mph");
            if (settings.tagCondition)
                status.Add("Cond " + PipInfo.Percent(car.Condition));
            if (settings.tagOil && car.EnableOiling)
                status.Add("Oil " + PipInfo.Percent(car.Oiled));
            if (status.Count > 0)
                lines.Add(string.Join(Dot, status));

            if (car.IsLocomotive)
            {
                if (settings.tagEngineCrew)
                    lines.Add(Crew(car));
                if (settings.tagLoad)
                {
                    PipInfo.AddLoads(lines, car);
                    if (tender != null)
                        PipInfo.AddLoads(lines, tender);
                }
                if (settings.tagFuelEconomy && Economy(car, tender) is string economy)
                    lines.Add(economy);
            }
            else if (car.IsPassengerCar())
            {
                if (settings.tagPassengers && car.GetPassengerMarker() is PassengerMarker marker)
                    lines.Add(Passengers(car, marker));
            }
            else if (settings.tagLoad && !PipInfo.AddLoads(lines, car) && car.Definition.LoadSlots.Count > 0)
            {
                lines.Add(TextSprites.PiePercent(0f, 1f) + " Empty");
            }

            if (settings.tagIssues && Issues(car, tender) is string issues)
                lines.Add(issues);
            return string.Join("\n", lines);
        }

        // "AE Road | Jim's crew", or "Manual".
        private static string Crew(Car engine)
        {
            Orders orders = new AutoEngineerPersistence(engine.KeyValueObject).Orders;
            string mode = orders.Enabled ? "AE " + orders.Mode : "Manual";
            if (!string.IsNullOrEmpty(engine.trainCrewId) && StateManager.Shared?.PlayersManager is PlayersManager players
                && players.TrainCrewForId(engine.trainCrewId, out TrainCrew crew))
                mode += " | " + crew.Name;
            return mode;
        }

        // mpg for a diesel; per mile of each fuel (coal, oil, water) for steam.
        private static string Economy(Car engine, Car tender)
        {
            List<string> parts = new List<string>();
            bool diesel = engine is DieselLocomotive;
            foreach (Car car in new[] { engine, tender })
            {
                if (car == null)
                    continue;
                foreach ((LoadSlot _, int index) in car.Definition.DisplayOrderLoadSlots())
                {
                    CarLoadInfo? info = car.GetLoadInfo(index);
                    Load load = info.HasValue ? CarLoadLibrary.GetLoad(info.Value.LoadId) : null;
                    if (load == null)
                        continue;
                    float? perMile = FuelEconomy.PerMile(engine, load.id, info.Value.Quantity);
                    if (perMile == null || perMile <= 0f)
                        continue;
                    if (diesel && load.units == LoadUnits.Gallons)
                        parts.Add((1f / perMile.Value).ToString("0.0") + " mpg");
                    else
                        parts.Add(load.description + " " + perMile.Value.ToString(perMile.Value < 10f ? "0.0" : "0")
                            + (load.units == LoadUnits.Pounds ? " lb/mi" : load.units == LoadUnits.Gallons ? " gal/mi" : "/mi"));
                }
            }
            return parts.Count > 0 ? string.Join(Dot, parts) : null;
        }

        // "12 aboard · next Bryson": the nearest checked stop, other than the one it last called at.
        private static string Passengers(Car car, PassengerMarker marker)
        {
            string text = car.PassengerCountString(marker) + " aboard";
            Vector3 here = car.GetCenterPosition();
            PassengerStop next = PassengerStop.FindAll()
                .Where(s => marker.Destinations.Contains(s.identifier) && s.identifier != marker.LastStopIdentifier)
                .OrderBy(s => Vector3.Distance(s.Position, here))
                .FirstOrDefault();
            if (next != null)
                text += Dot + "next " + PassengerStop.ShortNameForIdentifier(next.identifier);
            return text;
        }

        private static string Issues(Car car, Car tender)
        {
            List<string> issues = new List<string>();
            float needsOil = Settings.Current.needsOilPercent / 100f;
            foreach (Car c in new[] { car, tender })
            {
                if (c == null)
                    continue;
                if (c.IsDerailed && !issues.Contains("Derailed"))
                    issues.Add("Derailed");
                if (c.HasHotbox && !issues.Contains("<sprite name=\"Flame\"> Hotbox"))
                    issues.Add("<sprite name=\"Flame\"> Hotbox");
                if (c.EnableOiling && c.Oiled < needsOil && !issues.Contains("Needs oil"))
                    issues.Add("Needs oil");
                if (c.air.handbrakeApplied && !issues.Contains("<sprite name=\"HandbrakeWheel\"> Handbrake"))
                    issues.Add("<sprite name=\"HandbrakeWheel\"> Handbrake");
                if (c.Condition < PipInfo.WornBelow && !issues.Contains("Worn"))
                    issues.Add("Worn");
            }
            return issues.Count > 0 ? "<color=" + Red + ">" + string.Join(Dot, issues) + "</color>" : null;
        }
    }
}
