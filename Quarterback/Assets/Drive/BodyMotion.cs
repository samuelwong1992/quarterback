using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        // Apply overlays after sampling a fresh base pose. All targets are world-space.
        sealed partial class SummitMotion
        {
            public Transform Waist => hips;
            public Transform Torso => spine;
            public Transform Helmet => head;
            public Vector3 Palm(bool rightHand) => (rightHand ? palmR : palmL).position;
            public void Step(bool rightFoot,Vector3 goal,float weight) =>
                (rightFoot ? right : left).Place(goal,weight);
        }

        Transform Waist(int i) => roster[i]?.Waist ?? rigs[i].hips;
        Transform Torso(int i) => roster[i]?.Torso ?? rigs[i].chest;
        Transform Helmet(int i) => roster[i]?.Helmet ?? rigs[i].helmet;
        Vector3 Palm(int i,int side) => roster[i]?.Palm(side>0) ??
            rigs[i].forearm[side>0 ? 1 : 0].TransformPoint(Vector3.down*.354f);

        void HandTo(int i,int side,Vector3 point,float weight)
        {
            if(weight<=0) return;
            if(roster[i]!=null) roster[i].Punch(side>0,point,weight);
            else
            {
                var r=rigs[i];
                int k=side>0 ? 1 : 0;
                Reach(r.arm[k],r.forearm[k],r.chest.InverseTransformPoint(point),side,weight);
            }
        }

        void FootTo(int i,int side,Vector3 point,float weight)
        {
            if(weight<=0) return;
            if(roster[i]!=null) roster[i].Step(side>0,point,weight);
            else
            {
                int k=side>0 ? 1 : 0;
                var r=rigs[i];
                Vector3 ankle=r.calf[k].TransformPoint(Vector3.down*.41f);
                Plant(r,k,players[i].InverseTransformPoint(Vector3.Lerp(ankle,point,weight)),side);
            }
        }

        void Tilt(int i,float pitch,float yaw,float roll)
        {
            var root=players[i];
            var torso=Torso(i);
            torso.rotation=root.rotation*Quaternion.Euler(pitch,yaw,roll)*Quaternion.Inverse(root.rotation)*torso.rotation;
        }

        void Watch(int i,Vector3 point,float weight)
        {
            if(roster[i]!=null) roster[i].TrackBall(point,weight);
            else
            {
                var head=Helmet(i);
                float angle=Vector3.SignedAngle(players[i].forward,point-head.position,Vector3.up);
                head.rotation=Quaternion.AngleAxis(Mathf.Clamp(angle,-68,68)*weight,Vector3.up)*head.rotation;
            }
        }

        void SampleBody(int i,Vector3 position,Quaternion facing,Vector3 velocity,float t,bool defense=false)
        {
            players[i].SetPositionAndRotation(position,facing);
            var actor=roster[i];
            if(actor!=null)
            {
                actor.Seek(velocity,t*2.2f+i*.21f,t,0);
                actor.FinishPose();
            }
            else PosePlayer(i,t*13.8f+i,velocity,0,defense,false,0,Vector3.zero);
        }

        void Lower(int i,float weight)
        {
            if(roster[i]!=null) roster[i].Settle(weight,weight);
            else BraceRig(rigs[i],weight);
        }

        static float Beat(float t,float a,float b,float c,float d) => Ease(a,b,t)*(1-Ease(c,d,t));
        static Quaternion Face(Vector3 axis) => axis.sqrMagnitude>.0001f ? Quaternion.LookRotation(axis) : Quaternion.identity;

        void Raise(int i,int side,float weight,float lift=0)
        {
            HandTo(i,side,players[i].TransformPoint(side*.42f,1.97f+lift,.18f),weight);
        }
    }
}
