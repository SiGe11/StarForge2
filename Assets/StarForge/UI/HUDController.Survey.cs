// HUDController.Survey.cs -- research on the HUD (backlog 34, World/GameWorld.Survey): the bearings beside ore and supply,
// shown once a Survey Post stands (or any was taken), and what an outcrop's panel says of its bearing.
using UnityEngine.UIElements;
using StarForge.Game;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.UI
{
    public sealed partial class HUDController
    {
        VisualElement bearingResource;
        int shownBearings = -1;      // -1: the figure is hidden
        int tipBearings = -1;
        float bearingsLookAt;

        /// <summary>Written only on a change; whether a post stands is asked twice a second.</summary>
        void UpdateBearings(Faction F)
        {
            if (shownBearings >= 0 && F.bearingsTaken > 0) { ShowBearings(F.bearings); return; }
            float now = UnityEngine.Time.unscaledTime;
            if (now < bearingsLookAt) return;
            bearingsLookAt = now + 0.5f;
            int team = player != null ? player.team : 0;
            ShowBearings(F.bearingsTaken > 0 || world.HasComplete(team, UnitType.SurveyPost) ? F.bearings : -1);
        }

        void ShowBearings(int n)
        {
            if (n == shownBearings) return;
            if ((n < 0) != (shownBearings < 0)) bearingResource.style.display = n < 0 ? DisplayStyle.None : DisplayStyle.Flex;
            shownBearings = n;
            if (n >= 0) bearingLabel.text = n.ToString();
        }

        /// <summary>Only once the side has to do with research: else an outcrop's panel is as it was.</summary>
        string BearingText(Unit node)
        {
            if (shownBearings < 0) return "";
            return GameWorld.HasRead(player != null ? player.team : 0, node) ? "  ·  Bearing taken" : "  ·  No bearing yet";
        }

        void BearingTooltip(Faction F)
        {
            if (tipResource == 2 && tipA == F.bearings && tipBearings == F.bearingsTaken) return;
            tipResource = 2; tipA = F.bearings; tipBearings = F.bearingsTaken;
            tooltipTitle.text = "Bearings";
            tooltipCost.text = $"{F.bearingsTaken} taken";
            tooltipBody.text = "A Surveyor takes one from each outcrop he reads. The Survey Post draws its sheets with them, and with ore.";
        }
    }
}
