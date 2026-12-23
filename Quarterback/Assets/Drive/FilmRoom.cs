using UnityEngine;
using System.IO;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Quarterback
{
    sealed partial class Field
    {
        public void ShowFilm(Film film,float t,int eye)
        {
            players[21].gameObject.SetActive(eye==22);
            Replay(film.Clip,t,eye);
            for(int p=1;p<=21;p++)
            {
                if(p==eye) { players[ReplaySlot(p)].gameObject.SetActive(true); continue; }
                players[ReplaySlot(p)].gameObject.SetActive(film.Eleven || p<=5 || p==8 || p==13 || p>=16);
            }
            if(t<film.Clip.release) return;
            var point=film.BallAt(t,out float h);
            ball.position=World(point,h);
            ball.gameObject.SetActive(t>=film.Clip.release && (t<film.Clip.caught || eye!=film.Clip.target));
        }
        public void FinishFilm()
        {
            foreach(var p in players) p.gameObject.SetActive(true);
            ReplayActive(false);
        }
    }

    public sealed partial class DriveController
    {
        Film tape, film;
        bool archive,filmPlaying,trace=true;
        float cursor,rate;
        int angle, filmFinger=-1;
        string filmStatus;
        string[] titles;
        static string FileAt(int i)=>Path.Combine(Application.persistentDataPath,$"qb-film-{i}.json");
        static readonly string[] Angles={"QB","OVERHEAD","RECEIVER","DEFENDER","SIDELINE"};
        void BeginTape()
        {
            tape=new Film();
            game.Capture=tape.Sample;
        }
        void Watch(Film item)
        {
            if(item?.Ready!=true) return;
            archive=sheet==Sheet.Clips;
            film=item;
            cursor=0; rate=1; angle=1; filmPlaying=true;
            filmStatus="";
            field.SetUniforms(item.Clip.Offense,item.Clip.Defense,item.Clip.offenseAway);
            field.ReplayActive(true);
            OpenSheet(Sheet.Film);
        }
        void EndFilm()
        {
            filmFinger=-1;
            field.FinishFilm();
            field.SetUniforms(game.Match);
            film=null;
            ResetView();
            OpenSheet(archive ? Sheet.Clips : Sheet.Closed);
        }
        void SaveFilm()
        {
            try
            {
                int next=PlayerPrefs.GetInt("filmNext",0)%8;
                File.WriteAllText(FileAt(next),JsonUtility.ToJson(film));
                PlayerPrefs.SetString("film"+next,film.Label);
                PlayerPrefs.SetInt("filmNext",next+1);
                PlayerPrefs.Save();
                filmStatus="SAVED";
                titles=null;
            }
            catch(System.Exception e) { filmStatus="SAVE FAILED"; Debug.LogWarning(e.Message); }
        }
        void LibraryHud()
        {
            TitleBar("FILM ROOM",CloseSheet);
            titles ??= Enumerable.Range(0,8).Select(i=>PlayerPrefs.GetString("film"+i,"")).ToArray();
            for(int i=0;i<8;i++)
            {
                int id=(PlayerPrefs.GetInt("filmNext",0)+7-i)%8;
                var r=CellAt(i%2,2,92+i/2*88,78);
                if(titles[id]=="") Box(r,"Empty",16,Panel,Muted);
                else Key(r,titles[id],()=>{
                    try { Watch(JsonUtility.FromJson<Film>(File.ReadAllText(FileAt(id)))); }
                    catch(System.Exception e) { Debug.LogWarning(e.Message); titles[id]=""; }
                });
            }
            TextAt(CellAt(0,1,461,45),"Save plays from Replay. The newest eight stay on this device.",16,Muted);
        }
        bool FilmScrub(Vector2 p,bool down,int id,bool up)
        {
            if(down && Timeline.Contains(p)) filmFinger=id;
            if(filmFinger!=id) return false;
            cursor=Mathf.InverseLerp(Timeline.x,Timeline.xMax,p.x)*film.Clip.Duration;
            filmPlaying=false;
            if(up) filmFinger=-1;
            return true;
        }
        void FilmUpdate()
        {
            var c=film.Clip;
            if(filmPlaying) cursor=Mathf.Min(c.Duration,cursor+Time.unscaledDeltaTime*rate);
            if(cursor>=c.Duration) filmPlaying=false;
            int eye=angle==2 ? c.target : angle==3 ? 18 : angle==0 ? 0 : 22;
            field.ShowFilm(film,cursor,eye);
            Vector3 qb=Field.World(c.At(0,cursor),QuarterbackEyeHeight);
            Vector3 target=Field.World(c.At(c.target,cursor),1.5f);
            Vector3 focus=Field.World(film.BallAt(cursor,out float h),h);
            if(cursor<c.release) focus=target;
            Vector3 here=Field.World(c.At(eye==22 ? 0 : eye,cursor),QuarterbackEyeHeight);
            if(angle==1) here=new Vector3(0,48,Mathf.Max(film.Line+7,focus.z-4));
            if(angle==4) here=new Vector3(-32,12,focus.z-7);
            transform.position=here;
            Vector3 toward=angle==1 ? Vector3.down : (eye==c.target && cursor<c.caught ? qb : focus)-here;
            if(toward.sqrMagnitude>.08f)
                transform.rotation=Quaternion.LookRotation(toward,angle==1 ? Vector3.forward : Vector3.up);
        }
        void FilmHud()
        {
            for(int i=0;i<5;i++)
            {
                int choice=i;
                Key(CellAt(i,5,9,44),Angles[i],()=>angle=choice,angle==i);
            }
            var c=film.Clip;
            if(trace)
            for(int p=1;p<=5;p++)
            {
                Vector2 Screen(float t)
                {
                    var q=view.WorldToScreenPoint(Field.World(c.At(p,t),.2f));
                    return q.z>0 ? GuiPoint(q) : new Vector2(-1000,-1000);
                }
                Vector2 prev=Screen(0);
                for(float t=.1f;t<c.Duration;t+=.1f)
                {
                    var point=Screen(t);
                    if((prev-point).magnitude<160) Segment(prev,point,colors[p-1],2);
                    prev=point;
                }
            }
            Box(new Rect(Edge,58,Span,32),film.Label,16,Navy,Color.white);
            Fill(Timeline,Navy);
            Fill(new Rect(Timeline.x,Timeline.y+41,Timeline.width*cursor/c.Duration,5),Accent);
            Label(Timeline,$"{cursor:0.00} / {c.Duration:0.00} s   •   Drag to seek",15,Ice);
            Key(CellAt(0,5,470,56),filmPlaying ? "PAUSE" : "PLAY",()=>{ if(cursor>=c.Duration) cursor=0; filmPlaying=!filmPlaying; });
            Key(CellAt(1,5,470,56),rate+"x",()=>rate=rate==1 ? .5f : rate==.5f ? .25f : 1);
            Key(CellAt(2,5,470,56),"PATHS",()=>trace=!trace,trace);
            if(!archive) Key(CellAt(3,5,470,56),filmStatus=="" ? "SAVE" : filmStatus,()=>{if(filmStatus!="SAVED") SaveFilm();});
            Key(CellAt(4,5,470,56),"BACK",EndFilm,true);
        }
    }
}
