// PlayerController.Survey.cs -- the Survey Post's card (backlog 34, World/GameWorld.Survey): the two sheets of a step side by
// side with what each does, the one not picked struck out for the match, then the Surveyor.
using System.Collections.Generic;
using UnityEngine;
using StarForge.Sim;
using StarForge.World;

namespace StarForge.View
{
    public sealed partial class PlayerController
    {
        void SurveyCard(List<CardAction> into, Faction F, List<Unit> own)
        {
            Unit busy = null, free = null;
            bool queued = false;
            foreach (var u in own)
            {
                if (u.Type != UnitType.SurveyPost || !u.Complete) continue;
                if (u.sheetDrawing >= 0) busy = u; else free ??= u;
                if (u.queue.Count > 0) queued = true;
            }
            for (int i = 0; i < (int)SurveySheet.Count; i++)
            {
                var s = (SurveySheet)i;
                var info = GameWorld.SheetOf(s);
                bool drawn = world.HasSheet(team, s), gone = world.SheetGone(team, s), drawing = busy != null && busy.sheetDrawing == i;
                string why = world.SheetRefusal(team, s);
                string state = drawing ? $"\nDrawing: {busy.sheetLeft:0}s left." : why != null ? $"\n{why}." : free == null ? "\nThe Survey Post is drawing another sheet." : "";
                // What a pick costs besides its price, said before it is made.
                if (why == null && !drawing) state += $"\nPicking it strikes out the {GameWorld.SheetOf(GameWorld.OtherOf(s)).name} for this match.";
                bool priced = !drawn && !gone;
                into.Add(new CardAction
                {
                    kind = CardKind.DrawSheet, sheet = s, hotkey = info.hotkey,
                    title = drawn ? $"{info.name} (drawn)" : gone ? $"<s>{info.name}</s>" : info.name,
                    body = (priced ? $"{info.bearings} bearings (you have {F.bearings}).\n" : "") + info.blurb + state,
                    cost = priced ? info.cost : 0, time = priced ? info.time : 0f,
                    glyph = drawn ? "✓" : gone ? "✕" : info.name.Substring(0, 1), caption = drawn ? "DRAWN" : gone ? "GONE" : null,
                    enabled = why == null && free != null && F.bearings >= info.bearings && F.ore >= info.cost
                });
            }
            var d = Defs.Get(UnitType.Surveyor);
            bool supplyOk = F.supplyUsed + d.supplyCost <= world.SupplyCap(team);
            string barred = world.TechBarred(team, d.type) ? GameWorld.BarredHere : world.TrainBarred(team, d.type);
            into.Add(new CardAction
            {
                kind = CardKind.Train, type = d.type, hotkey = d.hotkey, title = "Train " + d.displayName,
                body = d.blurb + (barred == null ? "" : $"\n{barred}.") + (supplyOk ? "" : "\nNot enough supply — build a Bunkhouse."),
                cost = d.cost, supply = d.supplyCost, time = d.buildTime, icon = d.icon,
                enabled = F.ore >= d.cost && supplyOk && barred == null
            });
            if (busy != null)
                into.Add(new CardAction { kind = CardKind.CancelSheet, hotkey = 'C', title = "Cancel the sheet", body = "Bearings and ore come back.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
            if (queued)
                into.Add(new CardAction { kind = CardKind.CancelQueue, hotkey = 'X', title = "Cancel last", body = "Refunds the most recently queued unit.", glyph = "✕", icon = Emblems.Get("cancel"), enabled = true });
        }

        void ExecuteSheet(CardAction c, List<Unit> own)
        {
            Unit post = null;
            foreach (var u in own)
                if (u.Type == UnitType.SurveyPost && u.Complete && (u.sheetDrawing >= 0) == (c.kind == CardKind.CancelSheet)) { post = u; break; }
            if (c.kind == CardKind.CancelSheet) { world.CmdCancelSheet(post); return; }
            // The one post busy: asked all the same, for its reason.
            if (post == null) foreach (var u in own) if (u.Type == UnitType.SurveyPost && u.Complete) { post = u; break; }
            world.CmdDrawSheet(post, c.sheet);
        }
    }
}
