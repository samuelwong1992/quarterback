using System.Collections.Generic;
using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        readonly Rig[] rigs = new Rig[22];
        Vector3 catchPoint;

        sealed class Rig
        {
            public bool backer;
            public Transform hips, chest, helmet;
            public readonly Transform[] thigh = new Transform[2], calf = new Transform[2],
                boot = new Transform[2],
                arm = new Transform[2], forearm = new Transform[2];
        }

        // tools/athletes.py stores each piece in its joint's local coordinates.
        // Combine the pieces once so details don't add renderers or draw calls.
        sealed class AthleteMeshes
        {
            readonly Dictionary<string,List<(Part part,Color color,Vector3[] vertices,byte[] occlusion,int[] indices)>> pieces = new();

            readonly List<BoneWeight> bodyWeights = new();

            public AthleteMeshes()
            {
                var asset = Resources.Load<TextAsset>("Athletes");
                using var reader = new System.IO.BinaryReader(new System.IO.MemoryStream(asset.bytes));
                if (reader.ReadInt32() != 0x33304251) throw new System.IO.InvalidDataException("Athletes version");
                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    string name = reader.ReadString();
                    var group = pieces[name] = new();
                    int count = reader.ReadUInt16();
                    for (int i=0; i<count; i++)
                    {
                        Part part = (Part)reader.ReadByte();
                        Color color = new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
                        var points = new Vector3[reader.ReadUInt16()];
                        var triangles = new int[3*reader.ReadUInt16()];
                        for (int j=0; j<points.Length; j++)
                            points[j] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        var occlusion = reader.ReadBytes(points.Length);
                        if (name=="body")
                        {
                            for (int j=0; j<points.Length; j++)
                                bodyWeights.Add(new BoneWeight {
                                    boneIndex0 = reader.ReadByte(), boneIndex1 = reader.ReadByte(),
                                    boneIndex2 = reader.ReadByte(), boneIndex3 = reader.ReadByte(),
                                    weight0 = reader.ReadByte()/255f, weight1 = reader.ReadByte()/255f,
                                    weight2 = reader.ReadByte()/255f, weight3 = reader.ReadByte()/255f
                                });
                        }
                        for (int j=0; j<triangles.Length; j++) triangles[j] = reader.ReadUInt16();
                        group.Add((part,color,points,occlusion,triangles));
                    }
                }
            }

            public Mesh Make(Field field,bool away,string name,int number=0)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                var colors = new List<Color>();
                var spans = new List<(int,int,Part)>();
                var finishData = new List<Vector2>();
                bool head = name.StartsWith("helmet");
                ColorUtility.TryParseHtmlString("#"+(away ? Red : Blue),out Color jersey);
                ColorUtility.TryParseHtmlString("#"+(away ? Navy : White),out Color pants);
                void Append(string key)
                {
                    foreach (var piece in pieces[key])
                    {
                        int start = vertices.Count;
                        Part part = piece.part;
                        Color tint = part == Part.Skin ? Color.clear : part == Part.Trim ? pants :
                            part == Part.Print ? Color.white : part == Part.Fixed ? piece.color : jersey;
                        if (QualitySettings.activeColorSpace == ColorSpace.Linear) tint = tint.linear;
                        if (part != Part.Fixed && part != Part.Skin)
                            spans.Add((start,piece.vertices.Length,part));
                        vertices.AddRange(piece.vertices);
                        foreach (int index in piece.indices) triangles.Add(start+index);
                        float finish = head && part == Part.Skin ? 2 : part == Part.Helmet ? 1 :
                            part == Part.Shirt || part == Part.Trim ? -1 : 0;
                        for (int i=0; i<piece.vertices.Length; i++)
                        {
                            colors.Add(tint);
                            finishData.Add(new Vector2(finish,piece.occlusion[i]/255f));
                        }
                    }
                }
                if (number==0) Append(name);
                if (number>0)
                {
                    Append($"{number/10}/-1");
                    Append($"{number%10}/1");
                }
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(1,finishData);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                if (name=="body") mesh.boneWeights = bodyWeights.ToArray();
                field.kits.Add((mesh,away,colors.ToArray(),spans));
                return mesh;
            }
        }

        // Bone order and shoulder angle match the A-pose in athletic_fit.py.
        // Bind before varying the player's build so the kit scales with the torso.
        static void DressBody(Rig r,Mesh mesh,Material material)
        {
            Transform[] bones = { r.hips,r.chest,
                r.thigh[0],r.calf[0],r.arm[0],r.forearm[0],
                r.thigh[1],r.calf[1],r.arm[1],r.forearm[1] };
            if (mesh.bindposeCount==0)
            {
                var bind = new Matrix4x4[bones.Length];
                for (int j=0; j<bones.Length; j++)
                    bind[j] = bones[j].worldToLocalMatrix*r.hips.localToWorldMatrix;
                mesh.bindposes = bind;
            }
            var renderer = r.hips.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            renderer.rootBone = r.hips;
            renderer.bones = bones;
            renderer.quality = SkinQuality.Bone4;
            renderer.localBounds = new Bounds(Vector3.zero,Vector3.one*3);
        }

        // Cosmetic numbers stay with the rig. Tracking clips lack roster numbers.
        static readonly int[] JerseyNumbers = { 81,17,11,88,87,53,24,21,32,54,58,27,95,71,66,62,77,90,97,93,99 };

        void BuildRigs(AthleteMeshes meshes,int first,int end,string jersey)
        {
            bool away = jersey == Red;
            Mesh[] helmets = new Mesh[3];
            for (int j=0; j<helmets.Length; j++)
                helmets[j] = meshes.Make(this,away,$"helmet{j-1}");
            Mesh body = meshes.Make(this,away,"body");
            Mesh boot = meshes.Make(this,away,"boot");
            Mesh[] gloves = { meshes.Make(this,away,"glove-1"), meshes.Make(this,away,"glove1") };
            Material athlete = uniforms;
            Transform Bone(Transform parent,Mesh mesh,float x,float y)
            {
                Transform bone = Pivot(parent,mesh.name,new Vector3(x,y,0));
                bone.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                bone.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mesh == boot ? uniforms : athlete;
                return bone;
            }
            // Slots 13–20 complete both lines and are reused by replays.
            // A spectator camera needs a separate QB in slot 21.
            for (int slot = first; slot < end+(away ? 4 : 5); slot++)
            {
                int i = slot==end+4 ? 21 : slot < end ? slot : slot-end+(first == 0 ? 13 : 17);
                players[i] = Pivot(null,jersey == Blue ? "Offense" : "Defense",Vector3.zero);
                Shape(players[i],"114735",new Vector3(0,.018f,0),new Vector3(1.15f,.023f,.72f),PrimitiveType.Sphere);
                athlete = complexions[(i*3+i/5)%complexions.Length];
                var r = rigs[i] = new Rig();
                r.hips = Pivot(players[i],"Athlete",Vector3.zero);
                Mesh chest = meshes.Make(this,away,"Numbers",i==21 ? 12 : JerseyNumbers[i]);
                r.chest = Bone(r.hips,chest,0,0);
                float build = i==5 || i>=12 ? 1.09f : .94f+.025f*((i*7)%5);
                r.helmet = Bone(r.chest,helmets[i%3],0,.746f);
                for (int k = 0; k < 2; k++)
                {
                    float side = k*2-1;
                    r.thigh[k] = Pivot(r.hips,"Thigh",Vector3.right*(side*.11f));
                    r.calf[k] = Pivot(r.thigh[k],"Shin",Vector3.down*.46f);
                    r.boot[k] = Bone(r.calf[k],boot,0,0);
                    r.arm[k] = Pivot(r.chest,"Upper arm",new Vector3(side*.239f,.49f,0));
                    r.forearm[k] = Bone(r.arm[k],gloves[k],0,-.32f);
                    r.arm[k].localRotation = Quaternion.AngleAxis(side*.72f*Mathf.Rad2Deg,Vector3.forward);
                }
                DressBody(r,body,athlete);
                r.chest.localScale = new Vector3(build,1,build);
                r.helmet.localScale = new Vector3(1/build,1,1/build);
            }
        }

        void GuideCatch(float time,float duration)
        {
            ball.position = Vector3.Lerp(ball.position,catchPoint,Mathf.SmoothStep(0,1,1+time/duration));
        }

        void Carry(int target)
        {
            ball.position = catchPoint;
            ball.rotation = (roster[target]!=null ? players[target].rotation : rigs[target].chest.rotation)
                *Quaternion.Euler(-28,0,0);
        }

        void PosePlayer(int i,float phase,Vector3 velocity,float cut,bool defender,bool target,float time,Vector3 toQB)
        {
            Rig r = rigs[i];
            // Clear the previous dive or knockdown before solving this pose.
            r.hips.localRotation = Quaternion.identity;
            float reach = target ? Mathf.SmoothStep(0,1,(time+.29f)/.24f) : 0;
            float tuck = Mathf.SmoothStep(0,1,time/.32f);
            float turn = 0;
            if (target)
            {
                Vector3 pass = players[i].InverseTransformDirection(toQB);
                turn = Mathf.Clamp(Mathf.Atan2(pass.x,pass.z)*Mathf.Rad2Deg,-85,85)*reach*(1-tuck);
            }

            Vector3 local = players[i].InverseTransformDirection(velocity);
            float pace = Mathf.Clamp01(local.magnitude/7.6f);
            Vector3 direction = local.normalized;
            float forward = Mathf.Max(0,direction.z);
            float drive = Mathf.SmoothStep(0,1,pace*1.55f);
            float sprint = forward*pace;
            float guard = defender ? (1-forward*drive)*(r.backer ? 1 : .73f) : 0;
            float bank = cut*pace;
            float swing = Mathf.Sin(phase);
            float lean = Mathf.Lerp(8+11*sprint+12*guard,2,reach*(1-tuck));
            float flight = sprint*Mathf.Pow(swing*swing,2);
            float height = .914f-.115f*guard-.066f*Mathf.Abs(bank)
                -.034f*sprint+.024f*drive*swing*swing+.09f*flight;
            r.hips.localPosition = new Vector3(.049f*bank+.024f*guard*swing*drive,height,0);
            float twist = 12*swing*sprint*(1-reach);
            r.chest.localRotation = Quaternion.Euler(lean,turn-twist+15*bank,-14*bank-5*direction.x*drive);
            float scan = Mathf.Clamp(Vector3.SignedAngle(players[i].forward,toQB,Vector3.up),-42,42)*guard;
            r.helmet.localRotation = Quaternion.Euler(-lean*.83f,turn*.48f+twist*.7f+scan+14*bank,7*bank);
            Vector3 pocket = Vector3.Lerp(new Vector3(0,.54f,.52f),new Vector3(-.252f,.276f,.227f),tuck);

            for (int k = 0; k < 2; k++)
            {
                float side = 2*k-1;
                // Mid-stance travels opposite the root. The opposite leg folds
                // under the hip, with a higher heel and toe roll at speed.
                float step = -side*swing;
                float recovery = Mathf.Max(0,-side*Mathf.Cos(phase));
                float lift = recovery*recovery*(.105f*drive+.28f*sprint)+.155f*flight;
                float width = .151f+.126f*guard+.069f*Mathf.Abs(direction.x)*drive;
                Vector3 ankle = new Vector3(side*width,.107f+lift,side*.075f*(1-drive));
                ankle.z += direction.z*step*(.24f*drive+.21f*pace)-.15f*recovery*sprint;
                ankle.x += direction.x*step*.177f*drive;
                float pitch = recovery*recovery*sprint*(39-25*step);
                Plant(r,k,ankle,side,pitch,3+8*guard);

                Transform upper = r.arm[k], lower = r.forearm[k];
                float pump = step*direction.z*(20*drive+26*pace);
                upper.localRotation = Quaternion.Euler(10+pump-17*guard,0,side*(7+14*guard)-direction.x*drive*step*16);
                lower.localRotation = Quaternion.Euler(-38-40*pace-19*guard+9*step*sprint,0,0);
                if (!target) continue;
                float weight = k == 0 ? reach : reach*(1-tuck);
                Vector3 hand = pocket+Vector3.right*(side*.115f);
                Reach(upper,lower,hand,side,weight);
            }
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
