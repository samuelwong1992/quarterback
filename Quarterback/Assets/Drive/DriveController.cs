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
        readonly Game game = new Game(System.Environment.TickCount);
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
        Quaternion reference, baseline;
        ScreenOrientation orientation;
        int stickId = -1;
        Vector2 stick;
        float yaw, pitch;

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
            if (sensor != null && sensor.added) InputSystem.EnableDevice(sensor);
        }
        void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            if (sensor != null && sensor.added) InputSystem.DisableDevice(sensor);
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
            if (motion && (sensor == null || !sensor.added || !sensor.enabled))
            {
                motion = false;
                ResetInput();
            }
            if (motion)
            {
                Quaternion q = sensor.attitude.ReadValue();
                if (Quaternion.Dot(q,q) < .5f) return;
                // Reflect device Z into Unity's left-handed camera frame.
                Quaternion attitude = new Quaternion(-q.x,-q.y,q.z,q.w).normalized;
                if (calibrate)
                {
                    reference = Quaternion.Inverse(attitude);
                    calibrate = false;
                }
                Vector3 forward = baseline * reference * attitude * Vector3.forward;
                yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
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
                yaw += move.x * 104 * Time.deltaTime;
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
                Vector2 label = GuiPoint(view.WorldToScreenPoint(body+Vector3.up*.87f));
                label.x = Mathf.Clamp(label.x,19,width-19);
                label.y = Mathf.Clamp(label.y-15,83,H-20);
                // Stack badges when crossing routes project to the same patch of screen.
                for (int j = 0; j < i; j++)
                    if (visible[j] && Mathf.Abs(labels[j].x-label.x) < 38 && Mathf.Abs(labels[j].y-label.y) < 38)
                        label.y = labels[j].y - 39;
                labels[i] = label;
                visible[i] = screen.z > 0 && safe.Contains((Vector2)screen);
                if (!visible[i]) continue;
                for (int j = 0; j < 6; j++)
                {
                    Vector3 blocker = Field.World(j == 5 ? game.QB + new System.Numerics.Vector2(0,6) : game.Defense.Players[j],1.4f);
                    Vector3 ray = body-transform.position;
                    float t = Vector3.Dot(blocker-transform.position,ray)/ray.sqrMagnitude;
                    if (t > 0 && t < 1 && (transform.position+t*ray-blocker).sqrMagnitude < .34f*.34f)
                        visible[i] = false;
                }
            }
        }

        bool OnField => game.State >= Phase.Ready && game.State <= Phase.Run;

        void Update()
        {
            safe = Screen.safeArea;
            if (safe.height <= 0 || safe.width <= 0) return;
            scale = Mathf.Min(safe.height/H,safe.width/690);
            width = safe.width/scale;
            safe.y += (safe.height-H*scale)/2;
            safe.height = H*scale;
            if (OnField)
            {
                Look();
                game.Advance(Time.deltaTime);
                Project();
            }
            foreach (var touch in FingerTouch.activeTouches)
                Pointer(touch.touchId, touch.screenPosition, touch.phase == TouchPhase.Began,
                    touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled);
            var mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame))
                Pointer(-2,mouse.position.ReadValue(),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.wasReleasedThisFrame);
            if (OnField) field.Show(game);
        }

        void Pointer(int id, Vector2 screen, bool down, bool up)
        {
            Vector2 p = GuiPoint(screen);
            if (down) Press(id,p);
            if (stickId == id)
            {
                stick = Vector2.ClampMagnitude((p-Pad.center)/52,1);
                if (up) { stickId = -1; stick = Vector2.zero; }
            }
            if (up && game.State == Phase.Live) game.Throw.Lift(id);
        }

        void Press(int id, Vector2 p)
        {
            if (game.State == Phase.Playbook)
            {
                for (int i = 0; i < 10; i++)
                {
                    if (!Card(i).Contains(p)) continue;
                    game.Select(i);
                    transform.position = Field.World(game.QB,2.15f);
                    ResetView();
                    field.Align(game);
                    Project();
                    break;
                }
                return;
            }
            if (!OnField)
            {
                if (Action.Contains(p))
                {
                    if (game.State == Phase.Resolution) game.Continue();
                    else game.Start();
                }
                return;
            }
            if (Center.Contains(p)) ResetView();
            else if (Mode.Contains(p) && sensor != null && sensor.added && sensor.enabled)
            {
                motion = !motion;
                ResetInput();
            }
            else if (!motion && Hand.Contains(p)) { right = !right; ResetInput(); }
            else if (!motion && Pad.Contains(p) && stickId == -1) stickId = id;
            else if (game.State == Phase.Ready && Snap.Contains(p)) game.Snap();
            else if (game.State == Phase.Live)
                for (int i = 0; i < 5; i++)
                    if (Button(i).Contains(p)) game.Throw.Press(i,id,game.Time,visible[i]);
        }
    }
}
