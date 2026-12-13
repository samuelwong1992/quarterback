using System.Collections.Generic;
using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        public bool Realism { get; private set; }
        readonly Rig[] rigs = new Rig[21];
        Vector3 catchPoint;

        sealed class Rig
        {
            public Transform hips, chest, helmet;
            public readonly Transform[] thigh = new Transform[2], calf = new Transform[2],
                arm = new Transform[2], forearm = new Transform[2];
        }

        // Elliptical cross sections from bottom to top. Each rigid bone gets one
        // vertex-colored mesh, shared by all players in the same uniform.
        sealed class Sculpt
        {
            readonly List<(int start,int count,Part part)> spans = new();
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> indices = new List<int>();
            readonly List<Color> colors = new List<Color>();
            const int Sides = 16;

            readonly Field field;
            readonly bool away;
            public Sculpt(Field field,bool away) { this.field = field; this.away = away; }

            public void Profile(string paint, params (float y,float rx,float rz,float z)[] rings)
            {
                string hex = paint == "Helmet" ? (away ? Red : Blue) : paint == "Pants" ? (away ? Navy : White) : paint;
                ColorUtility.TryParseHtmlString("#"+hex,out Color tint);
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) tint = tint.linear;
                int start = vertices.Count;
                if (paint == Blue || paint == Red || paint == "Helmet" || paint == "Pants")
                    spans.Add((start,rings.Length*Sides,paint == "Helmet" ? Part.Helmet :
                        paint == "Pants" ? Part.Trim : Part.Shirt));
                foreach (var ring in rings)
                {
                    int row = vertices.Count;
                    for (int i = 0; i < Sides; i++)
                    {
                        float a = i*2*Mathf.PI/Sides;
                        vertices.Add(new Vector3(ring.rx*Mathf.Cos(a),ring.y,ring.z+ring.rz*Mathf.Sin(a)));
                        colors.Add(tint);
                        if (row == start) continue;
                        int u = row+i, v = row+(i+1)%Sides;
                        indices.AddRange(new[]{u-Sides,u,v,v,v-Sides,u-Sides});
                    }
                }
                int top = vertices.Count-Sides;
                for (int i = 1; i < Sides-1; i++)
                    indices.AddRange(new[]{start,start+i,start+i+1,top,top+i+1,top+i});
            }

            public void Oval(string paint,float x,float y,float z,float w,float h,float d)
            {
                int start = vertices.Count;
                Profile(paint,(y-h,.01f,.01f,z),(y-h*.75f,w*.66f,d*.66f,z),
                    (y-h*.4f,w*.92f,d*.92f,z),(y,w,d,z),(y+h*.4f,w*.92f,d*.92f,z),
                    (y+h*.75f,w*.66f,d*.66f,z),(y+h,.01f,.01f,z));
                for (int i = start; i < vertices.Count; i++) vertices[i] += Vector3.right*x;
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                field.kits.Add((mesh,away,colors.ToArray(),new List<(int,int,Part)>(spans)));
                spans.Clear();
                vertices.Clear();
                indices.Clear();
                colors.Clear();
                return mesh;
            }
        }

        void BuildRigs(int first,int end,string jersey)
        {
            var s = new Sculpt(this,jersey == Red);
            const string skin = "945137", black = "101827";
            s.Profile(jersey,(-.08f,.19f,.15f,0),(.12f,.18f,.13f,0),(.29f,.22f,.155f,0),
                (.44f,.29f,.19f,.015f),(.55f,.31f,.165f,0),(.61f,.21f,.13f,0),(.63f,.1f,.1f,0));
            s.Profile("Pants",(-.105f,.17f,.135f,0),(-.04f,.215f,.17f,-.01f),(.08f,.194f,.15f,0));
            s.Profile(black,(.065f,.20f,.155f,0),(.105f,.196f,.148f,0));
            s.Oval(skin,0,.64f,0,.104f,.12f,.102f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Oval(jersey,side*.242f,.502f,0,.148f,.115f,.165f);
                s.Oval(White,side*.24f,.545f,0,.033f,.077f,.17f);
            }
            Mesh chest = s.Finish("Jersey and shoulder pads");

            s.Oval("Helmet",0,.02f,0,.164f,.187f,.19f);
            s.Oval(White,0,.025f,0,.027f,.187f,.191f);
            s.Oval(black,0,.006f,.107f,.155f,.087f,.122f);
            s.Oval("51718B",0,.04f,.204f,.093f,.012f,.023f);
            s.Oval(White,0,-.126f,.136f,.081f,.044f,.059f);
            for (int side = -1; side <= 1; side += 2)
            {
                s.Oval("Helmet",side*.134f,-.052f,.012f,.036f,.081f,.094f);
                s.Oval(black,side*.168f,-.035f,.012f,.006f,.024f,.023f);
                s.Oval(Navy,side*.139f,-.067f,.14f,.014f,.015f,.104f);
                s.Oval(Navy,side*.086f,-.087f,.234f,.011f,.055f,.013f);
            }
            foreach (float y in new[]{-.049f,-.119f}) s.Oval(Navy,0,y,.232f,.15f,.013f,.017f);
            Mesh helmet = s.Finish("Striped helmet and face cage");

            s.Profile("Pants",(-.49f,.075f,.08f,0),(-.4f,.094f,.105f,.012f),
                (-.22f,.119f,.139f,.012f),(-.08f,.123f,.146f,-.012f),(.05f,.092f,.107f,0));
            s.Profile(jersey,(-.385f,.1f,.111f,.012f),(-.35f,.105f,.118f,.012f));
            Mesh thigh = s.Finish("Padded thigh");
            s.Profile(White,(-.43f,.055f,.067f,0),(-.32f,.06f,.068f,0),
                (-.157f,.085f,.101f,-.018f),(-.055f,.08f,.086f,0),(.045f,.077f,.084f,0));
            s.Profile(jersey,(-.153f,.087f,.103f,-.018f),(-.092f,.086f,.098f,-.009f));
            s.Profile(black,(-.51f,.079f,.171f,.077f),(-.463f,.085f,.178f,.078f),
                (-.428f,.08f,.139f,.041f),(-.38f,.066f,.083f,0));
            s.Profile(jersey,(-.517f,.078f,.17f,.077f),(-.5f,.082f,.174f,.077f));
            Mesh calf = s.Finish("Sock and molded cleat");

            s.Profile(skin,(-.34f,.063f,.069f,0),(-.217f,.083f,.091f,0),(-.08f,.089f,.099f,0));
            s.Oval(jersey,0,-.055f,0,.112f,.15f,.129f);
            s.Profile(White,(-.18f,.092f,.103f,0),(-.145f,.096f,.108f,0));
            Mesh arm = s.Finish("Sleeve and biceps");
            s.Profile(skin,(-.29f,.045f,.05f,0),(-.113f,.07f,.078f,0),(-.036f,.072f,.073f,0),(.046f,.056f,.06f,0));
            s.Profile(jersey,(-.3f,.054f,.055f,0),(-.235f,.057f,.064f,0));
            s.Oval(White,0,-.354f,0,.058f,.105f,.049f);
            s.Oval(White,0,-.336f,.046f,.033f,.059f,.027f);
            Mesh glove = s.Finish("Forearm and glove");

            Transform Bone(Transform parent,Mesh mesh,float x,float y)
            {
                Transform bone = Pivot(parent,mesh.name,new Vector3(x,y,0));
                bone.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                bone.gameObject.AddComponent<MeshRenderer>().sharedMaterial = uniforms;
                return bone;
            }
            // Share the same uniform meshes with the extra replay linemen.
            for (int slot = first; slot < end+4; slot++)
            {
                int i = slot < end ? slot : slot-end+(first == 0 ? 13 : 17);
                var r = rigs[i] = new Rig();
                r.hips = Pivot(players[i],"Athlete",Vector3.zero);
                r.chest = Bone(r.hips,chest,0,0);
                r.helmet = Bone(r.chest,helmet,0,.766f);
                for (int k = 0; k < 2; k++)
                {
                    float side = k*2-1;
                    r.thigh[k] = Bone(r.hips,thigh,side*.12f,0);
                    r.calf[k] = Bone(r.thigh[k],calf,0,-.46f);
                    r.arm[k] = Bone(r.chest,arm,side*.315f,.49f);
                    r.forearm[k] = Bone(r.arm[k],glove,0,-.32f);
                }
            }
        }

        public void SetRealism(bool enabled)
        {
            if (Realism == enabled) return;
            if (rigs[0] == null)
            {
                if (players[13] == null)
                {
                    BuildTeam(13,4,Blue,White);
                    BuildTeam(17,4,Red,Navy);
                    for (int i=13; i<21; i++) players[i].gameObject.SetActive(false);
                }
                BuildRigs(0,6,Blue);
                BuildRigs(6,13,Red);
            }
            Realism = enabled;
            ball.localScale = Vector3.one*(enabled ? .62f : 1);
            for (int i = 0; i < players.Length; i++)
            {
                rigs[i].hips.gameObject.SetActive(enabled);
                torsos[i].gameObject.SetActive(!enabled);
                legs[2*i].gameObject.SetActive(!enabled);
                legs[2*i+1].gameObject.SetActive(!enabled);
            }
        }

        void GuideCatch(float time)
        {
            ball.position = Vector3.Lerp(ball.position,catchPoint,Mathf.SmoothStep(0,1,1+time/.055f));
        }

        void Carry(int target)
        {
            ball.position = catchPoint;
            ball.rotation = rigs[target].chest.rotation*Quaternion.Euler(-28,0,0);
        }

        void PosePlayer(int i,float phase,float pace,bool trench,bool target,float time,Vector3 toQB)
        {
            Rig r = rigs[i];
            float reach = target ? Mathf.SmoothStep(0,1,(time+.29f)/.24f) : 0;
            float tuck = Mathf.SmoothStep(0,1,time/.32f);
            float turn = 0;
            if (target)
            {
                Vector3 pass = players[i].InverseTransformDirection(toQB);
                turn = Mathf.Clamp(Mathf.Atan2(pass.x,pass.z)*Mathf.Rad2Deg,-85,85)*reach*(1-tuck);
            }

            float swing = Mathf.Sin(phase);
            float lean = trench ? 32 : Mathf.Lerp(6+10*pace,2,reach*(1-tuck));
            float height = trench ? 0 : .98f+.044f*pace*swing*swing;
            r.chest.localRotation = Quaternion.Euler(lean,turn+9*swing*pace*(1-reach),0);
            r.helmet.localRotation = Quaternion.Euler(-lean*.8f,turn*.48f,0);
            Vector3 pocket = Vector3.Lerp(new Vector3(0,.54f,.52f),new Vector3(-.252f,.276f,.227f),tuck);


            for (int k = 0; k < 2; k++)
            {
                float side = 2*k-1;
                float step = side*swing*pace;
                float recovery = Mathf.Max(0,side*Mathf.Cos(phase))*pace;
                r.thigh[k].localRotation = Quaternion.Euler(trench ? -47 : -10-43*step-17*recovery,0,side*(trench ? 19 : 3));
                r.calf[k].localRotation = Quaternion.Euler(trench ? 70 : 17+73*recovery,0,0);

                // Keep the lowest point of each sole above the turf, allowing
                // both feet to leave the ground during the flight of a stride.
                Quaternion thigh = r.thigh[k].localRotation;
                Quaternion shin = thigh*r.calf[k].localRotation;
                float knee = (thigh*Vector3.down).y*.46f;
                float toe = (shin*new Vector3(0,-.517f,.247f)).y;
                float heel = (shin*new Vector3(0,-.517f,-.093f)).y;
                height = Mathf.Max(height,-knee-Mathf.Min(toe,heel));

                Transform upper = r.arm[k], lower = r.forearm[k];
                upper.localRotation = Quaternion.Euler(trench ? -104 : 8+43*step,0,side*8);
                lower.localRotation = Quaternion.Euler(trench ? -26 : -35-46*pace,0,0);
                if (!target) continue;
                float weight = k == 0 ? reach : reach*(1-tuck);
                Vector3 hand = pocket+Vector3.right*(side*.115f);
                Reach(upper,lower,hand,side,weight);
            }
            r.hips.localPosition = Vector3.up*height;
            if (target) catchPoint = r.chest.TransformPoint(pocket);
        }

        // Solve the shoulder-elbow-hand triangle in chest space, keeping elbows
        // down and out. Blend the free arm back into its sprint after contact.
        static void Reach(Transform upper,Transform lower,Vector3 hand,float side,float weight)
        {
            const float humerus = .32f, forearm = .354f;
            Vector3 delta = hand-upper.localPosition;
            float distance = Mathf.Clamp(delta.magnitude,.04f,humerus+forearm);
            Vector3 axis = delta.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(new Vector3(side*.48f,-1,-.45f),axis).normalized;
            float along = (distance*distance+humerus*humerus-forearm*forearm)/(2*distance);
            Vector3 elbow = axis*along+bend*Mathf.Sqrt(Mathf.Max(0,humerus*humerus-along*along));
            Quaternion shoulder = Quaternion.FromToRotation(Vector3.down,elbow);
            Quaternion wrist = Quaternion.FromToRotation(Vector3.down,axis*distance-elbow);
            upper.localRotation = Quaternion.Slerp(upper.localRotation,shoulder,weight);
            lower.localRotation = Quaternion.Slerp(lower.localRotation,Quaternion.Inverse(shoulder)*wrist,weight);
        }
    }
}
