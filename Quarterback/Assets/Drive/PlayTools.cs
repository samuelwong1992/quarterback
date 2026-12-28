using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        enum Sheet { Closed, Routes, Plan, Broadcast, Settings, Credits, Scout, Press, Museum, Offers }
        Sheet sheet;
        int routeNumber;
        Rect ToolsButton => new Rect(318,4,120,44);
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
            var m=game.Match;
            TitleBar("GAME MANAGEMENT",CloseSheet);
            TextAt(CellAt(0,1,63,44),MatchScore()+"    /    "+Situation(),20,Ice);
            if(m.Conversion)
            {
                TextAt(CellAt(0,1,200,60),"Two-point try. One play from the two.",20,Accent);
                return;
            }
            Key(CellAt(0,2,133,60),$"Timeout  •  {m.Timeouts} left"+(m.Stopped ? "   (stopped)" : ""),()=>ManagementPlay(Interlude.Break));
            Key(CellAt(1,2,133,60),m.Hurry ? "HURRY UP" : "Normal tempo",()=>m.Hurry=!m.Hurry,m.Hurry);
            Key(CellAt(0,2,218,60),"SPIKE",()=>ManagementPlay(Interlude.Spike));
            Key(CellAt(1,2,218,60),"KNEEL",()=>ManagementPlay(Interlude.Kneel));
            Key(CellAt(0,1,303,54),m.GoTwo ? "After TD   /   Play for two" : "After TD   /   Automatic extra point",()=>m.GoTwo=!m.GoTwo,m.GoTwo);
            if(game.Drive.Down==4)
            {
                Key(CellAt(0,2,393,65),"PUNT",()=>ManagementPlay(Interlude.Punt));
                if(game.CanKick) Key(CellAt(1,2,393,65),$"KICK   {117-game.Drive.Spot:0} yd   {m.KickOdds(game.Drive.Spot):P0}",()=>ManagementPlay(Interlude.FieldGoal),true);
            }
            else TextAt(CellAt(0,1,392,50),"Punts and field goals become available on fourth down.",16,Muted);
        }

        bool ToolPress(Phase shown,Vector2 p)
        {
            if(shown==Phase.Playbook)
            {
                if(game.Match!=null && ToolsButton.Contains(p))
                {
                    OpenSheet(Sheet.Plan); return true;
                }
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
