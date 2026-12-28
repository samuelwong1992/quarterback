using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        void LineContact(Game g,float time)
        {
            int doubleLane=g.Blocking==Protection.DoubleLeft ? 0 :
                g.Blocking==Protection.DoubleRight ? 4 : -1;
            if(doubleLane>=0)
            {
                int dir=doubleLane==0 ? -1 : 1;
                int helper=RushSlot(doubleLane-dir)-4;
                var end=players[RushSlot(doubleLane)];
                var guard=players[helper];
                float assist=Beat(time,.09f,.45f,.87f,1.34f);
                guard.position+=Vector3.right*(dir*.72f*assist);
                guard.rotation=Quaternion.Slerp(guard.rotation,Face(end.position-guard.position),assist);
                end.position-=Vector3.right*(dir*.32f*assist);
                for(int s=-1;s<=1;s+=2)
                    HandTo(helper,s,end.position+new Vector3(-dir*.21f,1.29f,s*.17f-.24f),assist);
            }

            for(int lane=0;lane<5;lane++)
            {
                int d=RushSlot(lane),o=d==12 ? 5 : d-4;
                float free=g.Rush.EscapeTime(lane);
                float recovery=Beat(time-free,-.12f,.14f,.28f,.6f);
                int outside=lane<2 ? -1 : 1;
                if(recovery>0)
                {
                    Tilt(o,24*recovery,0,-outside*19*recovery);
                    HandTo(o,outside,players[d].position+Vector3.up*1.3f,recovery);
                }
                // A sustained win leaves time for the rusher to get back
                // to his feet before the simulated escape.
                if(free>4.6f && lane==g.Rush.StrongestBlock)
                {
                    float fall=Beat(time,1.16f,1.71f,2.15f,2.98f);
                    var hip=Waist(d);
                    hip.position+=(Vector3.forward*.65f-Vector3.up*.56f)*fall;
                    hip.rotation=Quaternion.AngleAxis(-82*fall,players[d].right)*hip.rotation;
                    Tilt(o,26*Beat(time,.97f,1.32f,1.49f,1.91f),0,0);
                }
            }
        }

        void LateRush(Game g)
        {
            float spare=(float)(g.Throw.Limit-g.Throw.Release);
            if(spare<0 || spare>.46f) return;
            float t=(float)(g.Time-g.Throw.Release);
            int d=RushSlot(g.Rush?.FirstLane ?? 2);
            var root=players[d];
            float rush=Ease(0,.28f,t);
            int side=root.position.x<0 ? -1 : 1;
            Vector3 qb=World(g.QB);
            root.position=Vector3.Lerp(root.position,qb+new Vector3(side*.78f,0,.78f),rush);
            float swipe=Beat(t,0,.15f,.21f,.46f);
            Tilt(d,27*swipe,side*21*swipe,0);
            HandTo(d,side,qb+Vector3.up*1.98f,swipe);
        }
    }
}
