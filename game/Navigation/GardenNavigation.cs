using System;
using System.Collections.Generic;

namespace Ff8.Accessibility.Navigation;

internal static class GardenNavigation
{
    internal const int Floor = 451;

    internal static bool TryStory(FieldSnapshot frame, List<FieldTarget> result)
    {
        void Person(string name)
        {
            var actor = frame.Targets.Find(t => t.Kind == CueKind.Person && t.Label == name);
            if (actor != null) result.Add(actor);
        }
        void Step(int id)
        {
            var target = frame.Targets.Find(t => t.Id == id);
            if (target != null) result.Add(target);
        }
        void ThroughGate(int id)
        {
            var gate = frame.Targets.Find(t => t.Id == id && t.Kind == CueKind.Object);
            if (gate == null) return;
            var step = gate.ForStory(gate.Label);
            step.CrossOnContact = true;
            result.Add(step);
        }
        switch (frame.Id, frame.StoryProgress)
        {
            case (702, 321):
                // Each conversation changes only its own byte to 3. The
                // director changes all four to 10 before the floor trigger.
                if (frame.GardenTalk is not { Length: 4 } talk) return true;
                if (talk[0] == 1) Person("Zell");
                else
                {
                    if (talk[2] == 2) Person("Rinoa");
                    if (talk[3] == 2) Person("Quistis");
                    if (talk[0] == 2) Person("Zell");
                    if (talk[1] == 2) Person("Selphie");
                    if (talk is [10, 10, 10, 10]) Step(Floor);
                }
                return true;
            case (686, 323) when frame.Targets.Exists(t => t.Id == Floor):
                Step(Floor);
                return true;
            case (685, 323):
                // The announcement that advances 323 to 324 is delayed.
                var south = frame.Targets.Find(t => t.Destination == 679);
                if (south != null) result.Add(south);
                return true;
            case (679, 321) when !frame.Targets.Exists(t => t.Destination == 685):
                ThroughGate(422);
                return true;
            case (679, 324):
                Person("Quistis");
                if (result.Count == 0) ThroughGate(423);
                return true;
            case (679, 328):
                // She leaves through the right-hand gateway.
                var gate = frame.Targets.Find(t => t.Id == 302 && t.Destination == 677)
                    ?? frame.Targets.Find(t => t.Destination == 677);
                if (gate != null) result.Add(gate);
                return true;
            case (712, 330):
                Person("Rinoa");
                return true;
            case (712, 333):
                // Irvine's own conversation is optional. Talking to any
                // of the other four after his introduction moves on.
                Person("Rinoa");
                Person("Zell");
                Person("Quistis");
                Person("Selphie");
                return true;
            default: return false;
        }
    }

    // Rinoa moves into the narrow left aisle after her conversation.
    // The pass-through space beside Zell is wide enough for the return.
    internal static FieldPoint[] ReceptionTurns(FieldPoint p, FieldPoint rinoa, bool selphie)
    {
        var left = new FieldPoint(-642, 925, 0);
        var across = new FieldPoint(-170, 926, 0);
        var top = new FieldPoint(172, 730, 0);
        if (rinoa.PlanarDistance(new FieldPoint(-201, 318, 0)) < 24 &&
            (p.Y < 310 && p.X is > -300 and < 260 || p.X is > 103 and < 260 && p.Y < 660))
        {
            var path = new List<FieldPoint>();
            if (p.X < 125)
            {
                if (p.Y > 185) path.Add(new FieldPoint(-173, 130, 0));
                path.Add(new FieldPoint(170, 125, 0));
            }
            path.Add(top);
            if (selphie) { path.Add(across); path.Add(left); }
            return path.ToArray();
        }
        if (selphie && p.X > -540)
            return p.Y < 802 ? new[] { across, left } : new[] { left };
        return null;
    }

    internal static FieldPoint[] Turnstile(FieldPoint p, bool north)
    {
        int sign = north ? 1 : -1;
        double y = sign * p.Y;
        if (y >= 185) return null;
        int x = north ? 324 : 564;
        var clear = new FieldPoint(x, sign * 230, 0);
        return y < -285 || y < -180 && Math.Abs(p.X - x) > 68
            ? new[] { new FieldPoint(x, -sign * 250, 0), clear } : new[] { clear };
    }

    internal static FieldPoint[] Turns(int field, int destination, FieldPoint p)
    {
        if (field == 679 && destination is 685 or 677) return Turnstile(p, destination == 685);
        if (field == 691 && destination == 702)
        {
            // Approach the recessed door from the wide part of the hall.
            var door = new FieldPoint(596, -1840, 0);
            if (p.Y > -1530 && p.Z < -40)
                return new[] { new FieldPoint(0, -1398, 0), new FieldPoint(68, -1785, 0), door };
            if (p.Y > -1690 && p.X < 250)
                return new[] { new FieldPoint(68, -1785, 0), door };
            if (p.Y > -1750 || Math.Abs(p.X - 596) > 125) return new[] { door };
        }
        if (field == 685 && destination is 686 or 679 && Math.Abs(p.X) < 850)
        {
            int sign = destination == 686 ? 1 : -1;
            double y = p.Y * sign;
            var far = new FieldPoint(-175, 1080 * sign, 353);
            if (y < -1170) return new[] { new FieldPoint(-175, -1080 * sign, 353), far };
            if (y < 930) return new[] { far };
        }
        return null;
    }
}
