using UnityEngine;

namespace Quarterback
{
    public sealed partial class DriveController
    {
        AudioSource stands,effects;
        AudioClip cheer,whistle;
        int sky,lighting,kit;
        bool audioOn,haptic,voice,alert;
        double previousClock;
        string feature,waiting;
        Phase prior;
        float celebration;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void StadiumCall(string line);
#endif
        void Say(string line)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if(audioOn && voice) StadiumCall(line);
#endif
        }

        void SetupStadium()
        {
            stands=gameObject.AddComponent<AudioSource>();
            effects=gameObject.AddComponent<AudioSource>();
            stands.clip=Resources.Load<AudioClip>("Stadium");
            cheer=Resources.Load<AudioClip>("Cheer");
            whistle=Resources.Load<AudioClip>("Whistle");
            stands.loop=true;
            if(!FindAnyObjectByType<AudioListener>()) gameObject.AddComponent<AudioListener>();
            sky=PlayerPrefs.GetInt("Weather");
            lighting=PlayerPrefs.GetInt("Lighting");
            kit=PlayerPrefs.GetInt("Gear");
            audioOn=PlayerPrefs.GetInt("Crowd",1)==1;
            haptic=PlayerPrefs.GetInt("Vibrate",1)==1;
            voice=PlayerPrefs.GetInt("Voice",1)==1;
        }

        void GearHud()
        {
            TitleBar("SETTINGS",()=>{
                PlayerPrefs.SetInt("Eleven",game.Eleven ? 1 : 0);
                PlayerPrefs.SetInt("Weather",sky);
                PlayerPrefs.SetInt("Lighting",lighting);
                PlayerPrefs.SetInt("Gear",kit);
                PlayerPrefs.SetInt("Crowd",audioOn ? 1 : 0);
                PlayerPrefs.SetInt("Vibrate",haptic ? 1 : 0);
                PlayerPrefs.SetInt("Voice",voice ? 1 : 0);
                PlayerPrefs.Save();
                CloseSheet();
            });
            Key(CellAt(0,2,68,56),game.Eleven ? "Format   /   11 v 11" : "Format   /   7 v 7",()=>game.Eleven=!game.Eleven,true);
            Key(CellAt(1,2,68,56),"Credits",()=>OpenSheet(Sheet.Credits));
            TextAt(CellAt(0,1,134,44),"GAME DAY",19,Ice);
            string[] times={"Automatic","Day","Night"}, styles={"Team sleeves","White gloves","Blackout","Bare hands"};
            Key(CellAt(0,2,184,64),"Weather   /   "+(sky==0 ? "Automatic" : ((Weather)(sky-1)).ToString()),()=>sky=(sky+1)%6);
            Key(CellAt(1,2,184,64),"Time   /   "+times[lighting],()=>lighting=(lighting+1)%3);
            Key(CellAt(0,1,260,64),"QB gear   /   "+styles[kit],()=>kit=(kit+1)%4);
            Key(CellAt(0,3,336,64),audioOn ? "Sound on" : "Sound off",()=>audioOn=!audioOn,audioOn);
            Key(CellAt(1,3,336,64),haptic ? "Haptics on" : "Haptics off",()=>haptic=!haptic,haptic);
            Key(CellAt(2,3,336,64),voice ? "Announcer on" : "Announcer off",()=>voice=!voice,voice);
            TextAt(CellAt(0,1,424,52),"Weather applies to full games. Voice and vibration require an iPhone.",17,Muted);
        }

        void Kickoff()
        {
            Match m=game.Match;
            var rng=new System.Random(m.Career==null ? System.Environment.TickCount : m.Season*113+m.Week*31+homeIndex);
            string host=m.Career?.Road==true ? m.Away.Code : m.Home.Code;
            bool dome=(" ATL DAL DET HOU IND LV LAR LAC MIN NO ARI ").Contains(" "+host+" ");
            m.Conditions=sky>0 ? (Weather)(sky-1) : dome ? Weather.Dome :
                rng.Next(10)<6 ? Weather.Clear : rng.Next(3)==0 && (m.Week==0 || m.Week>11) ? Weather.Snow :
                rng.Next(2)==0 ? Weather.Rain : Weather.Wind;
            m.Night=lighting==2 || lighting==0 && rng.Next(3)==0;
            m.Wind=m.Conditions==Weather.Wind ? rng.Next(2)*2-1 : 0;
            m.Stopped=true;
            previousClock=m.Remaining;
            opening=true;
            feature=m.Career==null ? "KICKOFF" : League.Round(m.Week);
            waiting=null;
            celebration=0;
            Say(m.Home.Name+" against "+m.Away.Name);
            OpenSheet(Sheet.Broadcast);
        }

        void TickBroadcast()
        {
            var m=game.Match;
            if(m==null || m.Finalized) return;
            if(waiting!="HALFTIME" || m.Watching) game.TickMatch(Time.unscaledDeltaTime,true);
            if(m.Finalized) { CloseSheet(); return; }
            if(m.Overtime>0) return;
            bool Crossed(int t)=>previousClock>t && m.Remaining<=t;
            if(Crossed(300)) waiting="HALFTIME";
            else if(Crossed(420) || Crossed(120)) waiting="TWO-MINUTE WARNING";
            else if(Crossed(450) || Crossed(150)) waiting="QUARTER BREAK";
            previousClock=m.Remaining;
            if(waiting==null || m.Watching || m.Conversion || OnField && game.State!=Phase.Ready) return;
            feature=waiting;
            waiting=null;
            m.Stopped=true;
            if(feature=="HALFTIME") { game.SecondHalf(); }
            Say(feature);
            OpenSheet(Sheet.Broadcast);
            if(feature!="TWO-MINUTE WARNING") StartScene(Interlude.Break,game.Drive.Spot);
        }

        void Broadcast()
        {
            var m=game.Match;
            Fill(new Rect(0,0,width,H),Navy);
            TextAt(CellAt(0,1,48,54),feature,26,Accent);
            TextAt(CellAt(0,1,118,55),m.Home.Name+"    vs    "+m.Away.Name,23,Ice);
            TextAt(CellAt(0,1,182,60),MatchScore(),30,Color.white);
            string wind=m.Wind==0 ? "" : m.Wind>0 ? "  →" : "  ←";
            TextAt(CellAt(0,1,248,43),$"{m.Conditions}{wind}    /    {(m.Night ? "Night" : "Day")}    /    {m.Period}",19,Ice);
            TextAt(CellAt(0,1,307,52),m.Started ?
                $"{m.Completions}/{m.Attempts}    {m.Yards:0} yards    {m.Touchdowns} TD    {m.Picks} INT    {m.Sacks} sacks" :
                $"Protection {m.Home.Protection}     /     Rush {m.Away.Rush}     /     Favors Cover {m.Preferred}",19,Muted);
            Key(CellAt(1,3,410,66),m.Started ? "RESUME" : "TAKE THE FIELD",ResumeBroadcast,true);
        }

        void LateUpdate()
        {
            var m=game.Match;
            bool active=!InScene && sheet==Sheet.Closed && OnField;
            field.Hands(view,game,kit,active);
            Shader.SetGlobalFloat("_NightGame",m?.Night==true ? 1 : 0);
            Shader.SetGlobalFloat("_Cloud",m?.Conditions==Weather.Rain || m?.Conditions==Weather.Snow ? 1 : 0);
            Shader.SetGlobalFloat("_Roof",m?.Conditions==Weather.Dome ? 1 : 0);
            if(audioOn && (active || m!=null))
            {
                stands.volume=active ? (m?.Career?.Road==true || game.Drive.Down==4 ? .82f : .52f) : .34f;
                if(!stands.isPlaying) stands.Play();
            }
            else if(stands.isPlaying) stands.Stop();
            if(game.State==Phase.Ready && prior!=Phase.Ready) { alert=false; Say("Set. Hut!"); }
            if(active && game.State==Phase.Live && !alert && game.Throw.Limit-game.Time<.6)
            {
                alert=true;
#if UNITY_IOS && !UNITY_EDITOR
                if(haptic) Handheld.Vibrate();
#endif
            }
            if((prior==Phase.Live || prior==Phase.Run || prior==Phase.Flight) && !OnField)
            {
                bool td=game.PlayOutcome==Outcome.Touchdown;
                if(td) celebration=Time.unscaledTime+2;
                if(audioOn) effects.PlayOneShot(td ? cheer : whistle,.8f);
                Say(td ? "Touchdown!" : game.Drive.Last.ToString());
            }
            prior=game.State;
        }

        void Atmosphere()
        {
            var weather=game.Match?.Conditions;
            bool snow=weather==Weather.Snow;
            bool party=celebration>Time.unscaledTime && (game.State==Phase.Resolution || game.State==Phase.Result);
            if(!party && (!OnField || !snow && weather!=Weather.Rain)) return;
            float t=Time.unscaledTime;
            for(int i=0;i<70;i++)
            {
                float x=Mathf.Repeat(i*193.7f+t*(snow ? 32 : 101),width);
                float y=Mathf.Repeat(i*73+t*(snow ? 82 : party ? 300 : 710)*(1+i%7*.07f),H);
                if(party || snow) Fill(new Rect(x,y,party ? 6 : 3,party ? 4 : 3),party ? colors[i%5] : Color.white);
                else Segment(new Vector2(x,y),new Vector2(x+2,y+11),new Color(.72f,.9f,1,.44f),1);
            }
        }
    }
}
