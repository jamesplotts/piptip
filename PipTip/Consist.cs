using System.Collections.Generic;
using Game.Messages;
using Game.State;
using Model;

namespace PipTip
{
    internal static class Consist
    {
        // The neighbor of cars[index] on the side of the nearest engine. False for an engine,
        // for its own tender, or when the strip has no engine.
        public static bool TryGetEngineSideNeighbor(List<Car> cars, int index, out Car neighbor)
        {
            neighbor = null;
            if (cars == null || index < 0 || index >= cars.Count)
                return false;
            Car car = cars[index];
            if (car == null || car.set == null || IsEngineUnit(car))
                return false;

            int engine = -1;
            for (int distance = 1; distance < cars.Count && engine < 0; distance++)
            {
                if (index - distance >= 0 && cars[index - distance] != null && cars[index - distance].IsLocomotive)
                    engine = index - distance;
                else if (index + distance < cars.Count && cars[index + distance] != null && cars[index + distance].IsLocomotive)
                    engine = index + distance;
            }
            if (engine < 0)
                return false;

            neighbor = cars[engine < index ? index - 1 : index + 1];
            if (!CanDisconnect(car, neighbor))
            {
                neighbor = null;
                return false;
            }
            return true;
        }

        // For an engine (or a steam engine's tender): the coupling between the engine/tender pair
        // and its cars. Empty when there are cars on both sides: cut loose
        // between two parked strings, the engine has nowhere to go. Other engines (and their tenders)
        // are left coupled, so an MU or double-headed lash-up stays together.
        public static List<(Car car, Car neighbor)> CarsCoupledToEngine(Car car)
        {
            List<(Car, Car)> cuts = new List<(Car, Car)>();
            if (car == null || car.set == null)
                return cuts;
            Car partner = Partner(car);
            if (!car.IsLocomotive && !(partner != null && partner.IsLocomotive))
                return cuts;
            foreach (Car unit in partner != null ? new[] { car, partner } : new[] { car })
            {
                foreach (Car.LogicalEnd end in new[] { Car.LogicalEnd.A, Car.LogicalEnd.B })
                {
                    Car other = unit.CoupledTo(end);
                    if (other != null && other != car && other != partner && !IsEngineUnit(other) && CanDisconnect(unit, other))
                        cuts.Add((unit, other));
                }
            }
            if (cuts.Count > 1)
                cuts.Clear();
            return cuts;
        }

        // Close both angle cocks so neither side dumps its air, disconnect the gladhands,
        // and pull the cut lever to uncouple the two cars.
        public static bool Disconnect(Car car, Car neighbor)
        {
            if (!TryGetDisconnectEnds(car, neighbor, out Car.LogicalEnd end, out Car.LogicalEnd neighborEnd))
                return false;
            car.ApplyEndGearChange(end, Car.EndGearStateKey.Anglecock, 0f);
            neighbor.ApplyEndGearChange(neighborEnd, Car.EndGearStateKey.Anglecock, 0f);
            if (car.set == neighbor.set && (car[end].IsAirConnected || neighbor[neighborEnd].IsAirConnected))
                StateManager.ApplyLocal(new SetGladhandsConnected(car.id, neighbor.id, false));
            car.ApplyEndGearChange(end, Car.EndGearStateKey.CutLever, 1f);
            return true;
        }

        public static bool EndFacing(Car car, Car other, out Car.LogicalEnd end)
        {
            end = Car.LogicalEnd.A;
            if (car == null || other == null || car.set == null)
                return false;
            if (car.CoupledTo(Car.LogicalEnd.A) == other)
                return true;
            end = Car.LogicalEnd.B;
            return car.CoupledTo(Car.LogicalEnd.B) == other;
        }

        // A steam engine's tender: the tender car coupled to its rear drawbar.
        public static bool IsTenderOf(Car tender, Car engine)
        {
            return tender != null && engine is SteamLocomotive steam && steam.hasTender && tender.CarType.IsTender
                && steam.set != null && tender.set != null
                && steam.CoupledTo(steam.EndToLogical(Car.End.R)) == tender
                && tender.CoupledTo(tender.EndToLogical(Car.End.F)) == steam;
        }

        // The engine/tender partner of a car, or null.
        public static Car Partner(Car car)
        {
            if (car == null || car.set == null)
                return null;
            if (car is SteamLocomotive steam && steam.hasTender)
            {
                Car rear = steam.CoupledTo(steam.EndToLogical(Car.End.R));
                return IsTenderOf(rear, steam) ? rear : null;
            }
            if (car.CarType.IsTender)
            {
                Car front = car.CoupledTo(car.EndToLogical(Car.End.F));
                return IsTenderOf(car, front) ? front : null;
            }
            return null;
        }

        private static bool IsEngineUnit(Car car) => car != null && (car.IsLocomotive || Partner(car) != null);

        private static bool CanDisconnect(Car car, Car neighbor) =>
            TryGetDisconnectEnds(car, neighbor, out _, out _);

        private static bool TryGetDisconnectEnds(Car car, Car neighbor, out Car.LogicalEnd end, out Car.LogicalEnd neighborEnd)
        {
            end = Car.LogicalEnd.A;
            neighborEnd = Car.LogicalEnd.A;
            if (car == null || neighbor == null || car.set == null || neighbor.set == null)
                return false;
            if (!EndFacing(car, neighbor, out end) || !EndFacing(neighbor, car, out neighborEnd))
                return false;
            if (car.RequiresConnectionToEnd(car.LogicalToEnd(end)) || neighbor.RequiresConnectionToEnd(neighbor.LogicalToEnd(neighborEnd)))
                return false;
            return true;
        }
    }
}
