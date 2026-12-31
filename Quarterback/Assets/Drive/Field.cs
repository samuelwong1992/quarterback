using System.Collections.Generic;
using UnityEngine;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    // All geometry is built in yards. Only the actors and the pre-snap overlay move.
    sealed partial class Field
    {
        public static readonly string[] Ink = { "FFDC54", "57FFFF", "FF90DC", "B1FF66", "FFAB53" };
        const string White = "F0FFFF", Blue = "1675FF", Red = "F74736", Navy = "102944";
        readonly Transform[] players = new Transform[22];
        readonly float[] stride = new float[22];
        readonly Material uniforms;
        readonly Material[] complexions = new Material[5];
        readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
        readonly Shader shader = Resources.Load<Shader>("Gridiron");
        readonly Transform art, ball, halo;
        Mesh routeMesh;
        public static Vector3 World(V v, float height = 0) => new Vector3(v.X, height, v.Y);

        Transform Shape(Transform parent, string color, Vector3 pos, Vector3 size, PrimitiveType type = PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(type);
            // Explicit references keep both primitive collider types available in stripped players.
            Collider collider = type == PrimitiveType.Cube ? (Collider)obj.GetComponent<BoxCollider>() :
                obj.GetComponent<SphereCollider>();
            if (collider) Object.Destroy(collider);
            if (!paints.TryGetValue(color, out var material))
            {
                ColorUtility.TryParseHtmlString("#" + color, out Color tint);
                paints[color] = material = new Material(shader) { color = tint };
            }
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            var t = obj.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = size;
            return t;
        }

        void Stripe(Transform root, string tint, float x, float z, float w, float d, float y = .01f)
            => Shape(root, tint, new Vector3(x,y,z), new Vector3(w,.01f,d));

        // Seven-segment yard numerals, facing the stationary quarterback.
        void YardNumber(Transform root, float x, int z)
        {
            int tens = Mathf.Min(z,100-z)/10;
            float depth = z-2.5f;
            string[] digits = { "abcdef", "bc", "abdeg", "abcdg", "bcfg", "acdfg" };
            for (int i = 0; i < 2; i++)
            {
                float cx = x + (i == 0 ? -.83f : .83f);
                string segments = digits[i == 0 ? tens : 0];
                foreach (char part in segments)
                {
                    if (part == 'a' || part == 'g' || part == 'd')
                        Stripe(root, White, cx, depth+(part == 'a' ? 1.6f : part == 'g' ? 0 : -1.6f),1.34f,.24f);
                    else
                        Stripe(root, White, cx+(part == 'b' || part == 'c' ? .55f : -.55f),
                            depth+(part == 'b' || part == 'f' ? .8f : -.8f),.24f,1.6f);
                }
            }
        }

        static Transform Pivot(Transform parent, string name, Vector3 offset)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent,false);
            joint.localPosition = offset;
            return joint;
        }

        // Byte values match the palette in tools/athletes.py.
        enum Part { Fixed, Shirt, Trim, Helmet, Skin, Print }
        readonly List<(Mesh mesh, bool defender, Color[] original, List<(int start,int count,Part part)> spans)> kits = new();

        public void SetUniforms(Match match) => SetUniforms(match?.Home, match?.Away, match?.Career?.Road == true);

        public void SetUniforms(Team offense, Team defense, bool offenseAway)
        {
            homeKit=offense;
            awayKit=defense;
            reverseKit=offenseAway;
            Color Paint(string hex)
            {
                ColorUtility.TryParseHtmlString("#"+hex,out Color color);
                return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            }
            Shader.SetGlobalColor("_HomeFans",Paint((offenseAway ? defense : offense)?.Primary ?? Blue));
            foreach (var kit in kits)
            {
                if (offense == null || defense == null) { kit.mesh.colors = kit.original; continue; }
                Team team = kit.defender ? defense : offense;
                Color primary = Paint(team.Primary), trim = Paint(team.Trim);
                Color shirt = kit.defender != offenseAway ? Paint(White) : primary;
                Color number = shirt.grayscale > .55f ? Paint(Navy) : Paint(White);
                var colors = (Color[])kit.original.Clone();
                foreach (var span in kit.spans)
                {
                    Color tint = span.part == Part.Print ? number :
                        span.part == Part.Helmet ? primary : span.part == Part.Trim ? trim : shirt;
                    for (int i=span.start; i<span.start+span.count; i++) colors[i] = tint;
                }
                kit.mesh.colors = colors;
            }
            for (int i=0; i<5; i++)
            {
                players[i].name = offense == null ? "Offense" : offense.Offense[i];
                players[i+6].name = defense == null ? "Defense" : defense.Defense[i];
            }
        }

        Mesh Bake(Transform joint)
        {
            var parts = new List<CombineInstance>();
            var colors = new List<Color>();
            foreach (MeshFilter filter in joint.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh source = filter.sharedMesh;
                parts.Add(new CombineInstance { mesh = source,
                    transform = joint.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                Color color = filter.GetComponent<MeshRenderer>().sharedMaterial.color;
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
                for (int i = 0; i < source.vertexCount; i++) colors.Add(color);
                filter.gameObject.SetActive(false);
                filter.transform.SetParent(null);
                Object.Destroy(filter.gameObject);
            }
            var mesh = new Mesh { name = joint.name };
            mesh.CombineMeshes(parts.ToArray());
            mesh.SetColors(colors);
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = uniforms;
            return mesh;
        }

        void Stadium(Transform field, int side)
        {
            // Padded perimeter, advertising ribbons and aisle breaks.
            Shape(field,Navy,new Vector3(side*31,1,50),new Vector3(.6f,2,128));
            Shape(field,Navy,new Vector3(0,1,50+side*64),new Vector3(63,2,.6f));
            for (int i = 0; i < 20; i++)
            {
                bool ribbon = i == 7 || i == 16;
                string band = ribbon ? (i == 7 ? "138FC2" : "28537B") : "243F5D";
                float y = 2+i*.65f;
                Shape(field,band,new Vector3(side*(32+i),y,50),new Vector3(1,.75f,130+2*i));
                Shape(field,band,new Vector3(0,y,50+side*(65+i)),new Vector3(63+2*i,.75f,1));
                if (!ribbon) continue;
                for (int j = -4; j <= 4; j++)
                    Shape(field,"98E5F2",new Vector3(side*(31.48f+i),y,50+j*16),new Vector3(.06f,.16f,9));
            }
            // Cantilever canopy, fascia and banks of floodlights.
            Shape(field,Navy,new Vector3(side*46,17,50),new Vector3(14,.55f,165));
            Shape(field,Navy,new Vector3(0,17,50+side*77),new Vector3(78,.55f,14));
            Shape(field,White,new Vector3(side*39,17,50),new Vector3(.18f,.22f,164));
            Shape(field,White,new Vector3(0,17,50+side*70),new Vector3(78,.22f,.18f));
            for (int j = -3; j <= 3; j++)
            {
                float z = 50+j*21;
                Shape(field,"3D6784",new Vector3(side*49,15,z),new Vector3(.55f,4,.55f));
                for (int lamp = -3; lamp <= 3; lamp++)
                {
                    Shape(field,White,new Vector3(side*39,16.3f,z+lamp*1.12f),new Vector3(.45f,.72f,1));
                    if (j%2 == 0)
                        Shape(field,White,new Vector3(j*14+lamp*1.12f,16.3f,50+side*70),new Vector3(1,.72f,.45f));
                }
            }
            for (int z = 1; z < 100; z++)
                if (z%5 != 0) Stripe(field,White,side*(Game.Side-.6f),z,.68f,.08f);
            for (int z = 10; z < 100; z += 10)
            {
                if (z == 50) continue;
                for (int k = -1; k <= 1; k += 2)
                    Shape(field,White,new Vector3(side*17+k*.23f,.01f,z-2.5f+Mathf.Sign(z-50)*1.97f),
                        new Vector3(.15f,.01f,.73f)).rotation = Quaternion.Euler(0,-k*Mathf.Sign(z-50)*47,0);
            }
            foreach (int z in new[]{-10,0,100,110})
                Shape(field,"FF732D",new Vector3(side*(Game.Side+.11f),.25f,z),new Vector3(.17f,.5f,.17f));
        }

        void EndZone(Transform field, float z)
        {
            // Original block lettering made from horizontal paint runs.
            string[] rows = {
                "11110 11110 11111 10001 11111",
                "10001 10001 00100 10001 10000",
                "10001 10001 00100 10001 10000",
                "10001 11110 00100 10001 11110",
                "10001 10100 00100 10001 10000",
                "10001 10010 00100 01010 10000",
                "11110 10001 11111 00100 11111"
            };
            for (int row = 0; row < rows.Length; row++)
            for (int x = 0; x < rows[row].Length; x++)
            {
                if (rows[row][x] != '1') continue;
                int start = x;
                while (x+1 < rows[row].Length && rows[row][x+1] == '1') x++;
                Stripe(field,White,((x+start)*.5f-14)*1.32f,z+(3-row)*.91f,
                    (x-start+1)*1.32f,.915f);
            }
        }

        public Field()
        {
            var field = new GameObject("Stadium").transform;
            Stripe(field, "14523F", 0, 50, 95, 150, -.04f);
            for (int i = 0; i < 20; i++)
                Stripe(field, i % 2 == 0 ? "167250" : "187B54", 0, i*5+2.5f, Game.Side*2, 5, -.01f);
            for (int z = 0; z <= 100; z += 5)
                Stripe(field, White, 0, z, Game.Side*2, z % 10 == 0 ? .18f : .085f);
            foreach (int side in new[]{-1,1})
            {
                Stripe(field, White, side * (Game.Side + .24f), 50, .48f, 120);
                for (int z = 1; z < 100; z++)
                    if (z % 5 != 0) Stripe(field, "C3E7D2", side * 3.1f, z, .55f, .085f);
                for (int z = 10; z < 100; z += 10) YardNumber(field,side*17,z);
                float end = 50 + side * 60;
                Stripe(field, side > 0 ? "204997" : Navy, 0, end - side*5, Game.Side*2, 10, -.01f);
                Stripe(field, White, 0, end, Game.Side*2, .3f);
                Shape(field, "FFDB42", new Vector3(0,1.6f,end), new Vector3(.21f,3.2f,.21f));
                Shape(field, "FFDB42", new Vector3(0,3.2f,end), new Vector3(6.4f,.16f,.16f));
                for (int k = -1; k <= 1; k += 2)
                    Shape(field, "FFDB42", new Vector3(k*3.1f,8,end), new Vector3(.16f,9.6f,.16f));
                Shape(field,Navy,new Vector3(0,.92f,end),new Vector3(.68f,1.84f,.68f));
                Stadium(field,side);
                EndZone(field,end-side*5);
            }
            paints["243F5D"].SetFloat("_Surface",2);
            paints["167250"].SetFloat("_Surface",1);
            paints["187B54"].SetFloat("_Surface",1);
            Batch(field);
            uniforms = new Material(shader);
            uniforms.SetFloat("_Surface",3);
            uniforms.SetTexture("_FaceDetail",Resources.Load<Texture2D>("FaceDetail"));
            string[] tones = { "733E2B", "B36C46", "543128", "E4AC82", "915137" };
            for (int j=0; j<tones.Length; j++)
            {
                ColorUtility.TryParseHtmlString("#"+tones[j],out Color tone);
                complexions[j] = new Material(uniforms) { color = tone };
            }
            var meshes = new AthleteMeshes();
            BuildRigs(meshes,0,6,Blue);
            BuildRigs(meshes,6,13,Red);
            SetReplayExtras(false);
            ball = Pivot(null,"Football",Vector3.zero);
            Shape(ball,"CA5823",Vector3.zero,new Vector3(.32f,.32f,.57f),PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
                Shape(ball,White,new Vector3(0,0,side*.172f),new Vector3(.273f,.273f,.031f),PrimitiveType.Sphere);
            for (int i = -2; i <= 2; i++)
                Shape(ball,White,new Vector3(0,.158f,i*.033f),new Vector3(.08f,.014f,.012f));
            Bake(ball);
            ball.localScale = Vector3.one*.62f;
            halo = Shape(null,"FFDA39",Vector3.zero,new Vector3(1.65f,.045f,1.65f),PrimitiveType.Sphere);
            art = new GameObject("Pre-snap").transform;
        }

        // Merge static field primitives by material to keep mobile draw calls down.
        static void Batch(Transform field)
        {
            var groups = new Dictionary<Material,List<CombineInstance>>();
            foreach (MeshFilter filter in field.GetComponentsInChildren<MeshFilter>())
            {
                Material key = filter.GetComponent<MeshRenderer>().sharedMaterial;
                if (!groups.ContainsKey(key)) groups[key] = new List<CombineInstance>();
                groups[key].Add(new CombineInstance { mesh = filter.sharedMesh, transform = filter.transform.localToWorldMatrix });
                Object.Destroy(filter.gameObject);
            }
            foreach (var group in groups)
            {
                var obj = new GameObject("Turf");
                obj.transform.SetParent(field);
                var mesh = new Mesh();
                mesh.CombineMeshes(group.Value.ToArray());
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial = group.Key;
            }
        }

        void RouteStroke(Transform root, string ink, Vector3 from, Vector3 to)
        {
            Vector3 delta = to-from;
            Quaternion rotation = Quaternion.LookRotation(delta);
            Vector3 middle = (from+to)*.5f;
            Shape(root,Navy,middle-Vector3.up*.012f,new Vector3(.43f,.01f,delta.magnitude+.08f)).rotation = rotation;
            Shape(root,ink,middle,new Vector3(.27f,.012f,delta.magnitude+.03f)).rotation = rotation;
        }

        public void Align(Game game)
        {
            System.Array.Clear(stride,0,stride.Length);
            for (int j=0; j<6; j++)
            {
                V snap = game.Defense.Players[j];
                rigs[j+6].backer = Mathf.Abs(snap.X)<11 && snap.Y-game.Drive.Spot<=7;
            }
            SetReplayExtras(game.Rush != null);
            PrepareRoster(false,game.Rush != null);
            if (routeMesh != null) Object.Destroy(routeMesh);
            foreach (Transform child in art) Object.Destroy(child.gameObject);
            var routes = Pivot(art,"Routes",Vector3.zero);
            Stripe(art, Blue, 0, game.Drive.Spot, Game.Side*2,.18f,.026f);
            Stripe(art, "FFDA39", 0, game.Drive.Marker, Game.Side*2,.24f,.029f);
            for (int i = 0; i < 5; i++)
            {
                var points = game.Routes[i].Points;
                for (int j = 1; j < game.Routes[i].DiagramPointCount; j++)
                {
                    Vector3 a = World(points[j-1],.06f+i*.021f), b = World(points[j],a.y);
                    Vector3 delta = b-a;
                    if (delta.sqrMagnitude < .001f) continue;
                    RouteStroke(routes,Ink[i],a,b);
                    if (j == game.Routes[i].DiagramPointCount-1)
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            Vector3 tail = Quaternion.Euler(0,sign*32,0)*delta.normalized;
                            RouteStroke(routes,Ink[i],b-tail*1.6f,b);
                        }
                }
            }
            routeMesh = Bake(routes);
        }

        public void Show(Game game)
        {
            art.gameObject.SetActive(game.State == Phase.Ready);
            ReadPass(game);
            ShowCenter(game);
            if (game.State==Phase.Flight || game.State==Phase.Run) LateRush(game);
            for (int i = 0; i < 12; i++)
            {
                if (i == 5) continue;
                Vector3 pos = World(i < 5 ? game.Receivers[i] : game.Defense.Players[i-6]);
                var t = players[i];
                float distance = Vector3.Distance(pos,t.position);
                t.position = pos;
                Vector3 facing = World(i < 5 ? game.Facing[i] : game.Defense.Backs[i-6].Facing);
                Quaternion desired = Quaternion.LookRotation(facing);
                bool ready = game.State == Phase.Ready;
                V velocity = i < 5 ? game.Velocities[i] : game.Defense.Backs[i-6].Velocity;
                if (roster[i]!=null)
                {
                    LiveActor(game,i,desired,World(velocity),distance,ready);
                    continue;
                }
                float angle = Vector3.SignedAngle(t.forward,facing,Vector3.up);
                float cut = ready ? 0 : Mathf.Clamp(angle/(30+360*Time.deltaTime),-1,1);
                t.rotation = ready ? desired : Quaternion.RotateTowards(t.rotation,desired,540*Time.deltaTime);
                if (!ready) stride[i] += distance*Cadence(velocity.Length());
                PosePlayer(i,stride[i]+i,World(velocity),cut,i>=6,
                    i == game.Throw.Target && (game.State == Phase.Flight || game.State == Phase.Run),
                    game.SecondsFromArrival,World(game.QB)-pos);
                if (i>=6) ReactToFake(game,i);
            }
            if (game.State==Phase.Ready) BeforeSnap(game);
            if (game.PlayOutcome==null) CoverageMotion(game);
            if (HasFinish(game))
            {
                AnimateFinish(game);
                return;
            }
            bool flying = game.State == Phase.Flight;
            ball.gameObject.SetActive(flying || game.State == Phase.Run);
            int target = game.Throw.Target;
            if (game.State==Phase.Ready || game.State==Phase.Live && game.Time<.115) CenterSnap(game);
            if (flying)
            {
                ball.position = World(game.Ball,game.Height);
                if (!game.WidePass) GuideCatch(game.SecondsFromArrival,roster[target]!=null ? .18f : .055f);
                Vector3 travel = World(game.Ball-game.QB,game.Height-2);
                if (travel.sqrMagnitude > .00001f)
                    ball.rotation = Quaternion.LookRotation(travel)*Quaternion.Euler(0,0,(float)game.Time*920);
            }
            else if (game.State == Phase.Run) Carry(target);
            halo.gameObject.SetActive(target >= 0);
            if (target >= 0) halo.position = World(game.Receivers[target],.045f);
        }

        // Map non-QB tracks to the shared rigs. The QB borrows the viewer’s rig.
        static int ReplaySlot(int p) => p <= 6 ? p-1 : p <= 10 ? p+6 : p <= 17 ? p-5 : p-1;
        static bool ReplayLineman(int p) => p >= 6 && p <= 14;

        void SetReplayExtras(bool active)
        {
            for (int i=13; i<21; i++) players[i].gameObject.SetActive(active);
            players[21].gameObject.SetActive(false);
        }

        public void ReplayActive(bool active)
        {
            SetReplayExtras(active);
            if (active) PrepareRoster(true);
            // Restore shared actors to full height when leaving replay.
            Vector3 lineScale = active ? new Vector3(1,.94f,1) : Vector3.one;
            for (int p=1; p<22; p++)
                if (ReplayLineman(p)) players[ReplaySlot(p)].localScale = lineScale;
            art.gameObject.SetActive(false);
            halo.gameObject.SetActive(false);
            ball.gameObject.SetActive(false);
        }

        // Radians per yard. Integrate once per clip so seeking and slow motion
        // reproduce the same foot contacts, including during changes of speed.
        static float Cadence(float speed) => 1f/(.16f+.043f*speed);
        ReplayClip strideClip;
        Vector3 replayRelease;
        float[,] replayStride;

        void PrepareStrides(ReplayClip clip)
        {
            strideClip = clip;
            replayStride = new float[22,clip.times.Length];
            for (int p=0; p<22; p++)
                for (int j=1; j<clip.times.Length; j++)
                {
                    float a = clip.times[j-1], b = clip.times[j];
                    float distance = V.Distance(clip.At(p,a),clip.At(p,b));
                    replayStride[p,j] = replayStride[p,j-1]+distance*Cadence(distance/(b-a));
                }
        }

        public Vector3 ReplayHelmet(int player) => Helmet(ReplaySlot(player)).position;

        public void Replay(ReplayClip clip, float time, int viewer)
        {
            if (clip != strideClip || lastViewer!=viewer)
            {
                PrepareStrides(clip);
                lastViewer=viewer;
                for (int p=0;p<22;p++)
                {
                    if (p==viewer) continue;
                    int slot=ReplaySlot(p==0 ? viewer : p);
                    rigs[slot].backer=p>10 && Mathf.Abs(clip.At(p,0).X)<11 && clip.At(p,0).Y-clip.At(6,0).Y<=7;
                    Outfit(slot,p>10,ReplayLineman(p),p==0,p>0 && p<=5 && clip.At(p,0).Y<clip.At(6,0).Y-2);
                }
                // Sample the exact hand position at release once, even if a
                // scrub skips directly into the middle of the ball flight.
                replayRelease=World(clip.At(0,clip.release),2.1f)+new Vector3(.32f,0,.45f);
                if (viewer!=0 && roster[ReplaySlot(viewer)]!=null)
                {
                    int qbSlot=ReplaySlot(viewer);
                    players[qbSlot].SetPositionAndRotation(World(clip.At(0,clip.release)),Quaternion.identity);
                    ReplayActor(clip,0,qbSlot,clip.release,Vector3.zero,0,0);
                    replayRelease=roster[qbSlot].ThrowGrip;
                }
            }
            int hi = System.Array.BinarySearch(clip.times,time);
            hi = Mathf.Clamp(hi<0 ? ~hi : hi,1,clip.times.Length-1);
            float u = Mathf.InverseLerp(clip.times[hi-1],clip.times[hi],time);
            for (int p=0; p<22; p++)
            {
                if (p == viewer) continue;
                int i = ReplaySlot(p == 0 ? viewer : p);
                V v = (clip.At(p,time+.07f)-clip.At(p,time-.07f))/.14f;
                bool line = ReplayLineman(p);
                players[i].position = World(clip.At(p,time));
                Vector3 forward = p <= 10 ? Vector3.forward : Vector3.back;
                if (line && p != clip.target)
                {
                    ReplayBlock(clip,p,time,forward);
                    continue;
                }
                bool defender = p>10;
                V snap = clip.At(p,0);
                rigs[i].backer = defender && Mathf.Abs(snap.X)<11 && snap.Y-clip.At(6,0).Y<=7;
                Vector3 travel = World(v);
                Vector3 read = World(clip.At(0,time))-players[i].position;
                if (defender && read.sqrMagnitude>.01f) forward = read.normalized;
                float open = defender ? Mathf.SmoothStep(0,1,(v.Length()-2.8f)/2.8f)
                                      : Mathf.SmoothStep(0,1,(v.Length()-.25f)/1.4f);
                if (p==0) open = 0;
                float yaw = Vector3.SignedAngle(forward,travel,Vector3.up);
                players[i].rotation = Quaternion.AngleAxis(open*yaw,Vector3.up)*Quaternion.LookRotation(forward);
                Vector3 ahead = World(clip.At(p,time+.18f)-clip.At(p,time));
                float cut = Mathf.Clamp(Vector3.SignedAngle(travel,ahead,Vector3.up)/35,-1,1)*open;
                float cycle = Mathf.Lerp(replayStride[p,hi-1],replayStride[p,hi],u)+p;
                if (roster[i]!=null)
                {
                    ReplayActor(clip,p,i,time,travel,cycle,cut);
                    continue;
                }
                PosePlayer(i,cycle,travel,cut,defender,p==clip.target,
                    time-clip.caught,World(clip.At(0,clip.release))-players[i].position);
            }
            bool firstPersonCatch = viewer == clip.target;
            bool visible = time < clip.release ? viewer != 0 : !firstPersonCatch || time < clip.caught;
            ball.gameObject.SetActive(visible);
            if (!visible) return;
            if (time < clip.release)
            {
                var passer=roster[ReplaySlot(viewer)];
                if (passer!=null)
                {
                    ball.position=passer.ThrowGrip;
                    ball.rotation=passer.Root.rotation*Quaternion.Euler(35,0,0);
                    return;
                }
                float windup = Mathf.SmoothStep(0,1,1+(time-clip.release)/.25f);
                ball.position = World(clip.At(0,time),Mathf.Lerp(1.35f,2.1f,windup))
                    + new Vector3(Mathf.Lerp(.15f,.32f,windup),0,.45f);
                ball.rotation = Quaternion.identity;
                return;
            }
            if (time >= clip.caught)
            {
                Carry(ReplaySlot(clip.target));
                return;
            }
            float duration = clip.caught-clip.release;
            float flight = (time-clip.release)/duration;
            Vector3 start = replayRelease;
            Vector3 end = World(clip.At(clip.target,clip.caught),1.4f);
            float rise = 5.36f*duration*duration;
            ball.position = Vector3.Lerp(start,end,flight)+Vector3.up*(rise*flight*(1-flight));
            if (!firstPersonCatch) GuideCatch(time-clip.caught,roster[ReplaySlot(clip.target)]!=null ? .18f : .055f);
            ball.rotation = Quaternion.LookRotation(end-start+Vector3.up*(rise*(1-2*flight))) *
                            Quaternion.Euler(0,0,time*920);
        }
    }
}
