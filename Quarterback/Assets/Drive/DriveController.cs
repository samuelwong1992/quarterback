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
        readonly bool[] inView = new bool[5];
        readonly bool[] visible = new bool[5];
        readonly Vector2[] labels = new Vector2[5];
        Camera view;
        Field field;
        Rect safe;
        float scale, width;
        const float H = 540;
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
        int playPage;
        Rect PageTab(int page) => new Rect(12+page*108,12,102,56);
        int PlayIndex(int slot) => playPage*Playbook.PageSize+slot;

        Rect Action => new Rect(Mid-116, 370, 232, 66);
        Rect Mode => new Rect(8, 8, 132, 52);
        Rect Hand => new Rect(148, 8, 109, 52);
        Rect Center => new Rect(width-140, 8, 132, 52);
        Rect Pad => new Rect(right ? width-144 : 20, 290, 124, 124);
        Rect Snap => new Rect(Mid-76, 449, 152, 74);
        Rect Button(int i) => new Rect(i < 2 ? 10+i*82 : width-86-(4-i)*82, 449, 76, 74);
        Rect Card(int i) => new Rect(12 + i%5*((width-16)/5), 86+i/5*223, (width-16)/5-8, 213);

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
                touches.Clear();
                if (game.State == Phase.Live) game.Throw.CancelHold();
            }
            ResetInput();
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            view = GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.42f,.74f,.91f);
            view.fieldOfView = 68;
            view.nearClipPlane = .08f;
            view.farClipPlane = 180;
            field = new Field();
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
            stickId = -1;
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
                inView[i] = screen.z >= view.nearClipPlane && screen.z <= view.farClipPlane &&
                    safe.Contains((Vector2)screen);
                visible[i] = inView[i] && !game.Screened(i);
                if (!inView[i] || (!visible[i] && game.Throw.Target != i)) continue;

                Vector2 label = GuiPoint(view.WorldToScreenPoint(body+Vector3.up*.87f));
                label.x = Mathf.Clamp(label.x,22,width-22);
                // Reserve the top HUD, bottom buttons and whichever side has the pad.
                bool abovePad = !motion && label.x > Pad.xMin-22 && label.x < Pad.xMax+22;
                float bottom = abovePad ? Pad.yMin-22 : Snap.yMin-22;
                label.y = Mathf.Clamp(label.y-15,134,bottom);
                var preferred = label;
                for (int n = 1; Overlaps(label,i) && n <= 12; n++)
                {
                    float y = preferred.y + (n%2 == 1 ? -1 : 1)*((n+1)/2)*42;
                    if (y >= 134 && y <= bottom) label.y = y;
                }
                labels[i] = label;
            }
        }

        bool Overlaps(Vector2 label, int count)
        {
            for (int j = 0; j < count; j++)
            {
                if (!visible[j] && !(inView[j] && game.Throw.Target == j)) continue;
                if (Mathf.Abs(labels[j].x-label.x) < 42 && Mathf.Abs(labels[j].y-label.y) < 42)
                    return true;
            }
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
            while (touches.Count > 0)
            {
                var touch = touches.Dequeue();
                Pointer(shown, touch.time, touch.id, touch.point, touch.phase == TouchPhase.Began,
                    touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled);
            }
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame))
                Pointer(shown, mouse.lastUpdateTime, -2, mouse.position.ReadValue(),
                    mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);

            if (OnField)
            {
                Look();
                game.AdvanceTo(Time.realtimeSinceStartupAsDouble);
                Project();
                field.Show(game);
            }
        }

        void Pointer(Phase shown, double timestamp, int id, Vector2 screen, bool down, bool up)
        {
            Vector2 p = GuiPoint(screen);
            if (OnField && (down || up)) game.AdvanceTo(timestamp);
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

        void Press(int id, Vector2 p, double timestamp)
        {
            if (game.State == Phase.Playbook)
            {
                for (int page = 0; page < Playbook.Pages.Length; page++)
                {
                    if (!PageTab(page).Contains(p)) continue;
                    playPage = page;
                    return;
                }
                for (int i = 0; i < Playbook.PageSize; i++)
                {
                    if (!Card(i).Contains(p)) continue;
                    game.Select(PlayIndex(i));
                    transform.position = Field.World(game.QB,2.15f);
                    ResetView();
                    field.Align(game);
                    break;
                }
                return;
            }
            if (!OnField)
            {
                if (Action.Contains(p))
                {
                    if (game.State == Phase.Resolution) game.Continue();
                    else { playPage = 0; game.Start(); }
                }
                return;
            }
            if (Center.Contains(p)) ResetView();
            else if (Mode.Contains(p) && SensorReady)
            {
                motion = !motion;
                ResetInput();
            }
            else if (!motion && Hand.Contains(p)) { right = !right; ResetInput(); }
            else if (!motion && Pad.Contains(p) && stickId == -1) stickId = id;
            else if (game.State == Phase.Ready && Snap.Contains(p)) game.Snap(timestamp);
            else if (game.State == Phase.Live)
                for (int i = 0; i < 5; i++)
                    if (Button(i).Contains(p)) game.Throw.Press(i,id,game.Time,visible[i]);
        }
    }
}
