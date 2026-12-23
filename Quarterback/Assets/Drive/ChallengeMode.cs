using System;
using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        public void ChallengeBall(Vector3 point,bool visible)
        {
            ball.gameObject.SetActive(visible);
            ball.position=point;
        }
    }

    public sealed partial class DriveController
    {
        bool challengeMode;
        int pick;
        string grade;
        float chosenAt,arrivalTime;
        Rect TryButton=>new Rect(Mid-99,124,198,48);
        void BeginDecision(ReplayClip item)
        {
            clip=item;
            perspectives=clip.Perspectives();
            viewer=0;
            playing=false;
            speed=1;
            elapsed=0;
            pick=0;
            grade=null;
            challengeMode=true;
            field.SetUniforms(clip.Offense,clip.Defense,clip.offenseAway);
            field.ReplayActive(true);
            ResetView();
        }

        void GradeDecision(int player)
        {
            pick=player;
            chosenAt=elapsed;
            int points=Challenge.Grade(clip,player,elapsed,out string result);
            grade=result+"   /   "+points+" pts";
            arrivalTime=chosenAt;
            if(player>0)
            {
                float duration=.1f;
                for(int i=0;i<12;i++)
                    duration=Mathf.Max(.1f,(clip.At(player,elapsed+duration)-clip.At(0,elapsed)).Length()/25);
                arrivalTime=Mathf.Min(clip.Duration,chosenAt+duration);
            }
        }

        void DecisionInput(Vector2 p)
        {
            if(HomeButton.Contains(p))
            {
                challengeMode=playing=false; clip=null;
                field.ReplayActive(false);
                field.SetUniforms(null);
                ResetView();
                return;
            }
            if(grade==null)
            {
                if(!playing && TryButton.Contains(p)) playing=true;
                else if(playing)
                    for(int i=1;i<=5;i++) if(CellAt(i-1,5,443,80).Contains(p)) GradeDecision(perspectives[i].player);
                return;
            }
            if(playing || !TryButton.Contains(p)) return;
            challengeMode=false;
            elapsed=0;
            ResetView();
        }

        void DecisionBall()
        {
            if(grade==null && elapsed>=Mathf.Min(clip.Duration,clip.release+.75f)) GradeDecision(0);
            if(grade!=null && elapsed>=arrivalTime) { elapsed=arrivalTime; playing=false; }
            if(pick==0) { field.ChallengeBall(Vector3.zero,false); return; }
            float u=Mathf.InverseLerp(chosenAt,arrivalTime,elapsed);
            Vector3 start=Field.World(clip.At(0,chosenAt),2);
            Vector3 end=Field.World(clip.At(pick,arrivalTime),1.45f);
            field.ChallengeBall(Vector3.Lerp(start,end,u)+Vector3.up*(12*u*(1-u)*Mathf.Min(1,arrivalTime-chosenAt)),true);
        }

        void DecisionHud()
        {
            Box(HomeButton,"EXIT",16,Navy,Color.white);
            Box(new Rect(Mid-190,6,380,42),"MAKE THE READ",20,Navy,Ice);
            if(!motion) DrawDecisionStick();
            if(grade!=null && !playing)
            {
                Box(new Rect(Mid-290,60,580,52),grade,20,Navy,Accent);
                Box(TryButton,"SEE ORIGINAL",17,Accent,Navy);
                int index=Array.FindIndex(perspectives,v=>v.player==clip.target);
                Box(new Rect(Mid-315,380,630,55),$"Original   #{index} at {clip.release:0.00}s     /     You   "+(pick==0 ? "no throw" : $"#{Array.FindIndex(perspectives,v=>v.player==pick)} at {chosenAt:0.00}s"),19,Navy,Color.white);
                return;
            }
            if(!playing) Box(TryButton,"SNAP",20,Accent,Navy);
            for(int i=1;i<=5;i++)
            {
                var v=perspectives[i];
                Box(CellAt(i-1,5,443,80),$"#{i}   {v.label}",18,Navy,colors[i-1]);
                Vector3 pos=view.WorldToScreenPoint(Field.World(clip.At(v.player,elapsed),2.5f));
                Vector2 pt=GuiPoint(pos);
                if(pos.z>0) Box(new Rect(pt.x-17,pt.y-17,34,34),i.ToString(),19,colors[i-1],Navy);
            }
        }
    }
}
