using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Quarterback
{
    sealed partial class Field
    {
        sealed partial class SummitMotion
        {
            static readonly string[] Names = { "Read", "Run", "CutLeft", "CutRight", "Left", "Right", "Back",
                "Release", "BreakLeft", "BreakRight", "Catch", "HighCatch", "LowCatch", "Traffic", "Pick", "Swat", "FlipLeft", "FlipRight", "Protect", "Bull", "Swim", "Rip", "Drop", "Pass", "Carry", "JukeLeft", "JukeRight", "Anchor", "Set" };
            static readonly int CarryClip = System.Array.IndexOf(Names,"Carry");
            readonly Animator animation;
            readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[Names.Length];
            readonly AnimationClip[] library = new AnimationClip[Names.Length];
            readonly float[] blend = new float[7];
            PlayableGraph graph;
            AnimationMixerPlayable mixer;
            readonly float[] weights = new float[7];
            readonly Transform hips, spine, chest, head;
            readonly PlantedLeg left, right;
            float phase, scan, turnRate, previousSpeed, drive, brake, lead;
            bool pending;

            public static bool Valid(Animator animator)
            {
                if (!animator || !animator.isHuman || !animator.runtimeAnimatorController) return false;
                var motions = animator.runtimeAnimatorController.animationClips;
                foreach (string name in Names)
                    if (!System.Array.Exists(motions, clip => clip.name==name && clip.humanMotion)) return false;
                return true;
            }

            public SummitMotion(Animator animator)
            {
                animation = animator;
                BindPosition(animator);
                Transform Joint(HumanBodyBones bone) => animator.GetBoneTransform(bone);
                hips = Joint(HumanBodyBones.Hips);
                spine = Joint(HumanBodyBones.Spine);
                chest = Joint(HumanBodyBones.UpperChest);
                head = Joint(HumanBodyBones.Head);
                left = new PlantedLeg(Joint(HumanBodyBones.LeftUpperLeg),Joint(HumanBodyBones.LeftLowerLeg),Joint(HumanBodyBones.LeftFoot));
                right = new PlantedLeg(Joint(HumanBodyBones.RightUpperLeg),Joint(HumanBodyBones.RightLowerLeg),Joint(HumanBodyBones.RightFoot));
                var motions = animator.runtimeAnimatorController.animationClips;
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph = PlayableGraph.Create("Summit roster");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                mixer = AnimationMixerPlayable.Create(graph,9);
                var output = AnimationPlayableOutput.Create(graph,"Football",animator);
                output.SetSourcePlayable(mixer);
                for (int i=0; i<library.Length; i++)
                {
                    library[i] = System.Array.Find(motions,c => c.name == Names[i]);
                    if (i<7) Connect(i,i);
                    if (i==CarryClip) Connect(i,8);
                }
                graph.Play();
            }

            // The eighth input is reserved for one role action. Lazy creation
            // keeps unused actions off the evaluation path for each player.
            void Connect(int index,int port)
            {
                if (!clips[index].IsValid())
                {
                    clips[index] = AnimationClipPlayable.Create(graph,library[index]);
                    clips[index].SetApplyFootIK(false);
                    clips[index].SetSpeed(0);
                }
                graph.Connect(clips[index],0,mixer,port);
            }

            public void Dispose()
            {
                if (graph.IsValid()) graph.Destroy();
                if (jersey) Object.Destroy(jersey);
                if (shell) Object.Destroy(shell);
            }

            public bool Active => animation.gameObject.activeSelf;

            public void SetActive(bool active)
            {
                animation.gameObject.SetActive(active);
                if (!active) return;
                ClearAction();
                exact=false;
                breakStart=-100;
                phase = scan = turnRate = previousSpeed = drive = brake = lead = 0;
                left.Release();
                right.Release();
                for (int i=0; i<blend.Length; i++)
                {
                    blend[i] = i==0 ? 1 : 0;
                }
                pending = false;
            }

            public void Track(Transform root,Quaternion desired,Vector3 velocity,float yards,bool ready)
            {
                exact=false;
                float dt = Time.deltaTime;
                if (ready || dt>.15f || yards>1.6f)
                {
                    root.rotation = desired;
                    turnRate = drive = brake = lead = 0;
                    previousSpeed = velocity.magnitude;
                    left.Release();
                    right.Release();
                    Sample(ready ? Vector3.zero : root.InverseTransformDirection(velocity),0,0);
                    return;
                }

                // Only steer the visual root. The simulation supplies the path.
                float error = Mathf.DeltaAngle(root.eulerAngles.y,desired.eulerAngles.y);
                float target = Mathf.Clamp(error*15,-540,540);
                turnRate = Mathf.MoveTowards(turnRate,target,2400*dt);
                float step = Mathf.Clamp(turnRate*dt,-Mathf.Abs(error),Mathf.Abs(error));
                root.rotation = Quaternion.AngleAxis(step,Vector3.up)*root.rotation;
                // Split the remaining turn between shoulders and gaze.
                lead = Mathf.Clamp((error-step)*.62f,-24,24);
                float speed = velocity.magnitude;
                float acceleration = (speed-previousSpeed)/Mathf.Max(.001f,dt);
                previousSpeed = speed;
                drive = Mathf.Lerp(drive,Mathf.Clamp01(acceleration/10),1-Mathf.Exp(-10*dt));
                brake = Mathf.Lerp(brake,Mathf.Clamp01(-acceleration/10),1-Mathf.Exp(-13*dt));
                Sample(root.InverseTransformDirection(velocity),yards,Mathf.Clamp(turnRate/360,-1,1));
            }

            void Sample(Vector3 local,float yards,float cut,bool replay=false)
            {
                float speed = local.magnitude;
                float move = Mathf.SmoothStep(0,1,speed/1.55f);
                float side = Mathf.Abs(local.x);
                float lateral = side/Mathf.Max(.001f,side+Mathf.Abs(local.z));
                float straight = move*(1-lateral);
                float run = local.z>0 ? straight : 0;
                weights[0] = 1-move;
                weights[1] = run*(1-Mathf.Abs(cut));
                weights[2] = run*Mathf.Max(0,-cut);
                weights[3] = run*Mathf.Max(0,cut);
                weights[4] = local.x<0 ? lateral*move : 0;
                weights[5] = local.x>0 ? lateral*move : 0;
                weights[6] = straight-run;

                // Match the distance of a full support/recovery cycle in each
                // clip. Keep opposing feet in phase even during a direction change.
                float stride = Mathf.Lerp(local.z>0 ? 2.46f*(1-.32f*brake) : .89f,.61f,lateral);
                // A full-speed pursuit can briefly remain side-on during a pivot.
                // Limit cadence to 5.3 steps per second through the transition.
                phase = Mathf.Repeat(phase + Mathf.Min(yards/stride,2.65f*Time.deltaTime),1);
                scan = Mathf.Repeat(scan + Time.deltaTime*.5f,1);
                float ease = replay ? 1 : 1-Mathf.Exp(-18*Time.deltaTime);
                for (int i=0; i<blend.Length; i++)
                {
                    blend[i] = Mathf.Lerp(blend[i],weights[i],ease);
                    mixer.SetInputWeight(i,blend[i]);
                    clips[i].SetTime((i==0 ? scan : phase)*clips[i].GetAnimationClip().length);
                }
                ClearAction();
                pending = true;
            }

            // Sample Mecanim once, before correcting the planted feet.
            public void FinishPose()
            {
                if (!pending || !Active) return;
                pending = false;
                graph.Evaluate(0);
                if (exact || actionWeight>.65f)
                {
                    left.Release();
                    right.Release();
                    return;
                }
                float sprint = blend[1]+blend[2]+blend[3];
                float moving = 1-blend[0];
                Transform root = animation.transform.parent;
                float load = brake*sprint*(1-actionWeight);
                Vector3 offset = Vector3.zero;
                if (hips && left.Valid && right.Valid)
                {
                    // Sit back into the stop. Both legs solve against the
                    // original ankle heights, including the recovering foot.
                    offset = load*(-.095f*Vector3.up-.046f*root.forward);
                    hips.position += offset;
                }
                if (spine && head)
                {
                    spine.rotation = Quaternion.AngleAxis(10*drive*sprint-8*load,root.right)*spine.rotation;
                    if (chest) chest.rotation = Quaternion.AngleAxis(.32f*lead,Vector3.up)*chest.rotation;
                    head.rotation = Quaternion.AngleAxis(.68f*lead,Vector3.up)
                        * Quaternion.AngleAxis(-7*drive*sprint+6*load,root.right)*head.rotation;
                }
                left.Apply(phase,sprint,moving,offset);
                right.Apply(Mathf.Repeat(phase+.5f,1),sprint,moving,offset);
            }
        }

        sealed class PlantedLeg
        {
            readonly Transform thigh, shin, foot;
            Vector3 anchor;
            Quaternion orientation;
            float previousPhase;
            bool planted;

            public PlantedLeg(Transform thigh,Transform shin,Transform foot)
            {
                this.thigh = thigh;
                this.shin = shin;
                this.foot = foot;
            }

            public void Release() => planted = false;

            public bool Valid => thigh && shin && foot;

            public void Apply(float cycle,float sprint,float moving,Vector3 offset)
            {
                if (!Valid) return;
                // Shuffle support lasts half a cycle. The running toe starts
                // lifting just after frame 3 of the 14-frame sprint.
                float end = Mathf.Lerp(.50f,.22f,sprint);
                const float release = .115f;
                Vector3 goal = foot.position-offset;
                Quaternion finish = foot.rotation;
                if (moving<.12f || cycle>=end+release)
                {
                    Release();
                    if (offset.sqrMagnitude<1e-10f) return;
                }
                else
                {
                    if (!planted || cycle<previousPhase)
                    {
                        anchor = goal;
                        orientation = foot.rotation;
                        planted = true;
                    }
                    previousPhase = cycle;
                    float strength = Mathf.SmoothStep(0,1,moving/.55f)
                        *(1-Mathf.SmoothStep(0,1,(cycle-end)/release));
                    goal += strength*Vector3.ClampMagnitude(anchor-goal,.31f);
                    Quaternion sole = Quaternion.RotateTowards(foot.rotation,orientation,32);
                    finish = Quaternion.Slerp(foot.rotation,sole,strength);
                }

                Solve(goal,finish);
            }

            public void LineStep(Vector3 offset)
            {
                if (Valid) Solve(foot.position+Vector3.ClampMagnitude(offset,.245f),foot.rotation);
            }

            public void Settle(Transform root,float side,float weight)
            {
                if (!Valid || weight<=0) return;
                Vector3 stance=root.TransformPoint(side*.19f,.12f,side*.23f);
                Solve(Vector3.Lerp(foot.position,stance,weight),foot.rotation);
            }

            public void Place(Vector3 goal,float weight)
            {
                if (Valid) Solve(Vector3.Lerp(foot.position,goal,weight),foot.rotation);
            }

            void Solve(Vector3 goal,Quaternion finish)
            {
                // Solve in field space and preserve the animated knee plane.
                Vector3 upper = shin.position-thigh.position;
                Vector3 lower = foot.position-shin.position;
                Vector3 axis = (goal-thigh.position).normalized;
                Vector3 pole = Vector3.ProjectOnPlane(upper,axis);
                if (pole.sqrMagnitude<.000001f) return;
                float a = upper.magnitude, b = lower.magnitude;
                float distance = Mathf.Clamp(Vector3.Distance(goal,thigh.position),
                    Mathf.Abs(a-b)+.0001f,a+b-.0001f);
                float along = (a*a-b*b+distance*distance)/(2*distance);
                Vector3 knee = axis*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                thigh.rotation = Quaternion.FromToRotation(upper,knee)*thigh.rotation;
                Vector3 target = thigh.position+distance*axis;
                shin.rotation = Quaternion.FromToRotation(foot.position-shin.position,target-shin.position)*shin.rotation;
                foot.rotation = finish;
            }
        }
    }
}
