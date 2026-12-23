using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        Transform grip,leather;
        readonly Transform[] arms=new Transform[2];
        string outfit;

        void BuildHands(Transform camera,int style,string primary)
        {
            if(grip!=null) Object.Destroy(grip.gameObject);
            grip=Pivot(camera,"Quarterback",Vector3.zero);
            leather=Pivot(grip,"Ball",Vector3.zero);
            Shape(leather,"984325",Vector3.zero,new Vector3(.18f,.18f,.31f),PrimitiveType.Sphere);
            Shape(leather,"562C1A",new Vector3(0,.088f,0),new Vector3(.011f,.005f,.14f));
            for(int i=-3;i<=3;i++)
                Shape(leather,White,new Vector3(0,.091f-i*i*.0007f,i*.018f),new Vector3(.044f,.007f,.007f));
            for(int i=0;i<2;i++)
            {
                int s=i==0 ? 1 : -1;
                string glove=style==3 ? "B87651" : style==1 ? White : style==2 ? "172334" : primary;
                Transform a=arms[i]=Pivot(grip,"Wrist",Vector3.zero);
                Vector3 forearm=new Vector3(s*.15f,-.25f,-.28f);
                void Sleeve(float start,float end,float w,string color)
                {
                    var part=Shape(a,color,forearm*((start+end)*.5f),new Vector3(w,w,forearm.magnitude*(end-start)),PrimitiveType.Sphere);
                    part.localRotation=Quaternion.LookRotation(forearm);
                }
                Sleeve(-.07f,1.25f,.109f,style==3 ? glove : style==2 ? Navy : primary);
                Sleeve(.02f,.33f,.116f,style==2 ? "364860" : White);
                Shape(a,glove,new Vector3(0,.028f,.04f),new Vector3(.065f,.11f,.14f),PrimitiveType.Sphere);
                for(int j=0;j<4;j++)
                {
                    float z=.105f-j*.027f;
                    Shape(a,glove,new Vector3(-s*.022f,.082f,z),new Vector3(.027f,.082f,.025f),PrimitiveType.Sphere)
                        .localRotation=Quaternion.Euler(0,0,s*28);
                    Shape(a,glove,new Vector3(-s*.054f,.111f,z),new Vector3(.051f,.026f,.024f),PrimitiveType.Sphere);
                }
                Shape(a,glove,new Vector3(-s*.04f,.011f,.005f),new Vector3(.1f,.035f,.041f),PrimitiveType.Sphere);
            }
        }

        public void Hands(Camera camera,Game g,int style,bool visible)
        {
            if(!visible || g.State==Phase.Run)
            {
                if(grip!=null) grip.gameObject.SetActive(false);
                return;
            }
            string primary=g.Match?.Home?.Primary ?? Blue;
            if(grip==null || outfit!=primary+style)
            {
                BuildHands(camera.transform,style,primary);
                outfit=primary+style;
            }
            grip.gameObject.SetActive(true);
            float t=(float)g.Time;
            float left=g.Match?.Career?.LeftHanded==true ? -1 : 1;
            float receive=Mathf.SmoothStep(0,1,t/.29f);
            float push=Mathf.Clamp01(1+(float)((g.Time-g.Throw.Release)/g.Throw.Delay));
            float follow=Mathf.Clamp01((float)(g.Time-g.Throw.Release)*3);
            float cock=Mathf.Sin(push*Mathf.PI)+(g.Faking ? Mathf.Sin((float)(g.FakeUntil-g.Time)*Mathf.PI/.48f) : 0);
            float recoil=g.Throw.Sack ? Mathf.Clamp01(1-(float)(g.Throw.Limit-g.Time)*4) : 0;
            float bounce=.018f*Mathf.Sin(t*16)*Mathf.Clamp01(1-t/1.15f);
            float h=.55f/Mathf.Max(camera.aspect,1);
            Vector3 hold=new Vector3(left*(.19f+.14f*cock-.13f*push),-h*.84f+bounce+.14f*cock+.12f*push,.56f-.12f*cock+.15f*push);
            hold+=new Vector3(-.15f*left,-.2f,-.16f)*recoil;
            leather.gameObject.SetActive(g.State!=Phase.Flight);
            leather.localPosition=Vector3.Lerp(new Vector3(0,-.64f,2.7f),hold,receive);
            leather.localRotation=Quaternion.Euler(-20,left*24,240*(1-receive));
            for(int i=0;i<2;i++)
            {
                bool throwing=(i==0)==(left>0);
                float s=i==0 ? 1 : -1;
                Vector3 wrist=hold+new Vector3(s*.095f,-.034f,-.06f-s*left*.035f);
                if(!throwing) wrist+=new Vector3(-left*.31f,-.25f,.03f)*Mathf.Clamp01(push+cock);
                wrist+=new Vector3(-left*.23f,-.46f,0)*follow;
                arms[i].localPosition=Vector3.Lerp(new Vector3(s*.18f,-h,.62f),wrist,receive);
                arms[i].localRotation=Quaternion.Euler(-20+follow*80,left*22,s*(6+cock*16));
            }
        }
    }
}
