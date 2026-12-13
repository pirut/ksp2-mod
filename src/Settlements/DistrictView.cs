using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Farbound
{
    // One draw mesh per nearby site. No colliders, joints, rigidbodies or additional
    // vessels. Physical load-bearing sections still belong to the host craft.
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class DistrictView : MonoBehaviour
    {
        private readonly Dictionary<uint, View> views = new Dictionary<uint, View>();
        private readonly List<uint> stale = new List<uint>();
        private float refresh;
        private SettlementNetwork network;
        private Material material;
        private Texture2D paint;
        private bool disabled;

        private static readonly Color[] Palette =
        {
            new Color32(231,237,235,255), new Color32(31,46,60,255), new Color32(90,108,123,255),
            new Color32(23,166,161,255), new Color32(249,169,55,255), new Color32(122,218,244,255),
            new Color32(84,169,105,255), new Color32(39,68,132,255)
        };

        private sealed class View
        {
            internal Part Part;
            internal SitePlan Plan;
            internal Settlement Site;
            internal GameObject Root;
            internal Mesh Mesh;
            internal float Created;
            internal double Altitude;

            internal void Remove()
            {
                if (Root != null) { Root.SetActive(false); Object.Destroy(Root); }
                if (Mesh != null) Object.Destroy(Mesh);
            }

            internal void Follow()
            {
                if (Part == null || Root == null || Part.vessel == null || !Part.vessel.loaded || !Site.Online ||
                    Part.vessel.mainBody == null || Part.vessel.mainBody.bodyName != Site.Body || MapView.MapIsEnabled)
                {
                    if (Root != null && Root.activeSelf) Root.SetActive(false);
                    return;
                }
                var t = Root.transform;
                if (Site.Orbital) t.SetPositionAndRotation(Part.transform.position, Part.transform.rotation);
                else
                {
                    var body = Part.vessel.mainBody;
                    var origin = body.GetWorldSurfacePosition(Site.Latitude, Site.Longitude, Altitude);
                    Vector3 up = (Vector3)(origin - body.position).normalized;
                    Vector3 north = (Vector3)(body.GetWorldSurfacePosition(Math.Min(90, Site.Latitude + .01),
                        Site.Longitude, Altitude) - origin);
                    north = Vector3.ProjectOnPlane(north, up);
                    if (north.sqrMagnitude < 1e-8f) north = Vector3.ProjectOnPlane(Vector3.forward, up);
                    if (north.sqrMagnitude < 1e-8f) north = Vector3.ProjectOnPlane(Vector3.right, up);
                    // Local +X follows increasing longitude in the body's rotating frame.
                    Vector3 east = (Vector3)(body.GetWorldSurfacePosition(Site.Latitude,
                        Site.Longitude + .01, Altitude) - origin);
                    var rotation = Quaternion.LookRotation(north, up);
                    t.SetPositionAndRotation((Vector3)origin, rotation);
                    bool flip = Vector3.Dot(rotation * Vector3.right, east) < 0;
                    t.localScale = new Vector3(flip ? -1 : 1, 1, 1);
                }
                float growth = Mathf.SmoothStep(.05f, 1, (Time.time - Created) / 2.4f);
                t.localScale = new Vector3(t.localScale.x, growth, 1);
                if (!Root.activeSelf) Root.SetActive(true);
            }
        }

        private bool Prepare()
        {
            if (material != null) return true;
            var shader = Shader.Find("KSP/Diffuse") ?? Shader.Find("Standard");
            if (shader == null) return false;
            paint = new Texture2D(Palette.Length, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            paint.SetPixels(Palette);
            paint.Apply(false, true);
            material = new Material(shader) { mainTexture = paint };
            return true;
        }

        private void LateUpdate()
        {
            if (disabled) return;
            try
            {
                var game = SettlementScenario.Current;
                if (game == null || game.Data != network || LunaRelay.GuestMode || !FlightGlobals.ready)
                {
                    Clear();
                    network = game == null ? null : game.Data;
                    refresh = 0;
                    return;
                }
                if (Time.realtimeSinceStartup >= refresh)
                {
                    refresh = Time.realtimeSinceStartup + .5f;
                    Sync(game);
                }
                foreach (var view in views.Values) view.Follow();
            }
            catch (Exception ex)
            {
                disabled = true;
                Clear();
                Debug.LogWarning("[Farbound] District visuals stopped for this flight. " + ex);
            }
        }

        private void Sync(SettlementScenario game)
        {
            stale.Clear();
            stale.AddRange(views.Keys);
            foreach (var site in network.Sites)
            {
                var anchor = game.Anchor(site);
                if (anchor == null || !anchor.loaded || anchor.mainBody == null || !Prepare()) continue;
                var part = anchor.parts.Find(p => p != null && p.persistentId == site.Core);
                if (part == null) continue;
                stale.Remove(site.Core);
                View old;
                if (views.TryGetValue(site.Core, out old))
                {
                    if (old.Part == part && old.Plan == site.Plan && old.Root != null) continue;
                    old.Remove();
                    views.Remove(site.Core);
                }
                var body = anchor.mainBody;
                double alt = site.Orbital ? 0 : body.TerrainAltitude(site.Latitude, site.Longitude, true);
                if (!YardMath.Finite(alt)) continue;
                var view = new View { Part = part, Plan = site.Plan, Site = site, Altitude = alt, Created = Time.time };
                views[site.Core] = view;
                view.Mesh = new Buildings().Build(site, body, alt);
                view.Root = new GameObject("Farbound district") { layer = part.gameObject.layer };
                view.Root.AddComponent<MeshFilter>().sharedMesh = view.Mesh;
                view.Root.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            foreach (uint key in stale) { views[key].Remove(); views.Remove(key); }
        }

        private void Clear()
        {
            foreach (var view in views.Values) view.Remove();
            views.Clear();
        }

        private void OnDestroy()
        {
            Clear();
            if (material != null) Destroy(material);
            if (paint != null) Destroy(paint);
        }

        private sealed class Buildings
        {
            private readonly List<Vector3> points = new List<Vector3>();
            private readonly List<int> triangles = new List<int>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private const int Hull = 0, Black = 1, Steel = 2, Teal = 3, Gold = 4, Glass = 5, Leaf = 6, Solar = 7;
            private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
            {
                int k = points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                for (int i = 0; i < 4; ++i) uv.Add(new Vector2((color + .5f) / Palette.Length, .5f));
                triangles.Add(k); triangles.Add(k + 1); triangles.Add(k + 2);
                triangles.Add(k); triangles.Add(k + 2); triangles.Add(k + 3);
            }

            private void Box(Vector3 p, float w, float h, float l, int color, Quaternion q)
            {
                Vector3 x = q * X * (.5f*w), y = q * Y * (.5f*h), z = q * Z * (.5f*l);
                Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,color);
                Face(p+x-y-z,p-x-y-z,p-x+y-z,p+x+y-z,color);
                Face(p+x-y+z,p+x-y-z,p+x+y-z,p+x+y+z,color);
                Face(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,color);
                Face(p-x+y+z,p+x+y+z,p+x+y-z,p-x+y-z,color);
                Face(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,color);
            }
            private void Box(Vector3 p, float w, float h, float l, int color)
            {
                Box(p,w,h,l,color,Quaternion.identity);
            }

            private void Band(Vector3 p, float bottom, float top, float height, int color, bool rib = false)
            {
                for (int j = 0; j < 16; j++)
                {
                    Vector3 start = Quaternion.AngleAxis(j * 22.5f, Y) * Z;
                    Vector3 end = Quaternion.AngleAxis((j + 1) * 22.5f, Y) * Z;
                    Face(p+bottom*start,p+bottom*end,p+top*end+height*Y,p+top*start+height*Y,
                        rib && j % 4 == 0 ? Steel : color);
                }
            }

            private void Habitat(Vector3 p, int trim)
            {
                Band(p,3.5f,4,.8f,Steel);
                Band(p+Y*.8f,4,4,1.1f,trim);
                Band(p+Y*1.9f,4,4,.8f,Glass,true);
                Band(p+Y*2.7f,4,3.8f,.8f,Hull,true);
                Band(p+Y*3.5f,3.8f,3.2f,.8f,Hull,true);
                Band(p+Y*4.3f,3.2f,1.8f,.7f,Hull,true);
                Band(p+Y*5,1.8f,0,.15f,trim);
            }

            private void Connection(Vector3 a, Vector3 b, bool orbital)
            {
                Vector3 delta = b-a, mid = (a+b)*.5f;
                var q = Quaternion.LookRotation(delta, Y);
                Box(mid, 2.8f, .36f, delta.magnitude, Black, q);
                foreach (float side in new[] { -1.27f, 1.27f })
                    Box(mid+q*(side*X+.22f*Y),.18f,.18f,delta.magnitude, orbital ? Teal : Gold,q);
                if (orbital) Box(mid-Y*.7f,1.6f,1.1f,delta.magnitude,Hull,q);
            }

            private void Module(Vector3 p, Block kind, bool orbit)
            {
                if (kind == Block.Hearth)
                {
                    // A folded shelter occupies a diagonal service bay clear of all four access lanes.
                    var shelter = p+new Vector3(7,0,7);
                    Connection(p,shelter,orbit);
                    Habitat(shelter,Gold);
                    return;
                }
                Box(p,kind == Block.Link ? 3 : 7,.45f,kind == Block.Link ? 3 : 7,Steel);
                p += Y*.22f;
                switch (kind)
                {
                    case Block.Link: break;
                    case Block.Quarters: Habitat(p,Teal); break;
                    case Block.Garden: Habitat(p,Leaf); break;
                    case Block.Nursery: Habitat(p,Glass); break;
                    case Block.Array:
                        Box(p+Y*1.55f,.6f,3.1f,.6f,Steel);
                        for (int x=-2; x<=2; ++x)
                            for (int z=-1; z<=1; ++z)
                                Box(p+Y*3.1f+X*x*2.25f+Z*z*2.9f,2.15f,.18f,2.8f,Solar);
                        break;
                    case Block.Turbine:
                        Band(p,.65f,.32f,10,Hull);
                        Box(p+10*Y,1.2f,1.2f,2,Gold);
                        for (int j=0; j<3; j++)
                        {
                            var q = Quaternion.AngleAxis(j*120+15,Z);
                            Box(p+Y*10+Z*1.2f+q*Y*2.6f,.45f,5,.22f,Hull,q);
                        }
                        break;
                    case Block.Scanner:
                        Band(p,1.2f,.6f,4,Teal);
                        Band(p+Y*4,.6f,3.4f,1.7f,Hull);
                        Band(p+Y*5.7f,3.4f,.65f,-1.45f,Steel);
                        Box(p+Y*5.3f,.21f,3,.21f,Gold);
                        break;
                    case Block.Port:
                        foreach (int d in new[] {-1,1}) Box(p+Y*5+X*3*d,.7f,10,.7f,Gold);
                        Box(p+Y*9.8f,7,.6f,.7f,Black);
                        Box(p+Y*8.5f,4.6f,2,3.4f,Hull);
                        Box(p+Y*8.75f,4.7f,.8f,3.5f,Glass);
                        break;
                    default:
                        int stripe = kind==Block.Bore ? Gold : kind==Block.Silo ? Glass : kind==Block.Refinery ? Teal : Black;
                        for (int i=0; i<3; i++)
                        {
                            var foot = p + Quaternion.AngleAxis(120*i,Y)*Z*2.2f;
                            float h = kind==Block.Silo ? 5 : 4+i*1.5f;
                            Band(foot,1.55f,1.55f,h,Hull);
                            Band(foot+h*Y,1.55f,1.55f,.75f,stripe);
                            Band(foot+(h+.75f)*Y,1.55f,0,.55f,Steel);
                        }
                        break;
                }
            }

            private static Vector3 Place(Settlement s, CelestialBody body, double origin, double x, double z)
            {
                if (s.Orbital) return new Vector3((float)x,0,(float)z);
                double d = Math.Sqrt(x*x+z*z);
                double y = .28;
                if (d > 0)
                {
                    YardMath.Offset(s.Latitude,s.Longitude,Math.Atan2(x,z)*180/Math.PI,d,body.Radius,
                        out double lat,out double lon);
                    double h = body.TerrainAltitude(lat,lon,true);
                    if (YardMath.Finite(h)) y += h-origin-d*d/(2*body.Radius);
                }
                return new Vector3((float)x,(float)y,(float)z);
            }

            internal Mesh Build(Settlement site, CelestialBody body, double alt)
            {
                var plan = site.Plan;
                var pos = new Vector3[SitePlan.Size];
                for (int i = 0; i < SitePlan.Size; ++i)
                {
                    if (plan[i] == Block.Empty) continue;
                    var p = pos[i] = Place(site,body,alt,SitePlan.East(i)*SitePlan.Pitch,SitePlan.North(i)*SitePlan.Pitch);
                    Module(p,plan[i],site.Orbital);
                    if (i%SitePlan.Width>0 && plan[i-1]!=Block.Empty) Connection(p,pos[i-1],site.Orbital);
                    if (i>=SitePlan.Width && plan[i-SitePlan.Width]!=Block.Empty) Connection(p,pos[i-SitePlan.Width],site.Orbital);
                }
                if (!site.Orbital && plan.Port >= 0)
                {
                    double r = plan.Heading*Math.PI/180;
                    var p = Place(site,body,alt,Math.Sin(r)*SitePlan.Apron,Math.Cos(r)*SitePlan.Apron);
                    for (int i=0; i<16; i++)
                    {
                        var q=Quaternion.AngleAxis(i*22.5f,Y);
                        Box(p+q*Z*18,5,.1f,1.4f,i%4==0 ? Gold : Hull,q);
                    }
                }
                var mesh = new Mesh { name = "Farbound district" };
                if (points.Count > 65534) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(points); mesh.SetTriangles(triangles,0); mesh.SetUVs(0,uv);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
