using System;
using System.Linq;
using Ff8.Accessibility.Navigation;

internal static class TimberChecks
{
    internal static void Run(Action<bool,string> check)
    {
        MeshLocation pos = new(new FieldPoint(0,0,0),0);
        FieldTarget Exit(int dest) => new(300,"Door",CueKind.Exit,pos,6) { Destination=dest };
        FieldTarget Person(string name, int script) => new(104,name,CueKind.Person,pos,80) { Script=script };
        FieldSnapshot Room(int f, int stage, params FieldTarget[] targets) =>
            new() { Id=f, StoryProgress=stage, Targets=targets.ToList(), Player=pos };
        FieldTarget Next(FieldSnapshot room) => GameNavigation.Browse(room,4).SingleOrDefault();

        // Play back the return from the studio with the station open on
        // the map but the actual boarding line still off.
        foreach (var (field,stage,seq,dest) in new[] {
            (913,280,184,914), (927,285,184,926), (926,285,184,898),
            (898,285,190,897), (897,285,192,912), (912,285,192,922),
            (922,285,194,921), (921,285,196,920), (920,285,198,910),
            (910,285,198,911), (911,285,200,910), (910,285,200,920),
            (910,285,202,920), (920,285,204,921), (921,285,206,923),
            (923,285,206,924), (924,285,198,923), (923,285,198,921),
            (909,285,198,923), (908,285,198,920) })
        {
            var correct = Exit(dest);
            var room = Room(field,stage,Exit(999),correct,Person("Quistis",38));
            room.TrainStep = seq;
            check(Next(room) == correct, $"Studio return {field} at {seq} leads to {dest}");
        }
        var upstairs = Room(911,285,Exit(910),Person("Quistis",38),Person("Rinoa",28));
        upstairs.TrainStep = 198;
        upstairs.ResidenceTalk = 0;
        check(Next(upstairs)?.Label == "Quistis","The first upstairs conversation");
        upstairs.ResidenceTalk = 1;
        upstairs.Targets[1].CanConfirm = true;
        check(NavigationSpeech.Start(upstairs,Next(upstairs))=="Auto-walk. Talk to Quistis again." &&
            NavigationSpeech.Arrival(upstairs,Next(upstairs))=="Reached Quistis. Press Confirm to talk.",
            "Use the reminder on selection and the name at the destination");
        check(Next(upstairs)?.Label == "Talk to Quistis again" && Next(upstairs)?.Script == 38 &&
            Next(upstairs)?.InteractionActor == 4 && upstairs.Targets[1].Label == "Quistis",
            "Repeat the same Quistis interaction without renaming her in People");
        var lastBoarding = new FieldTarget(400,"Train boarding",CueKind.Exit,pos,6);
        var lastPlatform = Room(924,285,Exit(923),lastBoarding,Person("Quistis",38));
        check(Next(lastPlatform)==null,"Do not infer tickets from the location alone");
        lastPlatform.TrainStep=206;
        check(Next(lastPlatform)==lastBoarding,"Use the active boarding line after Zone");
        lastPlatform.Targets.Remove(lastBoarding);
        check(Next(lastPlatform)==null,"Never replace a missing boarding line with Quistis");
        var passengerCar=Room(265,290,Person("Zell",25),Person("Selphie",46),
            new FieldTarget(500,"Train corridor",CueKind.Exit,pos,6));
        check(Next(passengerCar)==null,"Do not guess whether Zell is ready");
        passengerCar.PassengerProgress=50;
        check(Next(passengerCar)?.Label=="Train corridor","Visit the corridor before Zell offers the choice");
        check(Next(Room(263,290,new FieldTarget(500,"Passenger car",CueKind.Exit,pos,6)))?.Label=="Passenger car",
            "Return from the corridor");
        passengerCar.PassengerProgress=100;
        check(Next(passengerCar)?.Label=="Zell","Zell now offers Leave him alone");
        passengerCar.Targets.RemoveAt(0);
        check(Next(passengerCar)==null,"Do not send the player back into the corridor when Zell disappears");
        foreach (var (from,to) in new[] {
            (268,269),(270,272),(272,355),(355,356),(356,274),(274,275),(275,357),
            (354,381),(381,384),(384,355),(387,393),(393,390),(390,357),(357,358) })
        {
            var door=Exit(to);
            var room=Room(from,290,Exit(999),door);
            check(Next(room)==door,$"Laguna second dream {from} leads to {to}");
        }
        var lastStairs = new FieldTarget(500,"Ladder down",CueKind.Exit,pos,6);
        var battleLine = new FieldTarget(501,StoryNavigation.SceneCrossing(269,73,290),CueKind.Exit,pos,6)
            {StoryOnly=true,Script=73};
        var slope=Room(269,290,lastStairs,battleLine,Exit(271));
        slope.TrainStep=500;
        check(Next(slope)==battleLine,"Approach the encounters before choosing a ladder");
        slope.TrainStep=510;
        check(Next(slope)==lastStairs && Next(Room(271,290,lastStairs))==lastStairs,"Both excavation ladders");
        var cliff=new FieldTarget(500,"Cliff path",CueKind.Exit,pos,6);
        check(Next(Room(358,290,Exit(357),cliff))==cliff,"Cliff event instead of the return exit");
        foreach (var (field,script,bit) in new[] {(354,38,1),(355,21,2)})
        {
            var oldKey=new FieldTarget(501,StoryNavigation.SceneCrossing(field,script,290),CueKind.Exit,pos,6)
                { StoryOnly=true, Script=script };
            var room=Room(field,290,Exit(field==354?381:356),oldKey);
            room.Excavation=0;
            check(GameNavigation.Browse(room,4).Last().Label=="Optional. Old key" &&
                !GameNavigation.Browse(room,0).Contains(oldKey),"Old key is opt-in on "+field);
            room.Excavation=bit;
            check(Next(room)?.Kind==CueKind.Exit && !Next(room).StoryOnly,"Retire the key on "+field);
        }
        FieldTarget Part(int id,string label) => new(id,label,CueKind.Object,pos,28);
        string[] Options(FieldSnapshot room) => GameNavigation.Browse(room,4).Skip(1).Select(t=>t.Label).ToArray();
        var levers=Room(381,290,Exit(384),Part(104,"Middle hatch lever"),Part(103,"Left hatch lever"),
            Part(105,"Right hatch lever"));
        levers.Excavation=levers.LeftHatch=levers.RightHatch=0;
        check(Options(levers).SequenceEqual(new[]{"Optional. Middle hatch lever"}),"Center hatch first");
        levers.Excavation=4;
        levers.LeftHatch=8;
        check(Options(levers).SequenceEqual(new[]{"Optional. Right hatch lever"}),"Remove the armed left lever");
        levers.RightHatch=16;
        check(Options(levers).Length==0,"Remove the opened right hatch");
        var west=Room(381,290,Exit(354),Part(103,"Left hatch lever"));
        west.Excavation=4;
        west.LeftHatch=west.RightHatch=0;
        check(GameNavigation.Browse(west,4).First().Destination==354 &&
            Options(west).SequenceEqual(new[]{"Optional. Left hatch lever"}),"Return on the reachable side of the open hatch");
        var cave=Room(355,290,new FieldTarget(300,"Rocky slope",CueKind.Exit,pos,6){Destination=356},
            new FieldTarget(301,"Lower tunnel",CueKind.Exit,pos,6){Destination=272},
            new FieldTarget(302,"Ramp",CueKind.Exit,pos,6){Destination=384});
        cave.LeftHatch=cave.RightHatch=0;
        cave.Excavation=2;
        check(Options(cave).SequenceEqual(new[]{"Optional. Ramp"}),"Hatch detour before opening the middle");
        cave.Excavation=6;
        check(Options(cave).SequenceEqual(new[]{"Optional. Lower tunnel","Optional. Ramp"}),
            "Guide both active sides when the center opens");
        cave.Excavation=7;
        cave.LeftHatch=cave.RightHatch=8;
        check(Next(cave)?.Destination==356,"Completed optional loop leaves the main exit");
        var dual=Room(356,290,new FieldTarget(301,"Lit tunnel",CueKind.Exit,pos,6){Destination=274},
            new FieldTarget(302,"Lit tunnel",CueKind.Exit,new MeshLocation(new FieldPoint(240,0,0),1),6){Destination=274},
            new FieldTarget(300,"Upper tunnel",CueKind.Exit,pos,6){Destination=387});
        dual.Excavation=7;
        check(StoryNavigation.Targets(dual,302).First().Id==302 &&
            Options(dual).SequenceEqual(new[]{"Optional. Upper tunnel"}),"Keep the selected tunnel stable alongside the switches");
        dual.Excavation=215;
        check(Next(dual)?.Destination==274,"Completed switches and boulder remove the detour");
        var switches=Room(387,290,Exit(393),Part(400,"Detonator"));
        foreach (var (flags,label) in new[]{(0,"Optional. Red switch"),(64,"Optional. Red switch"),
            (16,"Optional. Blue switch"),(80,(string)null)})
        {
            switches.Excavation=flags;
            check(Options(switches).SingleOrDefault()==label,"Respect the actual switch choices "+flags);
        }
        var rock=Room(390,290,Exit(357),Part(103,"Boulder"));
        rock.Excavation=0;
        check(Options(rock).Single()=="Optional. Boulder","Optional boulder alongside exit");
        check(NavigationSpeech.Arrival(rock,GameNavigation.Browse(rock,4).Last())=="Reached Boulder.",
            "The optional prefix belongs to navigation, not the arrival message");
        rock.Excavation=128;
        check(Options(rock).Length==0,"Completed boulder disappears");
        check(Next(Room(390,290,Exit(357)))?.Destination==357,"Missing flags keep main path");
        check(Next(Room(268,315,Exit(269)))==null,"Do not reuse Laguna's route after waking up");

        foreach (var (field,stage,dest) in new[] {
            (263,205,264), (818,22,819), (819,22,817), (819,216,817), (817,216,820),
            (817,217,820), (820,217,821), (820,218,821), (757,222,759), (759,222,741),
            (741,222,736), (736,223,717), (717,228,736), (892,235,894), (894,235,895) })
        {
            var door=Exit(dest);
            check(Next(Room(field,stage,Exit(999),door))==door && Next(Room(field,stage,Exit(999)))==null,
                $"Use the available forward exit in {field} during {stage}");
        }
        check(FieldReader.HotelBarTurn(new FieldPoint(789,-1455,0))?.Length==1 &&
            FieldReader.HotelBarTurn(new FieldPoint(513,-1098,0))?[0].Y==-850 &&
            FieldReader.HotelBarTurn(new FieldPoint(513,-850,0))==null &&
            FieldReader.HotelBarTurn(new FieldPoint(-1365,-145,900))==null,
            "Clear the corner of the table before turning toward the hotel stairs");
        check(StoryNavigation.SameForestExit(Room(819,216,Exit(817)),22,300,-1) &&
            StoryNavigation.SameForestExit(Room(817,217,Exit(820)),216,300,-1) &&
            !StoryNavigation.SameForestExit(Room(819,216,Exit(818)),22,300,-1) &&
            !StoryNavigation.SameForestExit(Room(817,217),216,300,-1),
            "Keep the existing forest exit through movement dialogue only while it stays available");
        check(ZoneAnnouncements.WaitHint(738,228,0)=="Move south toward Julia." &&
            ZoneAnnouncements.WaitHint(738,228,2)=="Talk to Julia again." &&
            ZoneAnnouncements.WaitHint(738,228,1)==null && ZoneAnnouncements.WaitHint(738,228)==null &&
            ZoneAnnouncements.WaitHint(738,233,0)==null,"Cue only the active hotel conversation breaks");
        var ticket=new FieldTarget(500,"Train platform ticket check",CueKind.Object,pos,22) { Script=85 };
        var platform=Exit(104);
        var station=Room(127,205,ticket,platform);
        check(Next(station)==null,"Missing ticket state cannot send the player through a closed gate");
        station.TicketBought=false;
        check(Next(station)==ticket,"Buy the ticket first");
        station.TicketBought=true;
        check(Next(station)==platform,"Use the platform after purchase");
        foreach (var (field,stage,script) in new[] { (104,205,81), (264,205,115), (717,224,170) })
        {
            var line=new FieldTarget(500,StoryNavigation.SceneCrossing(field,script,stage),CueKind.Exit,pos,6)
                { Script=script, StoryOnly=true };
            var room=Room(field,stage,Person("Zell",33),line);
            check(NavigationSpeech.Start(room,line)=="Auto-walk. "+line.Label+".",
                $"Speak the movement instruction as a sentence in {field}");
            check(line.Label!=null && Next(room)==line && !GameNavigation.Browse(room,1).Contains(line)
                && StoryNavigation.SceneCrossing(field,script,stage+1)==null,
                $"Select only the active scene crossing in {field}");
        }
        var corridor=new FieldTarget(500,"Train corridor",CueKind.Exit,pos,6);
        check(Next(Room(265,205,Person("Zell",25),corridor))==corridor,"Do not loop back to Zell by the save point");
        var van=new FieldTarget(405,"Van",CueKind.Object,pos,42) { InteractionActor=3,CanConfirm=true };
        check(Next(Room(821,218,van))==van && NavigationSpeech.Arrival(Room(821,218),van).Contains("Press Confirm"),
            "A ready van tells the player to press Confirm");
        var waitress=Person("Waitress",139);
        var julia=Person("Julia",117);
        var kiros=Person("Kiros",67);
        var front=Person("Receptionist",53);
        check(Next(Room(717,223,julia,waitress))==waitress && Next(Room(736,228,front,Exit(717)))==front,
            "Waitress before the piano and receptionist after the invitation");
        kiros.InteractionActor=-1;
        var table=Next(Room(717,226,kiros,julia));
        check(table?.Label=="Return to the table" && table.StoryOnly && table.Id==kiros.Id,
            "Return to Kiros by contact instead of repeating his optional dialogue");
        var hotel=Room(738,228,julia);
        foreach (int phase in new[] {-1,0,1,2,3})
        {
            hotel.JuliaStep=phase;
            check(Next(hotel)==(phase is 0 or 2 ? julia : null),"Julia at the two playable conversation breaks");
        }
        // From the second conversation in the copied save, the former
        // marker said reached at (-11,205). Confirm only worked a step later.
        hotel.JuliaStep=2;
        hotel.Player=new MeshLocation(new FieldPoint(-11,205,0),51);
        hotel.FieldYaw=128;
        julia.ActorModel=8;
        julia.CuePoint=new FieldPoint(84,301,0);
        var chair=GameNavigation.JuliaFinalStep(hotel,julia,10);
        check(chair.HasValue && new AutoWalk().Step(hotel,julia,new[]{chair.Value},10,410)==9,
            "Step up and right at the second chair when Confirm is still out of range");
        check(GameNavigation.JuliaFinalStep(hotel,julia,60)==null,
            "Follow the hotel walkmesh before the final turn");
        julia.CanConfirm=true;
        check(GameNavigation.JuliaFinalStep(hotel,julia,10)==null,
            "Give the player Confirm as soon as Julia can receive it");
        var man=Person("Man at the station",81);
        man.InteractionActor=-1;
        var departure=Exit(918);
        var timber=Room(919,235,man,departure);
        check(FieldReader.StationContactState(650,0)==false && FieldReader.StationContactState(1,1)==true &&
            FieldReader.StationContactState(1,0)==null && FieldReader.StationContactState(48,1)==null,
            "Use Watts's actual contact transition even when the password leaves B535 clear");
        timber.ContactMet=FieldReader.StationContactState(650,0);
        check(Next(timber)?.Id==man.Id && Next(timber)?.StoryOnly==true,"Walk up to the contact before departure");
        timber.ContactMet=FieldReader.StationContactState(1,1);
        check(Next(timber)==departure,"Follow the contact after the rendezvous");
        foreach (string label in new[] { "Woman on the bed", "Woman" })
        {
            var woman=Person(label,20);
            check(Next(Room(895,235,Person("Dog",42),woman))==woman, "Follow the visible third-car interaction: "+label);
        }
        check(Next(Room(895,235,Person("Dog",42)))==null,"The dog cannot substitute for the story interaction");
        TrainChecks.Run(check);
        var watts=Person("Watts",65);
        var frontCar=Exit(892);
        var briefing=Exit(893);
        var orders=Room(893,255,Person("Zone",1),watts,frontCar);
        orders.TrainStep=112;
        check(Next(orders)==frontCar,"Leave the briefing car to start the mission, even when Zone is closer");
        var car=Room(892,255,Person("Zone",2),watts,briefing);
        check(Next(car)==null,"Do not guess whether the party has returned from the mission");
        car.TrainStep=112;
        check(Next(car)==watts,"Speak to Watts in the front car to start the mission");
        car.TrainStep=154;
        check(Next(car)==null,"Do not send the player back to Watts after uncoupling");
        var negotiations=Person("Rinoa",54);
        car.Targets.Add(negotiations);
        orders.TrainStep=154;
        check(Next(car)==negotiations && Next(orders)==frontCar,
            "Return to the front car for Rinoa's Ready choice after the second coupling");
        var crossing=new FieldTarget(432,"Next train car",CueKind.Object,pos,24);
        var rinoaRoof=Person("Rinoa",15);
        rinoaRoof.InteractionActor=-1;
        check(Next(Room(930,255,crossing,rinoaRoof)) is { Label: "Approach Rinoa", Kind: CueKind.Exit },
            "Reach the contact scene before trying to pass Rinoa on the roof");
        foreach (int roof in new[] {930,931,932,902,903})
            check(Next(Room(roof,255,crossing))==crossing && Next(Room(roof,255))==null,
                $"Offer only the active next car crossing in roof field {roof}");
        var departureCar=Room(892,270,Person("Rinoa",54),watts,briefing);
        check(Next(departureCar)==null,"Do not guess the departure state from the car alone");
        departureCar.TrainStep=174;
        check(Next(departureCar)==watts,"Watts handles departure after party selection");
        foreach(var field in new[]{893,894,895})
        {
            var exit=Exit(field==895?894:892);
            var back=Room(field,270,Person("Zone",87),Person("Selphie",57),exit);
            back.TrainStep=174;
            check(Next(back)==exit,"Leave car "+field+" for Watts");
        }
        foreach(var (field,dest) in new (int,int)[] {
            (899,916),(900,916),(901,900),(916,917),(917,918),(918,920),(919,918),
            (904,908),(907,908),(908,920),(910,920),(911,910),(909,923),(924,923),
            (920,921),(923,921),(921,922),(922,912),(897,898),(898,926)})
        {
            var door=Exit(dest);
            var wrong=Exit(field==920?910:field==910?911:field==911?897:999);
            var town=Room(field,270,wrong,Person("Man by Timber Maniacs",99),door);
            check(Next(town)==door && Next(Room(field,270,wrong))==null,
                $"Only the available forward route to the TV station from {field}");
        }
        var drunk=Person("Drifter",74);
        var alley=Exit(897);
        var pub=Room(912,270,alley,Person("Pub owner",60),drunk);
        check(Next(pub)==null,"Unknown pub sequence never assumes the alley is open");
        pub.TrainStep=182;
        check(Next(pub)==drunk,"Guide to the Drifter while the listed door is blocked");
        pub.Targets.Remove(drunk);
        check(Next(pub)==null,"Do not substitute another patron for the Drifter");
        pub.Targets.Add(drunk);
        pub.TrainStep=184;
        check(Next(pub)==alley,"Switch immediately to the alley after either solution");
        var stairs=new FieldTarget(500,"Stairs to the outdoor TV",CueKind.Exit,pos,8)
            { StoryOnly=true,Script=108 };
        var tv=Room(926,270,Exit(898),Exit(927),stairs);
        check(Next(tv)==stairs && Next(Room(926,270,Exit(927)))==null &&
            GameNavigation.Browse(tv,0).All(t=>t!=stairs),"Use the active broadcast trigger, not the locked station door");
        var studio=Exit(913);
        check(Next(Room(927,280,Exit(926),studio))==studio,"Enter the studio after the broadcast");
        var side=FieldReader.FrontCarTurn(new FieldPoint(-111,-377,0));
        check(side?.Length==1 && side[0].X==-19 && side[0].Y==-377 &&
            FieldReader.FrontCarTurn(side[0])==null && FieldReader.FrontCarTurn(new FieldPoint(-80,-720,0))==null,
            "After party selection leave the tight aisle to the right without pulling the player back");
        var post=new FieldPoint(-455,474,0);
        int clearance=FieldReader.HiddenObstacleRadius(897,80,13,post,96);
        var wall=new FieldObstacle(108,post,clearance);
        check(clearance==96 && wall.Blocks(new FieldPoint(-174,419,0),new FieldPoint(-600,419,0)) &&
            !wall.Blocks(new FieldPoint(-174,44,0),new FieldPoint(-600,44,0)),
            "Route around the active collision at the alley wall without blocking the lower path");
        check(FieldReader.HiddenObstacleRadius(897,80,13,pos.Position,96)==0 &&
            FieldReader.HiddenObstacleRadius(897,84,14,post,96)==0 &&
            FieldReader.HiddenObstacleRadius(907,80,13,post,96)==0 &&
            FieldReader.HiddenObstacleRadius(371,81,6,new FieldPoint(-971,-3007,0),96)==48,
            "Ignore unrelated hidden actors and preserve the elevator approach");
        var origin=new FieldPoint(56,-501,0);
        bool Active(int flags=8,int disabled=0,int stock=0) =>
            FieldReader.DarkroomPointActive(28,7,flags,disabled,origin,stock);
        check(Active() && Active(stock:4) && Active(stock:247) && !Active(stock:8) && !Active(stock:12),
            "Only stocked states of darkroom point 14 qualify, regardless of neighboring flags");
        check(!Active(flags:12) && !Active(flags:0) && !Active(disabled:1) &&
            !FieldReader.DarkroomPointActive(28,6,8,0,origin,0) &&
            !FieldReader.DarkroomPointActive(29,7,8,0,origin,0) &&
            !FieldReader.DarkroomPointActive(28,7,8,0,new FieldPoint(0,0,0),0),
            "Reject inactive, unrelated and misplaced darkroom actors");
        var kid=Person("Running boy",97);
        kid.ActorModel=18; kid.CanConfirm=true;
        var hall=Room(165,205,kid);
        var chase=new AutoWalk(true);
        check(chase.WithContext(0)==32 && chase.WithContext(8)==40 && new AutoWalk().WithContext(8)==8,
            "Only a runner chase exempts Card from manual takeover");
        check(chase.MatchPace(hall,kid) && !chase.MatchPace(hall,julia) &&
            !chase.MatchPace(Room(166,205),kid),"Pace only the active runner in his own room");
        kid.CanConfirm=false;
        check(!chase.MatchPace(hall,kid) && !chase.AnnounceCardWindow(false,100) &&
            chase.AnnounceCardWindow(true,200) && !chase.AnnounceCardWindow(true,300) &&
            !chase.AnnounceCardWindow(true,900) && chase.AnnounceCardWindow(true,3100),
            "Continue after a missed window and avoid repeated speech during a pass");
        check(NavigationSpeech.Start(hall,kid,true).Contains("Release the trigger") &&
            !NavigationSpeech.Start(hall,kid,false).Contains("trigger"),"Controller reminder before manual taps");
    }
}
