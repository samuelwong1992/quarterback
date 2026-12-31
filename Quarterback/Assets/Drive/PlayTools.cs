using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        enum Sheet { Closed, Routes, Plan, Broadcast, Settings, Credits, Scout, Press, Museum, Offers }
        Sheet sheet;
        int routeNumber;
        Rect AfterTouchdown => new Rect(126+(width-286)/2,5,148,44);
        enum Call { Timeout, Hurry, Spike, Kneel, Punt, FieldGoal }
        Rect CallButton(Call call)
        {
            float step = (width-18)/6;
            return new Rect(12+(int)call*step,54,step-6,PlayPicker.ControlsHeight-10);
        }
        Rect ProtectButton => new Rect(width-166,163,156,46);
        Rect PumpButton => new Rect(Mid-60,355,120,56);

        void OpenSheet(Sheet next)
        {
            sheet=next;
            if(next==Sheet.Offers) recruit=0;
            careerButtons.Clear();
            picker.Cancel();
            ResetInput();
        }

        void CloseSheet() => OpenSheet(Sheet.Closed);

        void ToolsScreen()
        {
            careerButtons.Clear();
            if (sheet==Sheet.Broadcast) { Broadcast(); return; }
            Fill(new Rect(0,0,width,H),Navy);
            if (sheet==Sheet.Credits) { Acknowledgements(); return; }
            if (sheet==Sheet.Settings) { GearHud(); return; }
            if (sheet>=Sheet.Scout) { FrontOffice(); return; }
            if (sheet==Sheet.Routes)
            {
                TitleBar("HOT ROUTES",CloseSheet);
                for(int i=0;i<5;i++)
                {
                    int id=i;
                    Key(CellAt(i,5,77,54),"#"+(i+1)+"  "+game.Assignment(i),()=>routeNumber=id,routeNumber==i);
                }
                for(int i=0;i<9;i++)
                {
                    Hot h=(Hot)i;
                    Key(CellAt(i%3,3,164+i/3*74,63),h.ToString().ToUpperInvariant(),()=>{
                        game.Change(routeNumber,h);
                        field.Align(game);
                        field.Signal(routeNumber);
                        CloseSheet();
                    },game.Assignment(routeNumber)==h);
                }
                TextAt(CellAt(0,1,416,60),"Choose a receiver, then a route. Original restores its playbook assignment.",17,Muted);
                return;
            }
            if (game.State==Phase.Ready)
            {
                TitleBar("PASS PROTECTION",CloseSheet);
                TextAt(CellAt(0,1,70,52),game.Eleven ? "Protect a lane at the expense of the others." : "Line adjustments require 11 v 11.",17,Ice);
                if(game.Eleven)
                for(int i=0;i<7;i++)
                {
                    var plan=(Protection)i;
                    Key(CellAt(i%3,3,140+i/3*65,56),plan.ToString(),()=>game.Adjust(plan),plan==game.Blocking);
                }
                TextAt(CellAt(0,1,346,48),"Tap a numbered receiver before the snap to change their route.",17,Muted);
                Key(CellAt(1,3,425,59),"SET",()=>{field.Signal(5); CloseSheet();},true);
                return;
            }
        }

        void MatchControls()
        {
            var m = game.Match;
            if (m.Conversion)
            {
                Label(AfterTouchdown,"2 PT TRY",17,Accent);
                Label(new Rect(12,54,width-24,PlayPicker.ControlsHeight-10),"Choose a play from the two-yard line",18,Ice);
                return;
            }
            Fill(AfterTouchdown,m.GoTwo ? Ice : Panel);
            FitTitle(AfterTouchdown,m.GoTwo ? "AFTER TD  /  GO FOR 2" : "AFTER TD  /  AUTO XP",17,m.GoTwo ? Navy : Color.white);

            void Control(Call call, string title, Color background, Color ink, string detail = null)
            {
                var r = CallButton(call);
                Rounded(r,background,7);
                if (detail == null) FitTitle(r,title,20,ink);
                else
                {
                    FitTitle(new Rect(r.x,r.y+1,r.width,25),title,19,ink);
                    FitTitle(new Rect(r.x,r.y+25,r.width,21),detail,15,ink);
                }
            }

            Control(Call.Timeout,$"TIMEOUT  ({m.Timeouts})",m.CanTimeout ? Accent : Panel,m.CanTimeout ? Navy : Muted,
                m.Stopped ? "CLOCK STOPPED" : m.CanTimeout ? "STOP CLOCK" : "NONE LEFT");
            Control(Call.Hurry,"HURRY UP",m.Hurry ? Ice : Panel,m.Hurry ? Navy : Color.white,m.Hurry ? "ON" : "OFF");
            Control(Call.Spike,"SPIKE",Panel,Color.white);
            Control(Call.Kneel,"KNEEL",Panel,Color.white);
            Control(Call.Punt,"PUNT",Panel,game.CanPunt ? Color.white : Muted,game.CanPunt ? null : "4TH DOWN ONLY");
            Control(Call.FieldGoal,"FIELD GOAL",Accent,Navy,$"{117-game.Drive.Spot:0} YD  /  {m.KickOdds(game.Drive.Spot):P0}");
        }

        bool ToolPress(Phase shown,Vector2 p)
        {
            if (shown==Phase.Playbook && game.Match!=null && !game.Match.Conversion)
            {
                var m = game.Match;
                if (AfterTouchdown.Contains(p)) m.GoTwo = !m.GoTwo;
                else if (CallButton(Call.Timeout).Contains(p) && m.CanTimeout) ManagementPlay(Interlude.Break);
                else if (CallButton(Call.Hurry).Contains(p)) m.Hurry = !m.Hurry;
                else if (CallButton(Call.Spike).Contains(p)) ManagementPlay(Interlude.Spike);
                else if (CallButton(Call.Kneel).Contains(p)) ManagementPlay(Interlude.Kneel);
                else if (CallButton(Call.Punt).Contains(p) && game.CanPunt) ManagementPlay(Interlude.Punt);
                else if (CallButton(Call.FieldGoal).Contains(p) && game.CanKick) ManagementPlay(Interlude.FieldGoal);
                else return false;
                return true;
            }
            if(shown==Phase.Ready)
            {
                if(ProtectButton.Contains(p)) { OpenSheet(Sheet.Plan); return true; }
                for(int i=0;i<5;i++) if(Button(i).Contains(p)) { routeNumber=i; OpenSheet(Sheet.Routes); return true; }
            }
            if(shown==Phase.Live && PumpButton.Contains(p)) { game.Pump(); return true; }
            return false;
        }

        void StartCamera()
        {
            game.Tracking=true;
            field.Formation();
            transform.position=Field.World(game.QB,QuarterbackEyeHeight);
            ResetView();
            field.Align(game);
        }
    }
}
