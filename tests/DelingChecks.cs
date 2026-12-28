using System;
using System.Linq;
using Ff8.Accessibility.Navigation;

internal static class DelingChecks
{
    internal static void Run(Action<bool, string> check)
    {
        MeshLocation pos = new(new FieldPoint(0, 0, 0), 0);
        FieldTarget Exit(int dest, int id = 300) =>
            new(id, FieldReader.ExitName(checked((ushort)756), (ushort)dest) ?? "Street",
                CueKind.Exit, pos, 6) { Destination = dest };
        FieldTarget Local(string label, int id = 104, CueKind kind = CueKind.Person) =>
            new(id, label, kind, pos, 42);
        FieldSnapshot Room(int id, int stage, params FieldTarget[] targets) =>
            new() { Id = id, StoryProgress = stage, Targets = targets.ToList(), Player = pos };
        FieldTarget Next(FieldSnapshot frame) => GameNavigation.Browse(frame, 4).FirstOrDefault();
        const int places = GameNavigation.PlacesGroup;
        check(GameNavigation.NextGroup(0, true, false, true) == 4 &&
            GameNavigation.NextGroup(4, true, false, true) == places &&
            GameNavigation.NextGroup(3, false, false, true) == places &&
            GameNavigation.NextGroup(places, false, false, true) == 4 &&
            GameNavigation.NextGroup(places, true, false, true) == 3, "Places keeps the Story shortcut");
        var room = Room(753, 348, Exit(752), Local("Irvine"));
        check(Next(room)?.Label == "Irvine", "Station party conversation comes before the exits");
        room.Targets.Clear();
        check(Next(room) == null, "A missing party member is never invented");
        room = Room(752, 348, Exit(720), Local("Escalator up", 400, CueKind.Exit));
        room.Player = new(new FieldPoint(0,0,-1008), 0);
        check(Next(room)?.Id == 400, "Take the escalator on the lower station floor");
        foreach (var (from, to) in new[] { (720,752),(752,753),(753,756),(756,760),
            (760,761),(741,742),(742,743),(743,761),(750,760),(751,761) })
        {
            room = Room(from,351,Exit(999,304),Exit(to));
            check(Next(room)?.Destination == to, $"The guard route leads from {from} to {to}");
            check(FieldReader.ExitName((ushort)from, (ushort)to) != null, $"Named crossing {from} to {to}");
        }
        room = Room(761,350,Local("Mansion guard"),Exit(726));
        check(Next(room)?.Id == 104, "Talk to the guard before looking for the tomb");
        room.StoryProgress = 353;
        room.Targets.Add(Local("Mansion gate", 301, CueKind.Exit));
        check(Next(room)?.Id == 301, "The accepted ID opens the mansion");
        room = Room(736,351,Exit(741));
        var list = GameNavigation.Browse(room,places);
        check(list.Count >= 2 && list[0].Place == "Junk shop" && list[1].Place == "Item shop" &&
            list[0].Id == list[1].Id && list[0].Label != list[1].Label && room.Targets.Count == 1 &&
            !room.Targets[0].StoryOnly, "Two shop destinations sharing a doorway stay distinct and silent in proximity");
        room = Room(741,351,Exit(742,301),Exit(742,302),Exit(742,303));
        room.Player = new(new FieldPoint(-1230,2302,0),0);
        check(DelingNavigation.Place(room,"Junk shop")?.Id == 303 &&
            DelingNavigation.Place(room,"Item shop",302)?.Id == 302, "Keep a chosen crossing and prefer the hotel sidewalk");
        var junk = Local("Junk shop",500,CueKind.Object);
        junk.CrossOnContact = true;
        room = Room(742,352,junk,Local("Item shop",501,CueKind.Object));
        check(DelingNavigation.Place(room,"Junk shop") is { Id:500, CrossOnContact:true } &&
            DelingNavigation.Place(room,"Item shop")?.Id == 501, "The two shop entrances have different live triggers");
        room.Targets.Remove(junk);
        check(DelingNavigation.Place(room,"Junk shop") == null, "Inactive shop lines do not yield a target");
        check(new[] { 222, 358, 387, -1 }.All(stage => GameNavigation.Browse(Room(741,stage,Exit(742)),places).Count == 0),
            "No city services during the dream, parade or an unknown state");
        room = Room(750,352,Local("World map",500,CueKind.Exit),Exit(760));
        check(Next(room)?.Id == 500, "The escort leaves Story pointing out of town");
        room.SwordRead = true;
        check(Next(room)?.Destination == 760, "Take the city street back from car rental");
        room = Room(-2,352,Local("Deling City",901,CueKind.Exit),Local("Tomb of the Unknown King",902,CueKind.Exit));
        check(Next(room)?.Id == 902 && GameNavigation.Browse(room,4).Count == 2, "Both world routes survive reloading story 352");
        room.SwordRead = true;
        check(Next(room)?.Id == 901, "After the inscription Deling City is first");
        room = Room(784,352,Local("Sword",106,CueKind.Object),Local("Passage back",503,CueKind.Exit));
        room.TombPassage = 1;
        check(Next(room)?.Id == 106, "Inspect the sword at the first junction");
        room.SwordRead = true;
        check(Next(room)?.Id == 503, "The return starts by turning back from the sword");
        room.TombPassage = 4;
        check(Next(room)?.Id == 503 && !GameNavigation.Browse(room,4).Any(t => t.Id == 106),
            "Reused junctions do not keep the inscription");
        check(DelingNavigation.Passage(783,0,false) == 0 && DelingNavigation.Passage(783,6,false) == 0 &&
            DelingNavigation.Passage(784,18,false) == 0 && DelingNavigation.Passage(784,1,true) == 3 &&
            DelingNavigation.Passage(784,255,true) == -1, "Tomb directions follow the active corridor");
        check(FieldReader.HiddenObstacleRadius(742,98,7,pos.Position,228) > 0 &&
            FieldReader.HiddenObstacleRadius(742,98,8,pos.Position,228) == 0,
            "The solid bus queue affects walking without adding a target");
    }
}
