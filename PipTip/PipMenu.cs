using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Model;
using RollingStock;
using UI;
using UI.CarInspector;
using UI.ContextMenu;

namespace PipTip
{
    // The game's own car right-click menu, plus Disconnect from Train / Disconnect Cars
    // from Engine. Routing through CarPickable.HandleShowContextMenu lets mods that extend
    // a car's menu (such as Destination or Quick Tab) appear on pips too.
    internal static class PipMenu
    {
        private static readonly MethodInfo HandleShowContextMenu =
            AccessTools.Method(typeof(CarPickable), "HandleShowContextMenu", new[] { typeof(Car) });

        private static Car _car;
        private static List<Car> _cars;
        private static int _index;

        public static void Show(Car car, List<Car> cars, int index)
        {
            UI.ContextMenu.ContextMenu menu = UI.ContextMenu.ContextMenu.Shared;
            TrainController trainController = TrainController.Shared;
            if (menu == null || trainController == null)
                return;

            if (HandleShowContextMenu != null)
            {
                _car = car;
                _cars = cars;
                _index = index;
                try
                {
                    HandleShowContextMenu.Invoke(null, new object[] { car });
                    return;
                }
                catch (Exception ex)
                {
                    ModEntry.Log?.Error("PipTip: CarPickable.HandleShowContextMenu failed, falling back: " + (ex.InnerException ?? ex).Message);
                }
                finally
                {
                    _car = null;
                    _cars = null;
                }
            }

            if (UI.ContextMenu.ContextMenu.IsShown)
                menu.Hide();
            menu.Clear();

            menu.AddButton(ContextMenuQuadrant.General, "Inspect", SpriteName.Inspect, () => CarInspector.Show(car));
            menu.AddButton(ContextMenuQuadrant.General, trainController.SelectedCar == car ? "Deselect" : "Select", SpriteName.Select, () =>
            {
                trainController.SelectedCar = trainController.SelectedCar == car ? null : car;
            });
            if (car.SupportsBleed())
                menu.AddButton(ContextMenuQuadrant.Brakes, "Bleed", SpriteName.Bleed, car.SetBleed);
            menu.AddButton(ContextMenuQuadrant.Brakes, car.air.handbrakeApplied ? "Release Handbrake" : "Apply Handbrake", SpriteName.Handbrake, () =>
            {
                car.SetHandbrake(!car.air.handbrakeApplied);
            });
            AddDisconnectButtons(menu, car, cars, index);
            menu.Show(car.DisplayName);
        }

        internal static void AddPendingButtons(UI.ContextMenu.ContextMenu menu)
        {
            Car car = _car;
            List<Car> cars = _cars;
            int index = _index;
            _car = null;
            _cars = null;
            if (car != null)
                AddDisconnectButtons(menu, car, cars, index);
        }

        private static void AddDisconnectButtons(UI.ContextMenu.ContextMenu menu, Car car, List<Car> cars, int index)
        {
            if (Consist.TryGetEngineSideNeighbor(cars, index, out Car neighbor))
                menu.AddButton(ContextMenuQuadrant.Unused2, "Disconnect from Train", () =>
                {
                    // Set the handbrake on the cut-off car so it stays put.
                    if (Consist.Disconnect(car, neighbor))
                        car.SetHandbrake(true);
                });
            List<(Car car, Car neighbor)> engineCuts = Consist.CarsCoupledToEngine(car);
            if (engineCuts.Count > 0)
                menu.AddButton(ContextMenuQuadrant.Unused2, "Disconnect Cars from Engine", () =>
                {
                    // Set the handbrake on the first car so the cars stay put.
                    foreach ((Car unit, Car other) in engineCuts)
                    {
                        if (Consist.Disconnect(unit, other))
                            other.SetHandbrake(true);
                    }
                });
        }
    }

    [HarmonyPatch(typeof(UI.ContextMenu.ContextMenu), nameof(UI.ContextMenu.ContextMenu.Show))]
    internal static class PipMenuShowPatch
    {
        private static void Prefix(UI.ContextMenu.ContextMenu __instance) => PipMenu.AddPendingButtons(__instance);
    }
}
