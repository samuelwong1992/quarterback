using System.Collections.Generic;
using UnityEngine;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    // All geometry is built in yards. Only the actors and the pre-snap overlay move.
    sealed class Field
    {
        public static readonly string[] Ink = { "FFDC54", "57FFFF", "FF90DC", "B1FF66", "FFAB53" };
        const string White = "F0FFFF", Blue = "1675FF", Red = "F74736", Navy = "102944";
        readonly Transform[] players = new Transform[13];
        readonly Transform[] legs = new Transform[26];
        readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
        readonly Shader shader = Resources.Load<Shader>("Gridiron");
        readonly Transform art, ball, halo;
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
                for (int i = 0; i < 12; i++)
                {
                    string band = i % 4 == 0 ? "3D6784" : Navy;
                    Shape(field, band, new Vector3(side*(32+i),i*.65f,50), new Vector3(1,.85f,150));
                    Shape(field, band, new Vector3(0,i*.65f,50+side*(65+i)), new Vector3(88,.85f,1));
                }
            }
            Batch(field);
            for (int i = 0; i < players.Length; i++)
            {
                Transform t = players[i] = new GameObject(i < 6 ? "Offense" : "Defense").transform;
                string shirt = i < 6 ? Blue : Red;
                Shape(t, "114735", new Vector3(0,.015f,0), new Vector3(1,.025f,.65f), PrimitiveType.Sphere);
                Shape(t, shirt, new Vector3(0,1.15f,0), new Vector3(.68f,.8f,.43f));
                Shape(t, White, new Vector3(0,.83f,0), new Vector3(.62f,.13f,.46f));
                Shape(t, shirt, new Vector3(0,1.76f,0), Vector3.one*.55f, PrimitiveType.Sphere);
                Shape(t, i < 6 ? White : Navy, new Vector3(0,1.74f,-.22f), new Vector3(.36f,.12f,.11f));
                for (int k = 0; k < 2; k++)
                {
                    float sign = 2*k-1;
                    Shape(t, shirt, new Vector3(sign*.4f,1.26f,0), new Vector3(.18f,.52f,.35f));
                    legs[i*2+k] = Shape(t, i < 6 ? White : Navy, new Vector3(sign*.17f,.42f,0), new Vector3(.24f,.8f,.3f));
                }
            }
            ball = Shape(null,"FF972C",Vector3.zero,new Vector3(.32f,.32f,.57f),PrimitiveType.Sphere);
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

        public void Align(Game game)
        {
            foreach (Transform child in art) Object.Destroy(child.gameObject);
            Stripe(art, Blue, 0, game.Drive.Spot, Game.Side*2,.18f,.026f);
            Stripe(art, "FFDA39", 0, game.Drive.Marker, Game.Side*2,.24f,.029f);
            for (int i = 0; i < 5; i++)
            {
                var points = game.Routes[i].Points;
                for (int j = 1; j < points.Count; j++)
                {
                    Vector3 a = World(points[j-1],.06f+i*.006f), b = World(points[j],a.y);
                    Vector3 delta = b-a;
                    if (delta.sqrMagnitude < .001f) continue;
                    Shape(art, Ink[i], (a+b)/2, new Vector3(.26f,.03f,delta.magnitude)).rotation = Quaternion.LookRotation(delta);
                    if (j == points.Count-1)
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            Vector3 tail = Quaternion.Euler(0,sign*32,0)*delta.normalized;
                            Shape(art, Ink[i], b-tail*.8f, new Vector3(.26f,.035f,1.6f)).rotation = Quaternion.LookRotation(tail);
                        }
                }
            }
        }

        public void Show(Game game)
        {
            art.gameObject.SetActive(game.State == Phase.Ready);
            for (int i = 0; i < players.Length; i++)
            {
                bool trench = i == 5 || i == 12;
                Vector3 pos = trench ? World(game.Trench(i == 12))
                    : World(i < 5 ? game.Receivers[i] : game.Defense.Players[i-6]);
                var t = players[i];
                bool moving = (pos-t.position).sqrMagnitude > .00001f && game.State != Phase.Ready;
                t.position = pos;
                if (!trench) t.rotation = Quaternion.LookRotation(World(i < 5 ? game.Facing[i] : game.Defense.Backs[i-6].Facing));
                float angle = moving ? 32*Mathf.Sin((float)game.Time*17+i) : 0;
                legs[i*2].localRotation = Quaternion.Euler(angle,0,0);
                legs[i*2+1].localRotation = Quaternion.Euler(-angle,0,0);
            }
            bool flying = game.State == Phase.Flight;
            ball.gameObject.SetActive(flying || game.State == Phase.Run);
            ball.position = World(game.Ball,game.Height) + (flying ? Vector3.zero : Vector3.left*.5f);
            int target = game.Throw.Target;
            halo.gameObject.SetActive(target >= 0);
            if (target >= 0) halo.position = World(game.Receivers[target],.045f);
        }
    }
}
