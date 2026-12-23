using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Quarterback
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class DriveController : MonoBehaviour
    {
        // A fresh template scene or an older saved copy can have just a skybox camera.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureGameStarted()
        {
            var controller = FindAnyObjectByType<DriveController>();
            if (controller != null)
            {
                controller.GetComponent<Camera>().enabled = true;
                controller.enabled = true;
                return;
            }

            var camera = Camera.main ?? FindAnyObjectByType<Camera>();
            if (camera == null)
            {
                camera = new GameObject("Main Camera").AddComponent<Camera>();
                camera.tag = "MainCamera";
            }
            camera.enabled = true;
            camera.gameObject.AddComponent<DriveController>();
        }

        readonly Game game = new Game(System.Environment.TickCount);
        readonly Queue<(double time, int id, Vector2 point, TouchPhase phase)> touches = new();
        readonly Vector2[] edge = new Vector2[5];
        readonly bool[] eligible = new bool[5];
        readonly Vector2[] labels = new Vector2[5];
        Camera view;
        Field field;
        Rect safe;
        float scale, width;
        const float H = 540;
        // Field units are yards. The QB reads the pocket with knees slightly bent.
        const float QuarterbackEyeHeight = 1.80f; // 1.65 m
        const float ReceiverEyeHeight = 1.94f; // 1.77 m
        float Mid => width / 2;
        bool right, motion, calibrate;
        AttitudeSensor sensor;
        double sensorStarted;
        bool SensorReady
        {
            get
            {
                if (sensor == null || !sensor.added || !sensor.enabled) return false;
                double now = Time.realtimeSinceStartupAsDouble;
                if (now - sensorStarted < 1) return true;
                Quaternion q = sensor.attitude.ReadValue();
                return now - sensor.lastUpdateTime < 1 && Quaternion.Dot(q,q) >= .5f;
            }
        }

        Quaternion reference, baseline;
        ScreenOrientation orientation;
        int stickId = -1;
        Vector2 stick;
        const float HorizontalGain = 1.06f;
        float yaw, pitch, lastSensorYaw;
        readonly VerticalScroll picker = PlayPicker.CreateScroll();

        const string PadSideKey = "RightPad";
        Rect HomeButton => new Rect(12,5,112,44);
        bool showingCredits;
        Rect CreditsButton
        {
            get
            {
                Rect card = ModeCard(MenuOption.PlayGame);
                return new Rect(card.xMax-134,card.y-70,134,44);
            }
        }
        Rect CreditLink(int index) => new Rect(Mid-263+(index%2)*272,index<2 ? 264 : 382,254,46);
        enum MenuOption { QuickPlay, LiveIt, PlayGame }

        Rect ModeCard(MenuOption option)
        {
            const float gap = 12;
            float w = Mathf.Min(312,(width-40-2*gap)/3);
            float h = Mathf.Min(370,w*4/3);
            float left = Mid-(3*w+2*gap)/2;
            return new Rect(left+(int)option*(w+gap),(H-h)/2+13,w,h);
        }

        Rect Action => new Rect(Mid-116, game.State == Phase.Result ? 453 : game.BetweenDrives ? 399 : 370, 232, 66);
        Rect Mode => new Rect(8, 8, 132, 52);
        Rect Hand => new Rect(148, 8, 109, 52);
        Rect Center => new Rect(width-140, 8, 132, 52);
        Rect Pad => new Rect(right ? width-144 : 20, 280, 124, 124);
        const float ButtonPitch = 106;
        Rect Snap => new Rect(Mathf.Min(Mid-66,width-464), 438, 132, 80);
        Rect Button(int i) => new Rect(i < 2 ? 8+i*ButtonPitch : width-108-(4-i)*ButtonPitch, 430, 100, 96);
        Rect PassHit(int i)
        {
            Rect button = Button(i);
            return new Rect(button.x-3,button.y-6,ButtonPitch,112);
        }
        Rect Card(int slot)
        {
            float pitch = (width-22)/PlayPicker.Columns;
            return new Rect(10+slot%PlayPicker.Columns*pitch,
                slot/PlayPicker.Columns*PlayPicker.RowHeight-picker.Offset, pitch-10, PlayPicker.RowHeight-10);
        }

        void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            FingerTouch.onFingerDown += RecordTouch;
            FingerTouch.onFingerMove += RecordTouch;
            FingerTouch.onFingerUp += RecordTouch;
            if (sensor != null && sensor.added) InputSystem.EnableDevice(sensor);
        }
        void OnDisable()
        {
            FingerTouch.onFingerDown -= RecordTouch;
            FingerTouch.onFingerMove -= RecordTouch;
            FingerTouch.onFingerUp -= RecordTouch;
            picker.Cancel();
            replayScroll.Cancel();
            touches.Clear();
            EnhancedTouchSupport.Disable();
            if (sensor != null && sensor.added) InputSystem.DisableDevice(sensor);
        }

        void RecordTouch(Finger finger)
        {
            // Copy each transition before the finger history is reused. A quick tap
            // can begin and end in one frame, including during the throwing motion.
            var touch = finger.lastTouch;
            touches.Enqueue((touch.time, touch.touchId, touch.screenPosition, touch.phase));
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) sensorStarted = Time.realtimeSinceStartupAsDouble;
            if (paused)
            {
                playing = false; scrubId = -1;
                picker.Cancel();
                replayScroll.Cancel();
                touches.Clear();
                if (game.State == Phase.Live) game.Throw.CancelHold();
            }
            ResetInput();
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            game.Eleven = PlayerPrefs.GetInt("Eleven") == 1;
            LoadModeArt();
            view = GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.Skybox;
            if (!view.TryGetComponent<Skybox>(out var sky)) sky = view.gameObject.AddComponent<Skybox>();
            sky.material = new Material(Resources.Load<Shader>("Daylight"));
            view.backgroundColor = new Color(.42f,.74f,.91f);

            view.nearClipPlane = .08f;
            view.farClipPlane = 180;
            field = new Field();
            SetupStadium();
            right = PlayerPrefs.GetInt(PadSideKey) == 1;
            transform.SetPositionAndRotation(new Vector3(0,8,4),Quaternion.Euler(12,0,0));
            sensor = AttitudeSensor.current;
            if (sensor != null)
            {
                InputSystem.settings.compensateForScreenOrientation = true;
                InputSystem.EnableDevice(sensor);
                sensorStarted = Time.realtimeSinceStartupAsDouble;
                motion = sensor.enabled;
            }
            ResetView();
        }

        void ResetView()
        {
            yaw = pitch = 0;
            transform.rotation = Quaternion.identity;
            ResetInput();
        }

        void ResetInput()
        {
            stickId = scrubId = -1;
            stick = Vector2.zero;
            baseline = transform.rotation;
            calibrate = true;
            orientation = Screen.orientation;
        }

        void Look()
        {
            if (orientation != Screen.orientation) ResetInput();
            if (motion && !SensorReady)
            {
                motion = false;
                ResetInput();
            }
            if (motion)
            {
                Quaternion q = sensor.attitude.ReadValue();
                if (sensor.lastUpdateTime < sensorStarted || Quaternion.Dot(q,q) < .5f) return;
                // Reflect device Z into Unity's left-handed camera frame.
                Quaternion attitude = new Quaternion(-q.x,-q.y,q.z,q.w).normalized;
                if (calibrate)
                {
                    reference = Quaternion.Inverse(attitude);
                    lastSensorYaw = yaw;
                    calibrate = false;
                }
                Vector3 forward = baseline * reference * attitude * Vector3.forward;
                // Scale only the change since calibration, including across +/-180 degrees.
                float sensorYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                yaw += HorizontalGain * Mathf.DeltaAngle(lastSensorYaw,sensorYaw);
                lastSensorYaw = sensorYaw;
                pitch = -Mathf.Asin(Mathf.Clamp(forward.y,-1,1)) * Mathf.Rad2Deg;
            }
            else
            {
                Vector2 move = stick;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.leftArrowKey.isPressed) move.x--;
                    if (kb.rightArrowKey.isPressed) move.x++;
                    if (kb.downArrowKey.isPressed) move.y++;
                    if (kb.upArrowKey.isPressed) move.y--;
                }
                yaw += move.x * 104 * HorizontalGain * Time.deltaTime;
                pitch += move.y * 82 * Time.deltaTime;
            }
            pitch = Mathf.Clamp(pitch,-75,75);
            transform.rotation = Quaternion.Euler(pitch,yaw,0);
        }

        Vector2 GuiPoint(Vector2 screen) => new Vector2(screen.x-safe.xMin,safe.yMax-screen.y)/scale;

        void Project()
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 body = Field.World(game.Receivers[i],1.4f);
                Vector3 screen = view.WorldToScreenPoint(body);
                eligible[i] = screen.z >= view.nearClipPlane && screen.z <= view.farClipPlane &&
                    safe.Contains((Vector2)screen);

                // Markers persist at the edge. Never use their clamped positions for input.
                Vector2 head = GuiPoint(view.WorldToScreenPoint(body+Vector3.up*.87f));
                if (screen.z < view.nearClipPlane)
                {
                    head.x = transform.InverseTransformPoint(body).x < 0 ? -1 : width+1;
                    head.y = 210;
                }
                edge[i] = head.x < 0 ? Vector2.left : head.x > width ? Vector2.right :
                    head.y < 0 ? Vector2.down : head.y > H ? Vector2.up : Vector2.zero;
                float x = Mathf.Clamp(head.x,32,width-32);
                bool padSide = !motion && x > Pad.xMin-24 && x < Pad.xMax+24;
                float bottom = (padSide ? Pad.yMin : Button(0).yMin)-32;
                float top = x < 156 || x > width-156 ? 94 : 144;
                // Try the closest free spot first. A second column handles a crowded pad edge.
                Vector2 preferred = new Vector2(x,Mathf.Clamp(head.y-22,top,bottom));
                Vector2 label = preferred;
                for (int n = 1; Overlaps(label,i) && n < 34; n++)
                {
                    int step = n%17;
                    float y = preferred.y + (step%2 == 1 ? -1 : 1)*((step+1)/2)*44;
                    label.x = x + (n/17)*(x < Mid ? 52 : -52);
                    label.y = Mathf.Clamp(y,top,bottom);
                }
                labels[i] = label;
            }
        }

        bool Overlaps(Vector2 label, int count)
        {
            for (int j = 0; j < count; j++)
                if (Mathf.Abs(labels[j].x-label.x) < 50 && Mathf.Abs(labels[j].y-label.y) < 42)
                    return true;
            return false;
        }

        bool OnField => game.State >= Phase.Ready && game.State <= Phase.Run;

        void Update()
        {
            safe = Screen.safeArea;
            // Keep drawing and hit testing in the same coordinates during startup
            // and rotation, even before the platform reports its safe area.
            if (safe.height <= 0 || safe.width <= 0)
                safe = new Rect(0, 0, Screen.width, Screen.height);
            if (safe.height <= 0 || safe.width <= 0) return;
            scale = Mathf.Min(safe.height/H,safe.width/690);
            width = safe.width/scale;
            safe.y += (safe.height-H*scale)/2;
            safe.height = H*scale;
            // Use the visibility from the last rendered frame for the initial press.
            // Process transitions in event order before advancing to the frame boundary.
            Phase shown = game.State;
            if (!confirmingQuit && (sheet==Sheet.Closed || sheet==Sheet.Plan || sheet==Sheet.Routes)) TickBroadcast();
            RecordFinal();
            if (game.State != shown)
            {
                picker.Cancel();
                ResetInput();
                touches.Clear();
                return;
            }
            while (touches.Count > 0)
            {
                var touch = touches.Dequeue();
                Pointer(shown, touch.time, touch.id, touch.point, touch.phase == TouchPhase.Began,
                    touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled, touch.phase == TouchPhase.Canceled);
            }
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame))
                Pointer(shown, mouse.lastUpdateTime, -2, mouse.position.ReadValue(),
                    mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);

            if (sheet!=Sheet.Closed)
            {
                if(sheet==Sheet.Film) FilmUpdate();
                return;
            }
            if ((game.State == Phase.LiveIt && clip == null) || game.State == Phase.Playbook)
            {
                var scroll = game.State == Phase.LiveIt ? replayScroll : picker;
                scroll.Tick(Time.unscaledDeltaTime);
                if (mouse != null) scroll.Scroll(-mouse.scroll.ReadValue().y*.65f);
            }
            // Lock the horizontal view across landscape screens. Unity takes vertical degrees.
            float horizontal = clip != null ? 85f : 95f;
            view.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontal,view.aspect);
            if (game.State == Phase.LiveIt) { ReplayUpdate(); return; }
            if (game.State == Phase.Resolution || game.State == Phase.Result)
                field.FinishContest(game);
            if (OnField)
            {
                Look();
                game.LookX=Mathf.Clamp(transform.forward.x*1.6f,-1,1);
                game.AdvanceTo(Time.realtimeSinceStartupAsDouble);
                if (game.State==Phase.Playbook) return; // Overtime reset the participants.
                transform.position = Field.World(game.QB,QuarterbackEyeHeight);
                Project();
                field.Show(game);
                RecordFinal();
            }
        }

        void Pointer(Phase shown, double timestamp, int id, Vector2 screen, bool down, bool up, bool canceled = false)
        {
            Vector2 p = GuiPoint(screen);
            if(sheet!=Sheet.Closed)
            {
                if(sheet==Sheet.Film && FilmScrub(p,down,id,up)) return;
                if(down) CareerInput(p);
                return;
            }
            if(!confirmingQuit && down && shown==game.State && ToolPress(shown,p)) return;
            if (confirmingQuit)
            {
                if (down && ResumeGame.Contains(p)) confirmingQuit=false;
                else if (down && DiscardGame.Contains(p))
                {
                    confirmingQuit=false;
                    ReturnToHub();
                }
                return;
            }
            if (shown == Phase.Teams)
            {
                if (down && game.State == shown) TeamInput(p);
                return;
            }
            if (shown == Phase.Menu || shown == Phase.LiveIt)
            {
                if (shown != game.State) return;
                if (shown == Phase.LiveIt) ReplayInput(id,p,timestamp,down,up,canceled);
                else if (showingCredits)
                {
                    if (!down) return;
                    if (HomeButton.Contains(p)) showingCredits = false;
                    else if (CreditLink(0).Contains(p))
                        Application.OpenURL("https://github.com/hudl/amf-open-data");
                    else if (CreditLink(1).Contains(p))
                        Application.OpenURL("https://github.com/hudl/amf-open-data/blob/main/LICENSE.pdf");
                    else if (CreditLink(2).Contains(p))
                        Application.OpenURL("https://sketchfab.com/3d-models/american-football-player-10bf41a1c05a4c9cb74676b7dd8cb18e");
                    else if (CreditLink(3).Contains(p))
                        Application.OpenURL("https://creativecommons.org/licenses/by/4.0/");
                }
                else if (down && CreditsButton.Contains(p)) showingCredits = true;
                else if (down && FormatButton.Contains(p))
                {
                    game.Eleven = !game.Eleven;
                    PlayerPrefs.SetInt("Eleven",game.Eleven ? 1 : 0);
                    PlayerPrefs.Save();
                }
                else if (down && CareerButton.Contains(p)) OpenCareer();
                else if (down && ModeCard(MenuOption.PlayGame).Contains(p))
                {
                    inCareer = false;
                    if (homeIndex == awayIndex) awayIndex = (homeIndex+1)%Team.All.Length;
                    game.ChooseTeams();
                }
                else if (down && ModeCard(MenuOption.LiveIt).Contains(p)) OpenLibrary();
                else if (down && ModeCard(MenuOption.QuickPlay).Contains(p))
                {
                    if (!game.CanResume) picker.Scroll(-picker.Offset);
                    game.PlayNow();
                }
                return;
            }
            if (down && shown == game.State && (shown == Phase.Playbook || shown == Phase.Result)
                && HomeButton.Contains(p))
            {
                picker.Cancel();
                if (inCareer)
                {
                    if (shown==Phase.Playbook) confirmingQuit=true;
                    else ReturnToHub();
                    return;
                }
                if (game.Match != null) field.SetUniforms(null);
                inCareer = false;
                game.Home();
                return;
            }
            if (shown == Phase.Playbook && game.State == shown)
            {
                if (!picker.Pointer(id,p.x,p.y,timestamp,down,up,canceled)) return;
                p.y -= PlayPicker.Top;
                for (int slot = 0; slot < PlayPicker.Count; slot++)
                {
                    if (!Card(slot).Contains(p)) continue;
                    game.Select(PlayPicker.PlayAt(slot));
                    StartCamera();
                    break;
                }
                return;
            }
            if (OnField && (down || up))
            {
                game.AdvanceTo(timestamp);
                RecordFinal();
            }
            // A tap intended for the old screen must never dismiss the new result.
            // A receiver can be pressed just after Snap in the same input batch.
            bool justSnapped = shown == Phase.Ready && game.State == Phase.Live;
            if (down && (game.State == shown || justSnapped)) Press(id,p,timestamp);
            if (stickId == id)
            {
                stick = Vector2.ClampMagnitude((p-Pad.center)/52,1);
                if (up) { stickId = -1; stick = Vector2.zero; }
            }
            if (up && game.State == Phase.Live) game.Throw.Lift(id);
        }

        void TogglePadSide()
        {
            right = !right;
            ResetInput();
            PlayerPrefs.SetInt(PadSideKey,right ? 1 : 0);
        }

        void Press(int id, Vector2 p, double timestamp)
        {
            if (!OnField)
            {
                if (Action.Contains(p))
                {
                    if (game.State == Phase.Resolution)
                    {
                        game.Continue();
                    }
                    else if (game.Match != null && inCareer)
                    {
                        ReturnToHub();
                    }
                    else if (game.Match != null) BeginMatch();
                    else { picker.Scroll(-picker.Offset); game.Start(); }
                }
                return;
            }
            if (Center.Contains(p)) ResetView();
            else if (Mode.Contains(p) && SensorReady)
            {
                motion = !motion;
                ResetInput();
            }
            else if (!motion && Hand.Contains(p)) TogglePadSide();
            else if (!motion && Pad.Contains(p) && stickId == -1) stickId = id;
            else if (game.State == Phase.Ready && Snap.Contains(p)) game.Snap(timestamp);
            else if (game.State == Phase.Live)
                for (int i = 0; i < 5; i++)
                    if (PassHit(i).Contains(p)) game.Throw.Press(i,id,game.Time,eligible[i]);
        }
    }
}
