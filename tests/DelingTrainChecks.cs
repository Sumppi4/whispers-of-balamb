using System;
using System.Linq;
using Ff8.Accessibility.Menus;
using Ff8.Accessibility.Navigation;

internal static class DelingTrainChecks
{
    internal static void Run(Action<bool, string> check)
    {
        MeshLocation pos = new(new FieldPoint(0, 0, 0), 0);
        FieldSnapshot Room(int field, int stage, params FieldTarget[] targets) =>
            new() { Id = field, StoryProgress = stage, Player = pos, Targets = targets.ToList() };
        FieldTarget Story(FieldSnapshot frame) => GameNavigation.Browse(frame, 4).SingleOrDefault();
        FieldTarget Exit(int id, int script, string label) =>
            new(id, label, CueKind.Exit, pos, 6) { Script = script };

        var station = Exit(606, -1, "Galbadia Garden Station");
        var city = Exit(607, -1, "Deling City");
        var world = Room(-2, 345, city, station);
        check(Story(world) == station, "Story on Monterosa Plateau uses the station, even with the city in range");
        world.Targets.Remove(station);
        check(Story(world) == null, "An unavailable station must not send the player across the roadblock");
        world.ContinuedBeacon = station;
        check(StoryNavigation.Targets(world, station.Id).Single() == station && Story(world) == null,
            "Retain a selected station beacon as terrain streams without inventing other targets");
        world.StoryProgress = 348;
        check(Story(world) == city, "Target Deling City after boarding");

        var student = new FieldTarget(101, "Student", CueKind.Person, pos, 60) { Script = 34, ActorModel = 7 };
        var attendant = new FieldTarget(103, "Station attendant", CueKind.Person, pos, 60)
            { Script = 30, ActorModel = 6, CanConfirm = true };
        var platform = Room(708, 345, student, attendant);
        var ticket = Story(platform);
        check(ticket?.Id == attendant.Id && ticket.Label == "Ticket to Deling City. Station attendant" &&
            ticket.CanConfirm && ticket.Script == 30 && ticket.InteractionActor == 3 &&
            NavigationSpeech.Arrival(platform, ticket) == "Reached Station attendant. Press Confirm to talk.",
            "Offer the live ticket seller and leave the purchase to the player");
        check(attendant.Label == "Station attendant" && !attendant.StoryOnly,
            "Leave normal NPC navigation unchanged");
        platform.Targets.Remove(attendant);
        check(Story(platform) == null, "Students cannot substitute for an inactive attendant");

        var corridor = Exit(500, 110, "Train corridor");
        var group = Exit(501, 118, StoryNavigation.SceneCrossing(265, 118, 348));
        group.StoryOnly = true;
        var car = Room(265, 348, corridor, group);
        check(Story(car) == null, "Do not guess the boarding step when the train state is unreadable");
        car.PassengerProgress = 100;
        check(Story(car) == group && group.Label == "Join the group to start the train" &&
            !DelingNavigation.TrainLine(110, 100), "The corridor does nothing until the train departs");
        check(NavigationSpeech.Start(car, group) == "Auto-walk. Join the group to start the train." &&
            !car.CanPlayProximity(group), "Read the departure as a step without adding a false exit sound");
        car.Targets.Remove(group);
        check(Story(car) == null, "Do not fabricate an inactive departure crossing");
        car.Targets.Add(group);
        car.PassengerProgress = 102;
        check(Story(car) == corridor && !DelingNavigation.TrainLine(118, 102),
            "Use the real corridor door once the group scene finishes");
        var back = Exit(500, 39, "Passenger car");
        var hall = Room(263, 348, Exit(301, -1, "SeeD cabin"), back);
        hall.PassengerProgress = 102;
        check(Story(hall) == null, "No reverse direction during the automatic corridor scene");
        hall.PassengerProgress = 104;
        check(Story(hall) == back, "Use the passenger car after Irvine leaves");
        check(Story(Room(267, 348, corridor)) == null, "Do not send the party back out during the arrival sequence");
        var timetable = new MenuOwner(0x46fee0, 0x1d2b36c, 0x123456, 7);
        check(TextWindowReader.IsPlatformAnnouncement(720, timetable),
            "The cycling Deling platform announcement may remain open while walking");
        check(!TextWindowReader.IsPlatformAnnouncement(708, timetable) &&
            !TextWindowReader.IsPlatformAnnouncement(720, timetable with { Module = 0x1d2b330 }) &&
            !TextWindowReader.IsPlatformAnnouncement(720, timetable with { State = 13 }) &&
            !TextWindowReader.IsPlatformAnnouncement(720, timetable with { Loop = 0x53f0f0 }) &&
            !TextWindowReader.IsPlatformAnnouncement(720, timetable with { Update = 0 }),
            "Do not treat tickets, choices, conversations or stale windows as platform announcements");
        var outGate = Exit(300, -1, "Station hall");
        outGate.Destination = 752;
        check(Story(Room(720, 348, outGate))?.Label == "Station square. Next exit. Station hall",
            "Lead the player off the Deling platform toward the station hall");
        FieldPoint[] Platform(double x, double y) =>
            DelingNavigation.StreetTurns(720, 752, 0, new FieldPoint(x, y, 0));
        var fromTrain = Platform(128, 2980);
        check(fromTrain?.Length == 5 && fromTrain[0].X < -170 && fromTrain[0].Y > 2070 &&
            fromTrain[1].X < -170 && fromTrain[1].Y < 1700,
            "Align with the open aisle before the first platform island");
        var fromDivider = Platform(-84, 391);
        check(fromDivider?.Length == 3 && fromDivider[0].X < -120 && fromDivider[0].Y > 391 &&
            fromDivider[1].X < -120 && fromDivider[1].Y < 0,
            "Step clear of the divider before walking through its narrow left lane");
        check(Platform(-184, -596)?.Single().X < -263 && Platform(-272, -1210) == null &&
            DelingNavigation.StreetTurns(752, 720, 0, new FieldPoint(128, 2980, 0)) == null,
            "Approach the exit lane without steering back after the turnstile or on the inbound map");
        var zell = new FieldTarget(101, "Zell", CueKind.Person, pos, 60);
        check(Story(Room(753, 348, zell, Exit(300, -1, "Station hall"))) == zell,
            "Find a present party member on arrival in Deling City");
        check(StoryNavigation.SceneCrossing(265, 118, 290) == null &&
            Story(Room(265, 205, corridor)) == corridor, "Other trips using this car retain their own story");
    }
}
