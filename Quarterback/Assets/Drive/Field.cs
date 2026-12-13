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
        readonly Transform[] players = new Transform[21];
        readonly Transform[] legs = new Transform[42], knees = new Transform[42], arms = new Transform[42];
        readonly Transform[] torsos = new Transform[21];
        readonly float[] stride = new float[21];
        readonly Material uniforms;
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

        // Remember which vertices belong to each uniform part before combining
        // the geometry. Only the four shared meshes per side need recoloring.
        enum Part { Shirt, Trim, Helmet }
        readonly Dictionary<Transform,Part> pending = new();
        readonly List<(Mesh mesh, bool away, Color[] original, List<(int start,int count,Part part)> spans)> kits = new();

        public void SetUniforms(Match match)
        {
            Color Paint(string hex)
            {
                ColorUtility.TryParseHtmlString("#"+hex,out Color color);
                return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            }
            foreach (var kit in kits)
            {
                if (match == null) { kit.mesh.colors = kit.original; continue; }
                Team team = kit.away ? match.Away : match.Home;
                Color primary = Paint(team.Primary), trim = Paint(team.Trim);
                Color shirt = kit.away ? Paint(White) : primary;
                var colors = (Color[])kit.original.Clone();
                foreach (var span in kit.spans)
                {
                    Color tint = span.part == Part.Helmet ? primary : span.part == Part.Trim ? trim : shirt;
                    for (int i=span.start; i<span.start+span.count; i++) colors[i] = tint;
                }
                kit.mesh.colors = colors;
            }
            for (int i=0; i<5; i++)
            {
                players[i].name = match == null ? "Offense" : match.Home.Offense[i];
                players[i+6].name = match == null ? "Defense" : match.Away.Defense[i];
            }
        }

        // Combine colored parts into a single draw. Team members share each rigid mesh.
        Mesh Bake(Transform joint, int first = -1)
        {
            var parts = new List<CombineInstance>();
            var colors = new List<Color>();
            var spans = new List<(int,int,Part)>();
            foreach (MeshFilter filter in joint.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh source = filter.sharedMesh;
                if (pending.TryGetValue(filter.transform,out Part role))
                {
                    spans.Add((colors.Count,source.vertexCount,role));
                    pending.Remove(filter.transform);
                }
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
            if (first == 0 || first == 6) kits.Add((mesh,first == 6,colors.ToArray(),spans));
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = uniforms;
            return mesh;
        }

        void BuildTeam(int first, int count, string shirt, string trim)
        {
            void Kit(Transform root, Part role, Vector3 pos, Vector3 size, PrimitiveType type = PrimitiveType.Cube)
            {
                pending[Shape(root,role == Part.Trim ? trim : shirt,pos,size,type)] = role;
            }
            var body = Pivot(null,"Pads and helmet",Vector3.zero);
            Kit(body,Part.Shirt,new Vector3(0,1.13f,0),new Vector3(.62f,.68f,.43f));
            Kit(body,Part.Shirt,new Vector3(0,1.39f,0),new Vector3(.94f,.38f,.59f),PrimitiveType.Sphere);
            Kit(body,Part.Trim,new Vector3(0,.86f,0),new Vector3(.65f,.16f,.46f));
            Shape(body,White,new Vector3(0,.94f,0),new Vector3(.65f,.055f,.47f));
            Shape(body,Navy,new Vector3(0,1.57f,0),new Vector3(.33f,.27f,.34f));
            Kit(body,Part.Helmet,new Vector3(0,1.79f,0),new Vector3(.57f,.55f,.61f),PrimitiveType.Sphere);
            Shape(body,White,new Vector3(0,1.80f,0),new Vector3(.09f,.56f,.62f),PrimitiveType.Sphere);
            Shape(body,"071A2C",new Vector3(0,1.78f,.21f),new Vector3(.49f,.24f,.25f),PrimitiveType.Sphere);
            Shape(body,"79C7DA",new Vector3(0,1.815f,.321f),new Vector3(.26f,.028f,.027f));
            Shape(body,White,new Vector3(0,1.65f,.31f),new Vector3(.41f,.035f,.06f));
            for (int side = -1; side <= 1; side += 2)
            {
                Shape(body,White,new Vector3(side*.19f,1.70f,.27f),new Vector3(.033f,.14f,.12f));
                Kit(body,Part.Trim,new Vector3(side*.26f,1.76f,0),new Vector3(.06f,.15f,.15f),PrimitiveType.Sphere);
                Shape(body,White,new Vector3(0,1.31f,side*.222f),new Vector3(.29f,.055f,.025f));
            }
            Bake(body,first);

            var arm = Pivot(null,"Sleeve and glove",Vector3.zero);
            Kit(arm,Part.Shirt,new Vector3(0,-.07f,0),new Vector3(.29f,.36f,.38f),PrimitiveType.Sphere);
            Shape(arm,White,new Vector3(0,-.19f,0),new Vector3(.225f,.055f,.27f));
            Shape(arm,Navy,new Vector3(0,-.32f,0),new Vector3(.18f,.24f,.19f));
            Shape(arm,Navy,new Vector3(0,-.40f,.12f),new Vector3(.175f,.18f,.32f));
            Shape(arm,White,new Vector3(0,-.40f,.30f),Vector3.one*.21f,PrimitiveType.Sphere);
            Bake(arm,first);

            var thigh = Pivot(null,"Thigh",Vector3.zero);
            Kit(thigh,Part.Trim,new Vector3(0,-.18f,0),new Vector3(.27f,.43f,.34f));
            Kit(thigh,Part.Shirt,new Vector3(0,-.345f,0),new Vector3(.275f,.055f,.345f));
            Bake(thigh,first);
            var shin = Pivot(null,"Sock and cleat",Vector3.zero);
            Shape(shin,White,new Vector3(0,-.16f,0),new Vector3(.185f,.34f,.21f));
            Kit(shin,Part.Shirt,new Vector3(0,-.09f,0),new Vector3(.195f,.06f,.22f));
            Shape(shin,Navy,new Vector3(0,-.365f,.055f),new Vector3(.23f,.15f,.39f));
            Bake(shin,first);

            for (int i = first; i < first+count; i++)
            {
                Transform root = players[i] = Pivot(null,shirt == Blue ? "Offense" : "Defense",Vector3.zero);
                Shape(root,"114735",new Vector3(0,.018f,0),new Vector3(1.15f,.023f,.72f),PrimitiveType.Sphere);
                torsos[i] = Object.Instantiate(body,root,false);
                for (int k = 0; k < 2; k++)
                {
                    int n = 2*i+k;
                    float sign = 2*k-1;
                    arms[n] = Object.Instantiate(arm,torsos[i],false);
                    arms[n].localPosition = new Vector3(sign*.411f,1.4f,0);
                    legs[n] = Object.Instantiate(thigh,root,false);
                    legs[n].localPosition = new Vector3(sign*.17f,.83f,0);
                    knees[n] = Object.Instantiate(shin,legs[n],false);
                    knees[n].localPosition = new Vector3(0,-.39f,0);
                }
            }
            foreach (var template in new[]{body,arm,thigh,shin}) Object.Destroy(template.gameObject);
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
            BuildTeam(0,6,Blue,White);
            BuildTeam(6,7,Red,Navy);
            ball = Pivot(null,"Football",Vector3.zero);
            Shape(ball,"CA5823",Vector3.zero,new Vector3(.32f,.32f,.57f),PrimitiveType.Sphere);
            for (int side = -1; side <= 1; side += 2)
                Shape(ball,White,new Vector3(0,0,side*.172f),new Vector3(.273f,.273f,.031f),PrimitiveType.Sphere);
            for (int i = -2; i <= 2; i++)
                Shape(ball,White,new Vector3(0,.158f,i*.033f),new Vector3(.08f,.014f,.012f));
            Bake(ball);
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
            if (routeMesh != null) Object.Destroy(routeMesh);
            foreach (Transform child in art) Object.Destroy(child.gameObject);
            var routes = Pivot(art,"Routes",Vector3.zero);
            Stripe(art, Blue, 0, game.Drive.Spot, Game.Side*2,.18f,.026f);
            Stripe(art, "FFDA39", 0, game.Drive.Marker, Game.Side*2,.24f,.029f);
            for (int i = 0; i < 5; i++)
            {
                var points = game.Routes[i].Points;
                for (int j = 1; j < points.Count; j++)
                {
                    Vector3 a = World(points[j-1],.06f+i*.021f), b = World(points[j],a.y);
                    Vector3 delta = b-a;
                    if (delta.sqrMagnitude < .001f) continue;
                    RouteStroke(routes,Ink[i],a,b);
                    if (j == points.Count-1)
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
            for (int i = 0; i < 13; i++)
            {
                bool trench = i == 5 || i == 12;
                Vector3 pos = trench ? World(game.Trench(i == 12))
                    : World(i < 5 ? game.Receivers[i] : game.Defense.Players[i-6]);
                var t = players[i];
                float distance = Vector3.Distance(pos,t.position);
                t.position = pos;
                if (trench) t.rotation = Quaternion.Euler(0,i == 5 ? 0 : 180,0);
                else t.rotation = Quaternion.LookRotation(World(i < 5 ? game.Facing[i] : game.Defense.Backs[i-6].Facing));
                V velocity = trench ? V.Zero : i < 5 ? game.Velocities[i] : game.Defense.Backs[i-6].Velocity;
                float pace = Mathf.Clamp01(velocity.Length()/7.6f);
                if (game.State != Phase.Ready && !trench)
                    stride[i] += distance * Mathf.Lerp(5.6f,2.35f,pace) *
                        (Vector3.Dot(t.forward,World(velocity)) < 0 ? -1 : 1);
                float cycle = stride[i]+i;
                if (Realism)
                    PosePlayer(i,cycle,pace,trench,i == game.Throw.Target && (game.State == Phase.Flight || game.State == Phase.Run),
                        game.SecondsFromArrival,World(game.QB)-pos);
                else Pose(i,pace,cycle,trench,i == game.Throw.Target && game.State == Phase.Run);
            }
            bool flying = game.State == Phase.Flight;
            ball.gameObject.SetActive(flying || game.State == Phase.Run);
            int target = game.Throw.Target;
            if (flying)
            {
                ball.position = World(game.Ball,game.Height);
                if (Realism) GuideCatch(game.SecondsFromArrival);
                Vector3 travel = World(game.Ball-game.QB,game.Height-2);
                if (travel.sqrMagnitude > .00001f)
                    ball.rotation = Quaternion.LookRotation(travel)*Quaternion.Euler(0,0,(float)game.Time*920);
            }
            else if (game.State == Phase.Run && Realism) Carry(target);
            else if (game.State == Phase.Run)
            {
                ball.position = torsos[target].TransformPoint(new Vector3(-.34f,1.18f,.31f));
                ball.rotation = torsos[target].rotation*Quaternion.Euler(-28,0,0);
            }
            halo.gameObject.SetActive(target >= 0);
            if (target >= 0) halo.position = World(game.Receivers[target],.045f);
        }

        void Pose(int i, float pace, float cycle, bool trench, bool hasBall)
        {
            float bob = .048f*pace*Mathf.Abs(Mathf.Sin(cycle));
            torsos[i].localPosition = new Vector3(0,bob,trench ? -.26f : -.11f*pace);
            torsos[i].localRotation = Quaternion.Euler(trench ? 15 : 9*pace,6*pace*Mathf.Sin(cycle),0);
            for (int k = 0; k < 2; k++)
            {
                int n = i*2+k;
                float swing = Mathf.Sin(cycle)*(1-2*k)*pace;
                float lift = Mathf.Max(0,Mathf.Cos(cycle)*(1-2*k))*pace;
                legs[n].localRotation = Quaternion.Euler(36*swing-8*pace,0,0);
                knees[n].localRotation = Quaternion.Euler(8*pace+43*lift,0,0);
                bool carrying = hasBall && k == 0;
                arms[n].localRotation = carrying ? Quaternion.Euler(-14,20,0) :
                    Quaternion.Euler(trench ? -65 : -34*swing-9*pace,0,0);
            }
        }

        // The camera represents slot 0. Reuse the drive's six blue and seven red actors.
        static int ReplaySlot(int p) => p <= 6 ? p-1 : p <= 10 ? p+6 : p <= 17 ? p-5 : p-1;
        static bool ReplayLineman(int p) => p >= 6 && p <= 14;

        public void ReplayActive(bool active)
        {
            if (active && players[13] == null)
            {
                BuildTeam(13,4,Blue,White);
                BuildTeam(17,4,Red,Navy);
            }
            // Restore shared actors to full height when leaving replay.
            Vector3 lineScale = active ? new Vector3(1,.94f,1) : Vector3.one;
            for (int p=1; p<22; p++)
                if (ReplayLineman(p)) players[ReplaySlot(p)].localScale = lineScale;
            for (int i=13; i<21; i++) players[i].gameObject.SetActive(active);
            art.gameObject.SetActive(false);
            halo.gameObject.SetActive(false);
            ball.gameObject.SetActive(false);
        }

        public void Replay(ReplayClip clip, float time)
        {
            for (int p=1; p<22; p++)
            {
                int i = ReplaySlot(p);
                V v = (clip.At(p,time+.07f)-clip.At(p,time-.07f))/.14f;
                bool line = ReplayLineman(p);
                players[i].position = World(clip.At(p,time));
                Vector3 forward = p <= 10 ? Vector3.forward : Vector3.back;
                players[i].rotation = Quaternion.LookRotation(line || v.LengthSquared()<.25f ? forward : World(v));
                if (Realism)
                    PosePlayer(i,time*16+i,Mathf.Clamp01(v.Length()/7.6f),line,p==clip.target,
                        time-clip.caught,World(clip.At(0,clip.release))-players[i].position);
                else Pose(i,Mathf.Clamp01(v.Length()/7.6f),time*16+i,line,p==clip.target && time>=clip.caught);
            }
            ball.gameObject.SetActive(time>=clip.release);
            if (time < clip.release) return;
            if (time >= clip.caught)
            {
                if (Realism) { Carry(ReplaySlot(clip.target)); return; }
                var receiver = torsos[ReplaySlot(clip.target)];
                ball.position = receiver.TransformPoint(new Vector3(-.34f,1.18f,.31f));
                ball.rotation = receiver.rotation*Quaternion.Euler(-28,0,0);
                return;
            }
            float duration = clip.caught-clip.release;
            float u = (time-clip.release)/duration;
            Vector3 start = World(clip.At(0,clip.release),2.1f)+new Vector3(.32f,0,.45f);
            Vector3 end = World(clip.At(clip.target,clip.caught),1.4f);
            float rise = 5.36f*duration*duration;
            ball.position = Vector3.Lerp(start,end,u)+Vector3.up*(rise*u*(1-u));
            if (Realism) GuideCatch(time-clip.caught);
            ball.rotation = Quaternion.LookRotation(end-start+Vector3.up*(rise*(1-2*u))) *
                            Quaternion.Euler(0,0,time*920);
        }
    }
}
