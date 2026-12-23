using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        enum Sheet { Closed, Routes, Plan, Broadcast, Film, Clips, Scout, Press, Museum, Offers, Gear }
        Sheet sheet;
        int routeNumber;
        Rect ToolsButton => new Rect(318,4,120,44);
        Rect ProtectButton => new Rect(width-166,163,156,46);
        Rect PumpButton => new Rect(Mid-60,355,120,56);
        Rect ReviewButton => new Rect(12,460,160,54);
        Rect Extra(int i) => CellAt(i,2,478,50);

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
            if (sheet==Sheet.Film) { FilmHud(); return; }
            if (sheet==Sheet.Broadcast) { Broadcast(); return; }
            Fill(new Rect(0,0,width,H),Navy);
            if (sheet==Sheet.Clips) { LibraryHud(); return; }
            if (sheet==Sheet.Gear) { GearHud(); return; }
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
                Key(CellAt(1,3,425,59),"SET",CloseSheet,true);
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
            Key(CellAt(0,2,133,60),$"Timeout  •  {m.Timeouts} left"+(m.Stopped ? "   (stopped)" : ""),()=>{m.Timeout(); CloseSheet();});
            Key(CellAt(1,2,133,60),m.Hurry ? "HURRY UP" : "Normal tempo",()=>m.Hurry=!m.Hurry,m.Hurry);
            Key(CellAt(0,2,218,60),"SPIKE",()=>{tape=null; game.ClockPlay(true); CloseSheet();});
            Key(CellAt(1,2,218,60),"KNEEL",()=>{tape=null; game.ClockPlay(false); CloseSheet();});
            Key(CellAt(0,1,303,54),m.GoTwo ? "After TD   /   Play for two" : "After TD   /   Automatic extra point",()=>m.GoTwo=!m.GoTwo,m.GoTwo);
            if(game.Drive.Down==4)
            {
                Key(CellAt(0,2,393,65),"PUNT",()=>{tape=null; game.Punt(); CloseSheet();});
                if(game.CanKick) Key(CellAt(1,2,393,65),$"KICK   {117-game.Drive.Spot:0} yd   {m.KickOdds(game.Drive.Spot):P0}",()=>{tape=null; game.Kick(); CloseSheet();},true);
            }
            else TextAt(CellAt(0,1,392,50),"Punts and field goals become available on fourth down.",16,Muted);
        }

        bool ToolPress(Phase shown,Vector2 p)
        {
            if(shown==Phase.Menu && !showingCredits)
            {
                if(Extra(0).Contains(p)) { OpenSheet(Sheet.Clips); return true; }
                if(Extra(1).Contains(p)) { OpenSheet(Sheet.Gear); return true; }
            }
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
            if(shown==Phase.Resolution || shown==Phase.Result)
            {
                if(ReviewButton.Contains(p) && tape?.Clip.times!=null) { Watch(tape); return true; }
            }
            return false;
        }

        void StartCamera()
        {
            game.Tracking=true;
            BeginTape();
            transform.position=Field.World(game.QB,QuarterbackEyeHeight);
            ResetView();
            field.Align(game);
        }
    }
}
