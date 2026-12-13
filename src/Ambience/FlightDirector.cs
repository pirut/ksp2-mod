using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Farbound
{
    // Apply poses only for the relevant render passes. The stock camera keeps
    // its target, mode, orbital parameters, distance and input preferences.
    internal sealed class FlightDirector
    {
        private const string Lock = "Farbound.FlightDirector";
        private readonly ShotPath path = new ShotPath();
        private readonly ShotTimer timer = new ShotTimer();
        private readonly RenderPass[] passes = new RenderPass[8];
        private Shot shot;
        private Vessel subject;
        private FlightCamera stock;
        private Quaternion basis;
        private bool chase, capturePending;
        private float speed = 12, degrees = 22, interval = 4;
        private int generation, lastRender = -1;
        private string folder, message;
        internal bool Active { get; private set; }

        private struct RenderPass
        {
            internal Camera Camera;
            internal Vector3 Position;
            internal Quaternion Rotation;
            internal float Fov;

            internal void Restore()
            {
                Camera cam = Camera;
                Camera = null;
                if (cam == null) return;
                cam.transform.SetPositionAndRotation(Position, Rotation);
                cam.fieldOfView = Fov;
            }
        }

        private Quaternion Reference
        {
            get
            {
                if (!chase || subject.ReferenceTransform == null) return basis;
                Transform t = subject.ReferenceTransform;
                return Quaternion.LookRotation(t.up, -t.forward);
            }
        }

        private bool Valid
        {
            get
            {
                return Active && subject != null && subject == FlightGlobals.ActiveVessel &&
                    subject.loaded && !subject.packed && stock != null && stock == FlightCamera.fetch &&
                    stock.mainCamera != null && FlightStudio.Exterior && !FlightDriver.Pause &&
                    Application.isFocused && Time.timeScale > 0;
            }
        }

        private void Begin(bool follow)
        {
            if (Active) return;
            Vessel vessel = FlightGlobals.ActiveVessel;
            FlightCamera camera = FlightCamera.fetch;
            if (vessel == null || !vessel.loaded || vessel.packed || camera == null ||
                camera.mainCamera == null || !FlightStudio.Exterior || FlightDriver.Pause ||
                !Application.isFocused || (follow && vessel.ReferenceTransform == null))
            {
                message = "Use an active vessel in exterior view at normal speed.";
                return;
            }
            try
            {
                subject = vessel;
                stock = camera;
                chase = follow;
                Camera main = camera.mainCamera;
                basis = main.transform.rotation;
                Vector3 offset = Quaternion.Inverse(basis) * (main.transform.position - (Vector3)vessel.GetWorldPos3D());
                if (follow)
                {
                    float range = Mathf.Clamp(vessel.vesselSize.magnitude * 1.8f, 12, 600);
                    offset = new Vector3(0, .12f * range, -range);
                }
                shot = new Shot { X = offset.x, Y = offset.y, Z = offset.z, Pitch = follow ? 6.84f : 0, Fov = main.fieldOfView };
                shot.Clamp();
                message = "";
                Active = true;
                InputLockManager.SetControlLock(ControlTypes.CAMERACONTROLS |
                    ControlTypes.TWEAKABLES_ANYCONTROL | ControlTypes.TARGETING, Lock);
                Camera.onPreCull += Apply;
                Camera.onPostRender += Restore;
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void CancelTake()
        {
            generation++;
            capturePending = false;
            if (timer.Active) message = "Take canceled. Saved frames remain on disk.";
            timer.Cancel();
        }

        internal void Stop()
        {
            if (!Active) return;
            Active = false;
            Camera.onPreCull -= Apply;
            Camera.onPostRender -= Restore;
            CancelTake();
            path.Clear();
            subject = null;
            stock = null;
            try { RestoreAll(); }
            finally { InputLockManager.RemoveControlLock(Lock); }
        }

        private void Fail(Exception error)
        {
            Stop();
            message = "Camera stopped. See KSP.log.";
            Debug.LogWarning("[Farbound] Camera stopped. " + error.Message);
        }

        private void RestoreAll()
        {
            for (int i = 0; i < passes.Length; ++i)
                if (passes[i].Camera != null) passes[i].Restore();
        }

        private void Restore(Camera cam)
        {
            if (cam == null) return;
            for (int i = 0; i < passes.Length; ++i)
                if (passes[i].Camera == cam) { passes[i].Restore(); return; }
        }

        private void Apply(Camera cam)
        {
            if (!Valid || cam == null || cam.orthographic) return;
            try
            {
                bool local = cam == stock.mainCamera;
                Camera[] localCameras = stock.cameras;
                if (!local && localCameras != null)
                    for (int i = 0; i < localCameras.Length; ++i)
                        if (localCameras[i] == cam) { local = true; break; }
                ScaledCamera scaled = ScaledCamera.Instance;
                bool distant = scaled != null && cam == scaled.cam;
                bool stars = scaled != null && cam == scaled.galaxyCamera;
                if (!local && !distant && !stars) return;
                if (cam == stock.mainCamera) lastRender = Time.frameCount;
                int slot = -1;
                for (int i = 0; i < passes.Length; ++i)
                {
                    if (passes[i].Camera == cam) return;
                    if (slot < 0 && passes[i].Camera == null) slot = i;
                }
                if (slot < 0) return;
                Transform t = cam.transform;
                passes[slot] = new RenderPass
                {
                    Camera = cam, Position = t.position, Rotation = t.rotation, Fov = cam.fieldOfView
                };
                Quaternion frame = Reference;
                Quaternion eye = frame * Quaternion.Euler(shot.Pitch, shot.Yaw, shot.Roll);
                if (stars)
                    t.rotation = eye * Quaternion.Inverse(stock.mainCamera.transform.rotation) * t.rotation;
                else
                {
                    Vector3 offset = frame * new Vector3(shot.X, shot.Y, shot.Z);
                    Vector3d position = subject.GetWorldPos3D() + (Vector3d)offset;
                    t.SetPositionAndRotation((Vector3)(distant ? ScaledSpace.LocalToScaledSpace(position) : position), eye);
                }
                cam.fieldOfView = shot.Fov;
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void BeginTake(bool play, bool capture)
        {
            if (!Valid || timer.Active || (play && path.Count < 2)) return;
            folder = null;
            message = "";
            timer.Begin(Time.unscaledTime, play ? interval * (path.Count - 1) : 0, capture);
            if (play) shot = path.Sample(0);
        }

        internal void Update(MonoBehaviour host)
        {
            if (!Active) return;
            try
            {
                // Covers a rendering pass interrupted before onPostRender.
                RestoreAll();
                if (!Valid || Input.GetKeyDown(KeyCode.Escape)) { Stop(); return; }
                if (!timer.Active) return;
                float now = Time.unscaledTime;
                if (timer.Duration > 0) shot = path.Sample(timer.Progress(now));
                timer.CheckEnd(now);
                if (!timer.Active) { message = "Playback complete"; return; }
                if (!capturePending && timer.Due(now))
                {
                    capturePending = true;
                    host.StartCoroutine(Capture(generation));
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        private IEnumerator Capture(int token)
        {
            yield return new WaitForEndOfFrame();
            if (!Active || generation != token) yield break;
            Texture2D image = null;
            try
            {
                if (!Valid || !timer.Active || lastRender != Time.frameCount)
                    throw new InvalidOperationException("Flight camera did not render.");
                if (Screen.width <= 0 || Screen.height <= 0 || (long)Screen.width * Screen.height > 16777216)
                    throw new InvalidOperationException("Capture requires a screen of up to 16 megapixels.");
                image = ScreenCapture.CaptureScreenshotAsTexture();
                if (image == null) throw new InvalidOperationException("No game frame.");
                byte[] png = image.EncodeToPNG();
                if (png == null || png.Length == 0) throw new InvalidOperationException("Empty frame.");
                if (folder == null)
                {
                    string name = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    folder = Path.Combine(KSPUtil.ApplicationRootPath, "Screenshots", "Farbound", name);
                    Directory.CreateDirectory(folder);
                }
                string pathName = Path.Combine(folder, "Frame-" + (timer.Saved + 1).ToString("D3") + ".png");
                using (var file = new FileStream(pathName, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    file.Write(png, 0, png.Length);
                timer.Commit(Time.unscaledTime);
                if (!timer.Active)
                    message = "Saved " + timer.Saved + " PNG to Screenshots/Farbound/" + Path.GetFileName(folder);
            }
            catch (Exception ex)
            {
                timer.Cancel();
                message = "Capture stopped. Check KSP.log and free disk space.";
                Debug.LogWarning("[Farbound] Frame capture stopped. " + ex.Message);
            }
            finally
            {
                if (image != null) UnityEngine.Object.Destroy(image);
                capturePending = false;
            }
        }

        private static float Pair(string minus, string plus)
        {
            bool down = GUILayout.RepeatButton(minus), up = GUILayout.RepeatButton(plus);
            return down == up ? 0 : up ? 1 : -1;
        }

        private static float Slider(string name, float value, float low, float high, string unit)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name + "  " + value.ToString("0.0") + unit, GUILayout.Width(165));
            float next = GUILayout.HorizontalSlider(value, low, high);
            GUILayout.EndHorizontal();
            return next;
        }

        private void Move()
        {
            speed = Slider("Travel", speed, .5f, 100, " m/s");
            degrees = Slider("Turn", degrees, 2, 90, "°/s");
            shot.Fov = Slider("Field of view", shot.Fov, 20, 110, "°");
            GUILayout.BeginHorizontal();
            float x = Pair("Left", "Right"), y = Pair("Drop", "Rise"), z = Pair("Back", "Dolly in");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            float yaw = Pair("Pan L", "Pan R"), tilt = Pair("Tilt up", "Tilt down"), roll = Pair("Roll L", "Roll R");
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint)
            {
                float dt = Mathf.Min(.08f, Time.unscaledDeltaTime);
                shot.Yaw += yaw * dt * degrees;
                shot.Pitch += tilt * dt * degrees;
                shot.Roll -= roll * dt * degrees;
                Vector3 step = Quaternion.Euler(shot.Pitch, shot.Yaw, shot.Roll) * new Vector3(x, y, z) * (speed * dt);
                shot.X += step.x;
                shot.Y += step.y;
                shot.Z += step.z;
                shot.Clamp();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Face vessel"))
            {
                Vector3 gaze = new Vector3(-shot.X, -shot.Y, -shot.Z);
                if (gaze.sqrMagnitude > .01f)
                {
                    Vector3 angle = Quaternion.LookRotation(gaze, Mathf.Abs(gaze.normalized.y) < .99f ?
                        Vector3.up : Vector3.forward).eulerAngles;
                    shot.Pitch = angle.x; shot.Yaw = angle.y; shot.Roll = angle.z;
                }
            }
            if (path.Count < ShotPath.Max && GUILayout.Button("Mark pose")) path.Mark(shot);
            if (path.Count > 0)
            {
                if (GUILayout.Button("Undo mark")) path.Undo();
            }
            else if (GUILayout.Button("Build arc pass"))
            {
                float distance = Mathf.Clamp(subject.vesselSize.magnitude * 1.8f, 15, 600);
                path.Arc(distance, shot.Fov);
                shot = path.Sample(0);
            }
            GUILayout.EndHorizontal();
        }

        internal void Draw()
        {
            if (!Active)
            {
                GUILayout.Label("Choose a free camera relative to the vessel or follow the direction of its control point. Flight continues normally.");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Start free camera")) Begin(false);
                if (GUILayout.Button("Start chase camera")) Begin(true);
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label((chase ? "CHASE" : "FREE") + "     " + path.Count + " / " + ShotPath.Max + " poses");
                if (GUILayout.Button("Return to stock camera")) Stop();
                GUILayout.EndHorizontal();
                if (!Active) return;
                if (timer.Active)
                {
                    float remaining = timer.Start - Time.unscaledTime;
                    GUILayout.Label(remaining > 0 ? "Starting in " + Mathf.CeilToInt(remaining) + " s" :
                        (timer.Frames > 0 ? "Frames saved   " + timer.Saved + " / " + timer.Frames : "Playing camera path"));
                    if (GUILayout.Button("Stop take")) CancelTake();
                }
                else
                {
                    Move();
                    if (path.Count >= 2) interval = Slider("Per move", interval, 1.5f, 20, " s");
                    GUILayout.Label("3 s lead-in. F2 hides the UI. PNG captures include visible game panels. Sequences can use hundreds of MB.");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Take one PNG")) BeginTake(false, true);
                    if (path.Count >= 2)
                    {
                        if (GUILayout.Button("Play path")) BeginTake(true, false);
                        if (GUILayout.Button("Play + 12 PNGs")) BeginTake(true, true);
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label("Hold a movement button to frame the shot. Esc or leaving exterior flight stops the camera and clears the path.");
            }
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
        }
    }
}
