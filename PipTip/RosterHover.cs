using HarmonyLib;
using Model;
using UI.EngineRoster;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PipTip
{
    // Added to each row of the engine roster: hover shows the engine's whole consist.
    internal sealed class RosterHover : MonoBehaviour, ITipSource, IPointerEnterHandler, IPointerExitHandler
    {
        private static readonly AccessTools.FieldRef<EngineRosterRow, BaseLocomotive> RowEngine =
            AccessTools.FieldRefAccess<EngineRosterRow, BaseLocomotive>("_engine");

        private EngineRosterRow _row;

        public void Bind(EngineRosterRow row) => _row = row;

        public Car Car => _row != null ? RowEngine(_row) : null;

        public bool IsLive => isActiveAndEnabled;

        public bool ShowsConsist => true;

        public void OnPointerEnter(PointerEventData eventData) => PipTooltip.Show(this);

        public void OnPointerExit(PointerEventData eventData) => PipTooltip.Hide(this);

        private void OnDisable() => PipTooltip.Hide(this);

        public static void RemoveAll()
        {
            foreach (RosterHover hover in FindObjectsByType<RosterHover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Destroy(hover);
        }
    }
}
