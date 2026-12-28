using UnityEngine;

namespace Quarterback
{
    enum Interlude { None, Spike, Kneel, FieldGoal, ExtraPoint, Punt, Kickoff, SecondHalf, Break }

    public sealed partial class DriveController
    {
        Interlude scene;
        float sceneStart, sceneLine;
        Vector3 savedEye;
        Quaternion savedView;
        float savedFov;
        bool opening;
        bool InScene => scene!=Interlude.None;

        void StartScene(Interlude next,float line)
        {
            savedEye=transform.position;
            savedView=transform.rotation;
            savedFov=view.fieldOfView;
            scene=next;
            sceneStart=Time.unscaledTime;
            sceneLine=line;
            field.StagePlayers(next);
            ResetInput();
            RenderScene();
        }

        void RenderScene()
        {
            float t=Time.unscaledTime-sceneStart;
            float duration=field.InterludeFrame(scene,sceneLine,t,game.Match,view);
            if (t>=duration) EndScene();
        }

        void EndScene()
        {
            scene=Interlude.None;
            transform.SetPositionAndRotation(savedEye,savedView);
            view.fieldOfView=savedFov;
            field.ClearStage();
            if(game.State==Phase.Ready)
            {
                field.Align(game);
                field.Formation();
                field.Show(game);
            }
            ResetInput();
        }

        void ResumeBroadcast()
        {
            CloseSheet();
            if(opening) StartScene(Interlude.Kickoff,35);
            else if(feature=="HALFTIME") StartScene(Interlude.SecondHalf,35);
            opening=false;
        }

        void ManagementPlay(Interlude play)
        {
            float spot=game.Drive.Spot;
            int left=game.Match.Timeouts;
            switch(play)
            {
                case Interlude.Break: game.Match.Timeout(); break;
                case Interlude.Punt: game.Punt(); break;
                case Interlude.FieldGoal: game.Kick(); break;
                default: game.ClockPlay(play==Interlude.Spike); break;
            }
            CloseSheet();
            if(play==Interlude.Break ? left>game.Match.Timeouts : game.State!=Phase.Playbook)
                StartScene(play,spot);
        }
    }

    sealed partial class Field
    {
        public void StagePlayers(Interlude play)
        {
            PrepareRoster(false);
            art.gameObject.SetActive(false);
            halo.gameObject.SetActive(false);
            ball.gameObject.SetActive(play!=Interlude.Break);
            bool away=play==Interlude.Kickoff;
            for(int i=0;i<players.Length;i++)
            {
                bool visible=away ? i>=6 && i<=11 : i<=5 ||
                    (play==Interlude.FieldGoal || play==Interlude.ExtraPoint || play==Interlude.Punt) && i<=10;
                players[i].gameObject.SetActive(visible);
                if(visible) Outfit(i,i>=6,!away && (i==5 || i>=6),i==(away ? 6 : 0),false);
            }
        }

        public void ClearStage()
        {
            for(int i=0;i<=12;i++) players[i].gameObject.SetActive(true);
            ball.gameObject.SetActive(false);
            finished=true;
        }

        static void CameraAt(Camera camera,Vector3 eye,Vector3 aim,float width)
        {
            camera.transform.SetPositionAndRotation(eye,Face(aim-eye));
            camera.fieldOfView=Camera.HorizontalToVerticalFieldOfView(width,camera.aspect);
        }

        void ExchangeBall(Vector3 from,Vector3 to,float t)
        {
            ball.position=Vector3.Lerp(from,to,Ease(.12f,.45f,t));
            ball.rotation=Quaternion.Euler(-20,0,t*830);
            for(int s=-1;s<=1;s+=2)
                HandTo(0,s,ball.position+Vector3.right*(s*.09f),Ease(.22f,.44f,t));
        }

        float ClockSnap(bool spike,Vector3 line,float t,Camera camera)
        {
            Vector3 qb=line-Vector3.forward*1.7f;
            CameraAt(camera,qb+new Vector3(3.65f,1.68f,-2.2f),qb+new Vector3(0,.9f,.68f),62);
            Vector3 hand=qb+new Vector3(.15f,1.12f,.36f);
            SampleBody(0,qb,Quaternion.identity,Vector3.zero,t);
            if(spike)
            {
                float wind=Beat(t,.45f,.65f,.68f,.84f);
                float strike=Ease(.67f,.86f,t);
                Tilt(0,37*strike,-24*wind,0);
                hand+=new Vector3(.16f*wind,.75f*wind-.47f*strike,-.46f*wind+.35f*strike);
                ExchangeBall(line+Vector3.up*.16f,hand,t);
                HandTo(0,-1,qb+new Vector3(-.51f,1.06f,.33f),Ease(.45f,.66f,t));
                if(t>.86f)
                {
                    float dt=t-.86f;
                    float bounce=dt-.088f;
                    ball.position=hand+Vector3.forward*(dt*1.9f)+Vector3.up*(bounce<0 ? -6*dt :
                        -.528f+Mathf.Max(0,bounce*(2.6f-5*bounce)));
                    ball.rotation=Quaternion.Euler(950*dt,25,280*dt);
                }
            }
            else
            {
                float down=Ease(.45f,.95f,t);
                Lower(0,down);
                Waist(0).position-=Vector3.up*(.075f*down);
                FootTo(0,1,qb+new Vector3(.17f,.1f,-.44f),down);
                FootTo(0,-1,qb+new Vector3(-.16f,.11f,.34f),down);
                hand+=new Vector3(-.14f,-.57f,-.07f)*down;
                ExchangeBall(line+Vector3.up*.16f,hand,t);
            }
            return 1.42f;
        }

        void SpecialLine(Vector3 line,float t,bool clock)
        {
            for(int i=2;i<=5;i++)
            {
                int lane=i==5 ? 0 : i==2 ? -1 : i==3 ? 1 : -2;
                Vector3 pos=line+Vector3.right*(lane*1.21f);
                SampleBody(i,pos,Quaternion.identity,Vector3.zero,t);
                Lower(i,.64f-.28f*Ease(.12f,.39f,t));
                if(i==5)
                {
                    Tilt(i,32*(1-Ease(.15f,.48f,t)),0,0);
                    HandTo(i,1,line+new Vector3(0,.19f,-.54f*Ease(.12f,.24f,t)),1-Ease(.19f,.35f,t));
                }
                if(clock) continue;
                int d=i+4;
                Vector3 front=pos+Vector3.forward*(1.34f-.47f*Ease(.12f,.43f,t));
                SampleBody(d,front,Quaternion.Euler(0,180,0),Vector3.zero,t,true);
                Lower(d,.43f);
                for(int s=-1;s<=1;s+=2)
                {
                    HandTo(i,s,front+new Vector3(s*.22f,1.14f,-.2f),Ease(.1f,.48f,t));
                    HandTo(d,s,pos+new Vector3(-s*.18f,1.24f,.19f),Ease(.1f,.48f,t));
                }
            }
            if(clock)
                SampleBody(1,line+Vector3.right*2.42f,Quaternion.identity,Vector3.zero,t);
            else
            {
                Vector3 edge=line+Vector3.right*2.48f;
                SampleBody(10,edge+Vector3.back*(3*Ease(.25f,1.13f,t)),Quaternion.Euler(0,180,0),Vector3.back*4,t,true);
            }
        }

        float KickScene(Interlude play,Vector3 line,float t,Match match,Camera camera)
        {
            bool kickoff=play==Interlude.Kickoff || play==Interlude.SecondHalf;
            int kickerSlot=play==Interlude.Kickoff ? 6 : 0;
            bool punt=play==Interlude.Punt;
            bool place=!kickoff && !punt;
            bool good=play!=Interlude.FieldGoal || !match.Missed;
            Vector3 tee=line-Vector3.forward*(kickoff ? 0 : punt ? Mathf.Min(12,line.z+6) : 7);
            if(!kickoff) SpecialLine(line,t,false);
            if(place)
            {
                var holder=tee+Vector3.right*.65f;
                SampleBody(1,holder,Quaternion.Euler(0,-65,0),Vector3.zero,t);
                Lower(1,1);
                FootTo(1,1,holder+Vector3.right*.55f,1);
                Vector3 snap=Vector3.Lerp(line+Vector3.up*.18f,tee+Vector3.up*.94f,Ease(.12f,.46f,t));
                ball.position=Vector3.Lerp(snap,tee+Vector3.up*.18f,Ease(.46f,.77f,t));
                for(int s=-1;s<=1;s+=2)
                    HandTo(1,s,ball.position+new Vector3(0,.13f,s*.07f),Beat(t,.21f,.44f,.86f,1.12f));
            }
            else if(kickoff)
            {
                ball.position=tee+Vector3.up*.18f;
                for(int i=1;i<=5;i++)
                {
                    float run=Mathf.Max(0,t-.38f);
                    Vector3 pos=tee+new Vector3((i%2==0 ? 1 : -1)*((i+1)/2)*3.7f,0,-4+run*6);
                    SampleBody(kickerSlot+i,pos,Quaternion.identity,Vector3.forward*(run>0 ? 6 : 0),t);
                }
            }
            else
            {
                SampleBody(1,line+Vector3.right*5+Vector3.forward*(6*t),Quaternion.identity,Vector3.forward*6,t);
            }
            float step=Ease(punt ? .49f : .16f,1.07f,t);
            Vector3 plant=tee+new Vector3(-.16f,0,-.33f);
            Vector3 approach=punt ? Vector3.back*1.2f : new Vector3(-1.21f,0,kickoff ? -4.85f : -3.3f);
            Vector3 kicker=plant+approach*(1-step)+Vector3.forward*(.76f*Ease(1.18f,1.74f,t));
            SampleBody(kickerSlot,kicker,Quaternion.identity,-approach*Beat(t,.17f,.45f,.81f,1.04f),t);
            if(punt)
            {
                Vector3 drop=kicker+new Vector3(.16f,1.16f-.61f*Ease(.82f,1.06f,t),.48f);
                ExchangeBall(line+Vector3.up*.18f,drop,t);
            }
            float swing=Beat(t,.78f,.96f,.98f,1.07f);
            float follow=Beat(t,1.07f,1.24f,1.27f,1.67f);
            float kick=Beat(t,.67f,.91f,1.31f,1.69f);
            Tilt(kickerSlot,-12*follow,15*swing,11*kick);
            FootTo(kickerSlot,-1,plant+new Vector3(-.13f,.12f,.18f),kick);
            FootTo(kickerSlot,1,kicker+new Vector3(.16f,(punt ? .48f : .13f)+.4f*swing+.76f*follow,
                .35f-.98f*swing+.56f*follow),kick);
            HandTo(kickerSlot,-1,kicker+new Vector3(-.91f,1.41f,.12f),kick);
            if(!punt) ball.rotation=Quaternion.Euler(kickoff ? 90 : 90*Ease(.4f,.8f,t),0,0);
            float flight=Mathf.Clamp01((t-1.07f)/1.57f);
            if(t>=1.07f)
            {
                Vector3 from=tee+new Vector3(0,punt ? .54f : .18f,punt ? .15f : 0);
                Vector3 end=place ? new Vector3(good ? .48f : 5.54f,5.54f,111) :
                    new Vector3(0,.14f,kickoff ? 104 : match.PuntEnd);
                ball.position=Vector3.Lerp(from,end,flight)+Vector3.up*((place ? 30 : 46)*flight*(1-flight));
                ball.rotation=Quaternion.Euler(90+1520*flight,0,12);
                float celebrate=Ease(.81f,1,flight);
                if(place)
                {
                    if(good)
                    {
                        Raise(0,1,celebrate);
                        Raise(1,-1,celebrate);
                    }
                    else
                    {
                        Tilt(0,31*celebrate,0,0);
                        HandTo(0,1,Helmet(0).position+Vector3.right*.16f,celebrate);
                    }
                    for(int i=2;i<=5;i++) Raise(good ? i : i+4,-1,celebrate);
                }
            }
            Vector3 eye=tee+new Vector3(3.9f,2.13f,-6.2f);
            float track=Ease(0,.35f,flight);
            Vector3 aim=Vector3.Lerp(tee+Vector3.up*.97f,ball.position,track);
            if(!place) eye+=Vector3.forward*(flight*flight*(ball.position.z-tee.z)*.63f);
            if(place && t>2.72f)
            {
                // Cut back to the unit once the ball has crossed the uprights.
                CameraAt(camera,tee+new Vector3(-4,1.75f,3.6f),tee+Vector3.up*.94f,53);
            }
            else CameraAt(camera,eye,aim,Mathf.Lerp(73,place ? 27 : 44,track));
            return place ? 3.36f : 2.86f;
        }

        public float InterludeFrame(Interlude play,float spot,float t,Match match,Camera camera)
        {
            Vector3 line=Vector3.forward*spot;
            if(play==Interlude.Break)
            {
                for(int i=0;i<=5;i++)
                {
                    Vector3 path=new Vector3(5.5f,0,(2.5f-i)*.8f);
                    Vector3 start=line+new Vector3(16-i%2*2,0,i*1.75f-4);
                    SampleBody(i,start+path*t,Face(path),path,t);
                }
                CameraAt(camera,line+new Vector3(26,3,-9),line+new Vector3(16+5*t,1,0),77);
                return 1.46f;
            }
            if(play==Interlude.Spike || play==Interlude.Kneel)
            {
                SpecialLine(line,t,true);
                return ClockSnap(play==Interlude.Spike,line,t,camera);
            }
            return KickScene(play,line,t,match,camera);
        }
    }
}
