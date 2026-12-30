using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// The player's own body: belt, legs and shoes seen when looking down, plus a full-body shadow.
    /// Legs are driven straight from how the player really moves (walk, sprint, crouch, strafe, backwards,
    /// turning on the spot), so feet stay planted instead of skating. The first-person arms and
    /// flashlight are the only arms drawn: two sets of hands never agree with one beam of light. Purely visual: no colliders, never moves the player or the camera.
    /// </summary>
    [DefaultExecutionOrder(60)]
    [DisallowMultipleComponent]
    public class PlayerBodyController : MonoBehaviour
    {
        [Header("References")]
        public PlayerController player;
        public PlayerViewmodelController viewmodel;
        public Camera viewmodelCamera;
        public FlashlightController flashlight;
        [Tooltip("Root of the PlayerBody model, a child of this object.")]
        public Transform body;
        public Renderer torso;
        public Renderer shadow;

        [Header("Framing")]
        [Tooltip("How far the body sits behind the camera when looking straight ahead / straight down.")]
        public float backLevel = 0.13f;
        public float backDown = 0.20f;
        public float standCameraY = 1.62f;
        public float crouchCameraY = 0.90f;

        [Header("Crouch")]
        [Tooltip("Upper body lean when crouched: the head stays above the front knee.")]
        [Range(10f, 60f)] public float crouchLean = 28f;
        [Tooltip("Crouched like a person sneaking, not like someone on a chair: hips low between the feet, one foot in front flat on the floor, the other behind on its toes with the knee dropped.")]
        public float crouchHipsBack = 0.27f;
        public float crouchHipsHeight = 0.46f;
        public float crouchFeetBack = 0.05f;
        public float crouchStagger = 0.27f;
        [Range(0f, 60f)] public float crouchHeel = 42f;

        [Header("Left arm (T-pose orientation in body space, filled by the installer)")]
        public Quaternion armRest = Quaternion.identity;
        public Quaternion foreRest = Quaternion.identity;
        public Quaternion handRest = Quaternion.identity;
        public Vector3 armAxis = Vector3.left;
        public Vector3 foreAxis = Vector3.left;
        public Vector3 handAxis = Vector3.left;

        [Header("Right arm")]
        public Quaternion armRestR = Quaternion.identity;
        public Quaternion foreRestR = Quaternion.identity;
        public Quaternion handRestR = Quaternion.identity;
        public Vector3 armAxisR = Vector3.right;
        public Vector3 foreAxisR = Vector3.right;
        public Vector3 handAxisR = Vector3.right;

        [Header("Looking down")]
        [Tooltip("How far the upper body leans back so the chest stays out of the camera. Keep it small: the body and its shadow must look upright.")]
        [Range(0f, 60f)] public float tuckChest = 14f;
        [Tooltip("Where the lens of the first-person flashlight is, in camera space. Looking down, the beam starts here instead of next to the eye.")]
        public Vector3 lensInView = new Vector3(0.22f, -0.16f, 0.45f);
        [Tooltip("Looking down, the lit spot is never brighter than it would be from this far away.")]
        public float beamDistance = 4.5f;

        [Header("Gait")]
        public float walkCycle = 0.74f;
        public float sprintCycle = 0.60f;
        public float crouchCycle = 0.70f;
        public float maxGroundOffset = 0.35f;
        [Tooltip("Half the distance between the feet: narrower than the hips, but never on one line or the legs cover each other from above.")]
        public float walkHalfWidth = 0.08f;
        public float sprintHalfWidth = 0.085f;
        public float crouchHalfWidth = 0.10f;
        [Tooltip("Standing and stepping: feet about as far apart as the hips.")]
        public float standHalfWidth = 0.175f;
        [Range(0f, 15f)] public float toeOut = 6f;
        [Tooltip("How far the legs turn towards a sideways direction, in degrees.")]
        [Range(20f, 80f)] public float maxLegTurn = 60f;

        private Transform _hips, _spine, _chest, _upperChest, _neck, _head;
        private Leg _left = new Leg(), _right = new Leg();
        private Transform _armL, _foreL, _handL, _armR, _foreR, _handR;
        private Transform[] _bones;
        private Quaternion[] _restRot;
        private Vector3 _hipsRestPos;
        private float _hipsRestY, _torsoLength;
        private Vector3 _lastPos, _velocity;
        private float _phase, _moveBlend, _back, _crouch, _sprint, _yawSmooth, _yawRate, _lastYaw;
        private float _legYaw, _spotDist = 3f, _scale = 1f, _brightness, _dimmed = -1f;
        private Light _torch;
        private Vector3 _aim;
        private bool _backwards;
        // two ways of moving the feet: careful steps with a foot always on the floor (start, stop, sideways, backwards, turns),
        // and a running gait once the player is really moving fast
        private bool _run, _moving;
        private float _runBlend, _across, _wishAge = 9f, _bothDown, _stepTime = 0.25f, _pace, _lastSide = 1f, _footShift, _lean, _feetZ, _lead = -1f, _travel;
        private Vector3 _gaitDir = Vector3.forward, _lastWish, _want, _gaitKey;
        private bool _ready;
        [System.Serializable] // survives a script reload during Play Mode
        private class Leg
        {
            public Transform upper, lower, foot, toes;
            public float side, ankleHeight, length;
            public Vector3 home;              // foot under the hips, body space
            public Quaternion footRest;       // foot rotation, body space
            public Vector3 plantPos; public float plantYaw;   // where the foot stands
            public bool swing;                                // in the air while running
            public bool join; public Vector3 blend; public float blendYaw, blendAir, blendPitch; // from the last step into the run without a jump
            public bool drop;                                 // coming straight down to become the support foot
            public float dur = 0.25f;                         // length of the current step
            public Vector3 fromPos; public float fromYaw, fromAir, fromPitch, swingFrom, lastPhase;
            public float step = 1f;                           // below 1: this foot is taking a step
            public float ground, air, pitch;
            public Vector3 pos; public float yaw;             // result of this frame
        }

        private void Awake() { Setup(); }

        private void Setup()
        {
            if (_ready || body == null) return;
            if (player == null) player = GetComponentInParent<PlayerController>();
            _hips = Find("Hips"); _spine = Find("Spine"); _chest = Find("Chest"); _upperChest = Find("UpperChest"); _neck = Find("Neck"); _head = Find("Head");
            _armL = Find("UpperArm.L"); _foreL = Find("LowerArm.L"); _handL = Find("Hand.L");
            _armR = Find("UpperArm.R"); _foreR = Find("LowerArm.R"); _handR = Find("Hand.R");
            _scale = Mathf.Max(0.1f, body.localScale.y);
            SetupLeg(_left, ".L", -1f); SetupLeg(_right, ".R", 1f);
            _bones = _hips.GetComponentsInChildren<Transform>(true);
            _restRot = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++) _restRot[i] = _bones[i].localRotation;
            _hipsRestPos = body.InverseTransformPoint(_hips.position);
            _hipsRestY = _hipsRestPos.y;
            _torsoLength = body.InverseTransformPoint(_neck.position).y - _hipsRestY;
            _back = backLevel;
            _lastPos = transform.position; _lastYaw = transform.eulerAngles.y;
            if (flashlight != null) _torch = flashlight.GetComponentInChildren<Light>(true);
            Snap(_left); Snap(_right);
            if (Application.isPlaying && !TryGetComponent(out PlayerShadowFocus _)) gameObject.AddComponent<PlayerShadowFocus>();
            _ready = true;
        }

        private Transform Find(string n)
        {
            foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            Debug.LogError("[PlayerBody] bone missing: " + n, this);
            return null;
        }

        private void SetupLeg(Leg leg, string suffix, float side)
        {
            leg.upper = Find("UpperLeg" + suffix); leg.lower = Find("LowerLeg" + suffix); leg.foot = Find("Foot" + suffix); leg.toes = Find("Toes" + suffix);
            leg.side = side;
            Vector3 f = body.InverseTransformPoint(leg.foot.position);
            leg.ankleHeight = f.y * _scale;
            leg.home = new Vector3(side * standHalfWidth / _scale, 0f, f.z);
            leg.footRest = Quaternion.Inverse(body.rotation) * leg.foot.rotation;
            leg.length = Vector3.Distance(leg.upper.position, leg.lower.position) + Vector3.Distance(leg.lower.position, leg.foot.position);
        }

        private void Snap(Leg leg)
        {
            leg.plantPos = leg.pos = Home(leg); leg.plantYaw = leg.yaw = body.eulerAngles.y; leg.step = 1f; leg.swing = leg.drop = false; leg.air = leg.pitch = 0f; leg.ground = transform.position.y;
        }

        private void LateUpdate()
        {
            Setup();
            if (!_ready) return;
            if (player != null && body.gameObject.activeSelf) player.UseBodyFootsteps();
            bool hidden = player == null || player.IsInCutscene || (viewmodelCamera != null && !viewmodelCamera.enabled);
            if (body.gameObject.activeSelf == hidden)
            {
                body.gameObject.SetActive(!hidden);
                if (!hidden) { _lastPos = transform.position; _lastYaw = transform.eulerAngles.y; _velocity = Vector3.zero; _run = false; Snap(_left); Snap(_right); }
            }
            if (hidden) return;

            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 moved = transform.position - _lastPos;
            _lastPos = transform.position;
            bool teleported = moved.magnitude > Mathf.Max(0.6f, 14f * dt) || Mathf.Abs(Mathf.DeltaAngle(_lastYaw, transform.eulerAngles.y)) > 75f;
            if (Time.deltaTime <= 1e-5f) moved = Vector3.zero;
            Vector3 v = teleported ? Vector3.zero : Vector3.ProjectOnPlane(moved, Vector3.up) / dt;
            _velocity = Vector3.Lerp(_velocity, v, 1f - Mathf.Exp(-dt * 14f));
            float speed = _velocity.magnitude;
            float yawNow = transform.eulerAngles.y;
            float rate = teleported ? 0f : Mathf.Clamp(Mathf.DeltaAngle(_lastYaw, yawNow) / dt, -720f, 720f);
            _lastYaw = yawNow;
            _yawRate = Mathf.Lerp(_yawRate, rate, 1f - Mathf.Exp(-dt * 12f));

            // ---- body placement: neck just under and behind the camera
            Vector3 cam = player.CameraPivot != null ? player.CameraPivot.localPosition : new Vector3(0f, standCameraY, 0f);
            float down = Mathf.InverseLerp(20f, 70f, player.CurrentPitch);
            _crouch = Mathf.Lerp(_crouch, Mathf.InverseLerp(standCameraY, crouchCameraY, Mathf.Clamp(cam.y, crouchCameraY, standCameraY)), 1f - Mathf.Exp(-dt * 18f));
            _sprint = Mathf.MoveTowards(_sprint, player.IsSprinting && speed > 3f ? 1f : 0f, dt * 5f);
            _moveBlend = Mathf.MoveTowards(_moveBlend, _moving ? 1f : 0f, dt * 6f);
            float lean = Mathf.Lerp(0f, crouchLean, _crouch) + 7f * _sprint;
            float forwardByLean = Mathf.Sin(lean * Mathf.Deg2Rad) * _torsoLength * _scale;
            // looking down the upper body is folded away, so crouched hips can sit close to the point the player turns around
            float backTo = Mathf.Lerp(backLevel, backDown, down) + forwardByLean;
            backTo = Mathf.Lerp(backTo, crouchHipsBack, _crouch);
            _back = Mathf.Lerp(_back, backTo, 1f - Mathf.Exp(-dt * 10f));
            body.localPosition = new Vector3(0f, 0f, -_back);
            body.localRotation = Quaternion.identity;
            _feetZ = FeetAhead();
            if (teleported) { _run = false; Snap(_left); Snap(_right); }

            for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = _restRot[i];

            // ---- gait clock
            float cycle = Mathf.Lerp(Mathf.Lerp(walkCycle, sprintCycle, _sprint), crouchCycle, _crouch);
            float duty = Mathf.Lerp(Mathf.Lerp(0.31f, 0.23f, _sprint), 0.56f, _crouch);

            // what the keys ask for leads; after a moment the real movement decides (walls, slopes)
            bool driven = player.isActiveAndEnabled;
            Vector3 wish = driven ? Vector3.ProjectOnPlane(player.WishVelocity, Vector3.up) : v;
            Vector3 wishLocal = transform.InverseTransformDirection(wish);
            bool turned = (wishLocal - _lastWish).magnitude > 0.8f;
            _wishAge = turned ? 0f : _wishAge + dt;
            _lastWish = wishLocal;
            // whichever foot is in front when the player comes to rest stays in front
            if (_moving || _crouch < 0.1f)
            {
                float ahead = Vector3.Dot(_left.pos - _right.pos, transform.forward);
                if (_crouch < 0.1f) _lead = -1f; else if (Mathf.Abs(ahead) > 0.05f) _lead = ahead > 0f ? -1f : 1f;
            }
            _want = !driven || _wishAge < 0.6f ? wish : _velocity;
            bool go = _want.magnitude > 0.3f;
            _moving = go || speed > 0.35f;
            _pace = Mathf.Max(speed, _want.magnitude * 0.7f);
            Vector3 to = go ? _want.normalized : speed > 0.2f ? _velocity / speed : _gaitDir;
            // Turning the view never ends the run; only other keys or slowing down do.
            float keyTurn = go && _gaitKey.sqrMagnitude > 0.1f && wishLocal.sqrMagnitude > 0.1f ? Vector3.Angle(_gaitKey, wishLocal) : 0f;
            if (_run && (speed < 2.4f || keyTurn > 50f)) LeaveRun();
            else if (!_run && go && speed > 3.6f && Vector3.Dot(_velocity, to) > 0.5f * speed) EnterRun(_left.step >= _right.step ? _left : _right);
            if (go) _gaitKey = wishLocal;

            Vector3 dir = _gaitDir;
            float reach = 0f, bob = 0f, stride = 0f, sway;
            float mid = duty * 0.5f;
            if (_run)
            {
                // direction of travel as seen from the body: the keys decide, so the legs turn together with the view
                if (go) _travel = Mathf.LerpAngle(_travel, Vector3.SignedAngle(Vector3.forward, wishLocal, Vector3.up), 1f - Mathf.Exp(-dt * 10f));
                float travel = Mathf.DeltaAngle(0f, _travel);
                if (_backwards ? Mathf.Abs(travel) < 100f : Mathf.Abs(travel) > 118f) _backwards = !_backwards;
                float facing = Mathf.Clamp(_backwards ? Mathf.DeltaAngle(180f, travel) : travel, -maxLegTurn, maxLegTurn);
                _legYaw = Mathf.Lerp(_legYaw, facing, 1f - Mathf.Exp(-dt * 9f));
                _gaitDir = Quaternion.AngleAxis(travel, Vector3.up) * transform.forward;
                dir = _gaitDir;
                _across = Mathf.Abs(Vector3.Dot(dir, Quaternion.AngleAxis(_legYaw, Vector3.up) * transform.right));
                cycle *= Mathf.Lerp(1f, 0.72f, _across * _across);
                _phase = Mathf.Repeat(_phase + dt / Mathf.Max(0.2f, cycle), 1f);
                reach = Mathf.Min(0.41f, speed * cycle * duty * 0.5f);
                // the body is lowest over the standing foot and the pelvis swings with the leading leg
                bob = -Mathf.Cos((_phase - mid) * 4f * Mathf.PI) * Mathf.Lerp(0.014f, 0.024f, _sprint) * _runBlend * (1f - 0.6f * _crouch);
                stride = Mathf.Cos(_phase * 2f * Mathf.PI) * Mathf.Lerp(6f, 9f, _sprint) * _runBlend * (_backwards ? -0.7f : 1f);
                sway = Mathf.Cos((_phase - mid) * 2f * Mathf.PI) * 0.016f;
            }
            else
            {
                _gaitDir = to;
                _legYaw = Mathf.Lerp(_legYaw, 0f, 1f - Mathf.Exp(-dt * 12f));
                Steps(go, turned, dt);
                // the weight goes onto the foot that stays down
                sway = _left.step < 1f && _right.step >= 1f ? 0.022f : _right.step < 1f && _left.step >= 1f ? -0.022f : 0f;
            }
            _runBlend = Mathf.MoveTowards(_runBlend, _run ? 1f : 0f, dt * 5f);
            _lean = Mathf.Lerp(_lean, sway, 1f - Mathf.Exp(-dt * 14f)); sway = _lean;
            _yawSmooth = Mathf.Lerp(_yawSmooth, _run ? _legYaw * 0.62f : FeetTwist() * 0.35f, 1f - Mathf.Exp(-dt * 12f));
            // looking down, the belly moves out of the way but the feet stay where they stand, in full view
            float shift = (backDown - backLevel) * down + 0.05f * (1f - _crouch);
            _footShift = Mathf.Lerp(_footShift, shift * (1f - 0.45f * _runBlend), 1f - Mathf.Exp(-dt * 10f));
            _feetZ = FeetAhead();
            float legLength = _left.length, bend = legLength - Mathf.Sqrt(Mathf.Max(0.1f, legLength * legLength - _footShift * _footShift));

            float hipsY = Mathf.Lerp(_hipsRestY, crouchHipsHeight / _scale, _crouch) - (0.07f * _runBlend + (0.022f * _moveBlend + bend) * (1f - _runBlend)) * (1f - _crouch) + bob;
            _hips.position = body.TransformPoint(new Vector3(_hipsRestPos.x + sway, hipsY, _hipsRestPos.z));
            _hips.position += Vector3.ClampMagnitude(_velocity - v, 5f) * 0.012f;
            Turn(_hips, transform.up, _yawSmooth - stride);
            Turn(_hips, transform.right, lean * 0.35f);
            Turn(_spine, transform.up, (stride - _yawSmooth) * 0.5f); Turn(_chest, transform.up, (stride - _yawSmooth) * 0.5f);
            Turn(_spine, transform.right, lean * 0.35f); Turn(_chest, transform.right, lean * 0.30f);
            // looking down: the chest gives way a little, the head bows. The shadow uses the same bones, so it shows a person standing upright and looking down
            float tuck = Mathf.Lerp(tuckChest, 40f, _crouch) * Mathf.SmoothStep(0f, 1f, down);   // crouched, the chest leans over the knees: it has to go further back
            Turn(_spine, transform.right, -tuck * 0.5f); Turn(_chest, transform.right, -tuck * 0.5f);
            float nod = Mathf.Clamp(player.CurrentPitch, -40f, 70f);
            Turn(_neck, transform.right, nod * 0.35f); Turn(_head, transform.right, nod * 0.40f);
            float breathe = Mathf.Sin(Time.time * 1.6f) * 0.6f; Turn(_upperChest, transform.right, -breathe);

            UpdateLeg(_left, Mathf.Repeat(_phase + 0.5f, 1f), duty, reach, dir, dt, _right);
            UpdateLeg(_right, _phase, duty, reach, dir, dt, _left);

            // ---- arms: left swings with the steps, right follows the flashlight (only its shadow is seen)
            float swing = Mathf.Sin(_phase * 2f * Mathf.PI) * _moveBlend * Mathf.Lerp(15f, 30f, _sprint) * (1f - 0.5f * _crouch);
            LeftArm(swing);
            RightArm();

            // Flashlight optics (eye-center origin, Layer 2 PlayerBody exclusion, and close-range auto-attenuation)
            // are now owned exclusively by FlashlightController so looking down never skews the beam up-left!
            // Keep body shadow enabled cleanly (PlayerBody_Shadow is already excluded from the player's own flashlight cullingMask).
            if (shadow != null) shadow.enabled = true;
        }

        private float FeetTwist()
        {
            float yaw = transform.eulerAngles.y;
            return Mathf.Clamp((Mathf.DeltaAngle(yaw, _left.yaw) + Mathf.DeltaAngle(yaw, _right.yaw)) * 0.5f, -60f, 60f);
        }

        private void Landed(float weight) { if (player != null) player.BodyFootstep(weight); }

        /// <summary>From running back to steps. A foot that is about to land comes down at once and carries the change; nobody turns in mid-air.</summary>
        private void LeaveRun()
        {
            _run = false; _bothDown = 0f; _backwards = false;
            foreach (Leg leg in new[] { _left, _right })
            {
                if (leg.swing) { BeginStep(leg); leg.dur = 0.2f; leg.drop = leg.lastPhase > 0.7f; if (leg.drop) leg.dur = 0.08f; }
                else { leg.plantPos = leg.pos; leg.plantYaw = leg.yaw; leg.step = 1f; }
                leg.swing = false;
            }
            if (_left.step < 1f && _right.step < 1f && !_left.drop && !_right.drop)
            { Leg first = _left.lastPhase > _right.lastPhase ? _left : _right; first.drop = true; first.dur = 0.08f; }
        }

        private void EnterRun(Leg landed)
        {
            _run = true;
            _travel = Vector3.SignedAngle(transform.forward, _gaitDir, Vector3.up);
            _left.join = _right.join = true;
            _phase = landed == _right ? 0f : 0.5f;                   // this foot has just come down, the other one pushes off next
            _right.lastPhase = _phase; _left.lastPhase = Mathf.Repeat(_phase + 0.5f, 1f);
            _backwards = Vector3.Dot(_gaitDir, transform.forward) < -0.4f;
            _left.swing = _right.swing = false;
        }

        /// <summary>One foot at a time: the other one stands still and carries the body. Toes keep pointing where the player looks,
        /// whatever the direction of travel, exactly as people shuffle in a room.</summary>
        private void Steps(bool go, bool turned, float dt)
        {
            // turning while crouched also swings the hips around, the feet have to keep up with that too
            float hurry = _pace + (_moving ? _crouch * crouchHipsBack * Mathf.Abs(_yawRate) * Mathf.Deg2Rad : 0f);
            _stepTime = Mathf.Lerp(0.27f, 0.17f, Mathf.InverseLerp(0.5f, 2.3f, hurry)) * (1f + 0.10f * _crouch);
            // turning: many small steps, each foot is set down again before the body has turned far past it
            float spin = Mathf.Abs(_yawRate);
            if (spin > 60f) _stepTime = Mathf.Clamp(Mathf.Lerp(40f, 30f, _crouch) / spin, 0.11f, _stepTime);
            if (turned)
                foreach (Leg leg in new[] { _left, _right })
                {
                    if (leg.step >= 1f || leg.drop) continue;
                    // new direction while a foot is up: early in the step it is sent the new way, late it comes down and becomes the support
                    bool late = leg.step > 0.5f;
                    BeginStep(leg);
                    leg.drop = late; leg.dur = late ? 0.07f : _stepTime * 0.85f;
                }
            if (_left.step < 1f || _right.step < 1f) { _bothDown = 0f; return; }
            _bothDown += dt;
            if (_bothDown < (_moving ? Mathf.Lerp(0.05f, 0f, Mathf.InverseLerp(0.6f, 1.6f, _pace)) : spin > 60f ? 0f : 0.03f)) return;

            float l = Need(_left, go), r = Need(_right, go);
            if (!go && Mathf.Max(l, r) <= 0f) return;                 // both feet are fine: stand still
            if (Mathf.Abs(l - r) < 0.015f) { if (_lastSide < 0f) r += 0.02f; else l += 0.02f; }
            Leg next = l > r ? _left : _right;
            if (Mathf.Max(l, r) <= 0f) return;
            BeginStep(next); next.drop = false; next.dur = _stepTime; _lastSide = next.side;
        }

        // how badly this foot wants to move; nothing happens at zero or below
        private float Need(Leg leg, bool go)
        {
            Vector3 off = Vector3.ProjectOnPlane(leg.plantPos - Home(leg), Vector3.up);
            float twist = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, leg.plantYaw));
            if (go) return Mathf.Max(0f, off.magnitude - 0.24f) * _crouch + 0.03f - Vector3.Dot(off, _gaitDir) + 0.06f * leg.side * Vector3.Dot(_gaitDir, transform.right) + Mathf.Max(0f, twist - 20f) * 0.004f;
            float loose = _moving ? 0.10f : 0.045f, turnRoom = Mathf.Lerp(22f, 16f, _crouch);
            // standing still for a moment: the feet are put straight under the body, so nobody stays twisted at the hips
            if (!_moving && _bothDown > 0.35f && Mathf.Abs(_yawRate) < 12f) { loose = 0.015f; turnRoom = 4f; }
            return Mathf.Max(off.magnitude - loose, (twist - turnRoom) * 0.005f);
        }

        // how far in front of their rest place the feet stand, body space
        private float FeetAhead() => Mathf.Lerp(_footShift, _back - Mathf.Lerp(crouchFeetBack, crouchHipsBack - 0.12f, _moveBlend) - _left.home.z * _scale, _crouch) / _scale;

        // crouched and not walking: one foot in front, one behind. While turning they come closer together, so nobody trips over them.
        private float Stagger(Leg leg) => leg.side * _lead * _crouch * (1f - _moveBlend) * Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(40f, 200f, Mathf.Abs(_yawRate)));
        private float RestHeel(Leg leg) => crouchHeel * Mathf.Max(0f, -Stagger(leg));

        private Vector3 Home(Leg leg) => body.TransformPoint(new Vector3(leg.home.x * (1f - 0.32f * _crouch), leg.home.y, leg.home.z + _feetZ + crouchStagger * Stagger(leg) / _scale));

        private void StepLeg(Leg leg, Leg other, float dt)
        {
            float yaw = transform.eulerAngles.y;
            Vector3 home = Home(leg);
            Vector3 local = transform.InverseTransformDirection(_gaitDir);
            if (leg.step < 1f)
            {
                leg.step = Mathf.Min(1f, leg.step + dt / leg.dur);
                float t = leg.step, e = Mathf.SmoothStep(0f, 1f, t), remain = (1f - t) * leg.dur;
                float turnAhead = Mathf.Clamp(_yawRate * (remain + _stepTime * 0.5f), -50f, 50f);   // toes open into the turn
                Vector3 target;
                if (leg.drop) target = home + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(leg.fromPos + _velocity * 0.04f - home, Vector3.up), 0.42f);
                else
                {
                    Vector3 end = _velocity;
                    Vector3 ahead = player.isActiveAndEnabled ? player.PredictTravel(remain, out end) : _velocity * remain;
                    Quaternion turn = Quaternion.AngleAxis(turnAhead, Vector3.up);
                    // land as far in front of the hips as the foot will trail behind them when it leaves again
                    Vector3 lead = Quaternion.Inverse(Quaternion.Euler(0f, yaw + turnAhead, 0f)) * (Vector3.ProjectOnPlane(end, Vector3.up) * (_stepTime * 0.55f));
                    float wide = Mathf.Lerp(0.22f, 0.15f, _crouch); lead.x = Mathf.Clamp(lead.x, -wide, wide); lead.z = Mathf.Clamp(lead.z, -0.28f, 0.17f);
                    float beside = Mathf.Abs(leg.home.x) + lead.x * leg.side;                              // never across the other foot
                    if (beside < 0.065f) lead.x += (0.065f - beside) * leg.side;
                    target = transform.position + turn * (home - transform.position) + ahead + Quaternion.Euler(0f, yaw + turnAhead, 0f) * lead;
                    // the closing foot stops beside the standing one, never on top of it
                    Vector3 own = Quaternion.Euler(0f, yaw + turnAhead, 0f) * Vector3.right * leg.side;
                    float gap = Vector3.Dot(target - other.pos, own);
                    if (gap < 0.17f) target += own * Mathf.Min(0.17f - gap, 0.35f);
                }
                Vector3 path = Vector3.Lerp(leg.fromPos, target, e);
                leg.pos = Vector3.MoveTowards(leg.pos, path, (6f + 3f * _velocity.magnitude) * dt);
                leg.yaw = leg.drop ? leg.fromYaw : Mathf.LerpAngle(leg.fromYaw, yaw + turnAhead, e);
                float lift = leg.drop ? 0f : Mathf.Lerp(0.03f, 0.075f, _pace / 3f) * (local.z < -0.3f ? 0.8f : 1f);
                leg.air = Mathf.Lerp(leg.fromAir, 0f, e) + Mathf.Sin(t * Mathf.PI) * lift;
                float land = leg.drop ? 0f : _moving ? Mathf.Lerp(0f, local.z > 0f ? -9f : 6f, Mathf.Abs(local.z)) : 0f;
                float rest = leg.drop ? 0f : RestHeel(leg);              // lands on its toes when it goes behind
                land += rest; leg.air += rest * 0.0022f * e;
                leg.pitch = Mathf.Lerp(leg.fromPitch, land, e) + (leg.drop ? 0f : 13f * Mathf.Clamp01(local.z) * Mathf.Sin(Mathf.Clamp01(t / 0.6f) * Mathf.PI));
                if (leg.step >= 1f)
                {
                    leg.plantPos = leg.pos; leg.plantYaw = leg.yaw; leg.drop = false;
                    if (_moving || Vector3.ProjectOnPlane(leg.pos - leg.fromPos, Vector3.up).magnitude > 0.08f) Landed(Mathf.Lerp(0.4f, 1f, _pace / 3f));   // putting the feet straight makes no sound
                    bool ready = _want.magnitude > 0.3f && _velocity.magnitude > 2.75f && Vector3.Dot(_velocity, _want.normalized) > 0.3f * _velocity.magnitude;
                    if (ready && !_run) EnterRun(leg);
                }
                return;
            }
            float twist = Mathf.DeltaAngle(yaw, leg.plantYaw);
            float most = Mathf.Lerp(50f, 36f, _crouch);
            if (Mathf.Abs(twist) > most)
            {
                // a fast spin: the standing foot swivels on its ball, the way people do, instead of winding up the leg
                float extra = Mathf.Abs(twist) - most; if (twist > 0f) extra = -extra;
                Vector3 ball = leg.plantPos + Quaternion.Euler(0f, leg.plantYaw, 0f) * Vector3.forward * 0.11f;
                leg.plantPos = ball + Quaternion.AngleAxis(extra, Vector3.up) * (leg.plantPos - ball);
                leg.plantYaw += extra;
            }
            if (Vector3.ProjectOnPlane(home - leg.plantPos, Vector3.up).magnitude > 1.2f) { leg.plantPos = home; leg.plantYaw = yaw; }
            leg.pos = leg.plantPos; leg.yaw = leg.plantYaw;
            // the heel comes up only when the body has moved well past the foot
            float behind = Vector3.Dot(home - leg.plantPos, transform.forward);
            float heel = Mathf.Max(RestHeel(leg), Mathf.Clamp((behind - 0.10f) * 130f, 0f, Mathf.Lerp(24f, 40f, _crouch)));
            leg.pitch = Mathf.Lerp(leg.pitch, heel, 1f - Mathf.Exp(-dt * 18f));
            leg.air = Mathf.Lerp(leg.air, heel * 0.0022f, 1f - Mathf.Exp(-dt * 18f));
        }

        private static void BeginStep(Leg leg)
        {
            leg.fromPos = leg.pos; leg.fromYaw = leg.yaw; leg.fromAir = leg.air; leg.fromPitch = leg.pitch; leg.step = 0f; leg.drop = false;
        }

        private void UpdateLeg(Leg leg, float p, float duty, float reach, Vector3 dir, float dt, Leg other)
        {
            float yaw = transform.eulerAngles.y;
            if (_run) Stride(leg, p, duty, reach, dir, dt, yaw);
            else StepLeg(leg, other, dt);

            // ---- stairs and slopes
            float ground = transform.position.y;
            if (Physics.Raycast(new Vector3(leg.pos.x, transform.position.y + 0.55f, leg.pos.z), Vector3.down, out RaycastHit hit, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
                ground = Mathf.Clamp(hit.point.y, transform.position.y - maxGroundOffset, transform.position.y + maxGroundOffset);
            leg.ground = Mathf.Abs(leg.ground - ground) > 1f ? ground : Mathf.Lerp(leg.ground, ground, 1f - Mathf.Exp(-dt * 20f));

            Vector3 ankle = new Vector3(leg.pos.x, leg.ground + leg.ankleHeight + leg.air, leg.pos.z);
            // a leg cannot stretch: when the foot is far from the hip the heel comes up instead of the foot sliding
            Vector3 hip = leg.upper.position;
            float flat = Vector2.Distance(new Vector2(hip.x, hip.z), new Vector2(ankle.x, ankle.z)), max = leg.length * Mathf.Lerp(Mathf.Lerp(0.992f, 0.965f, Mathf.Max(_runBlend, _moveBlend)), 0.90f, _crouch);
            float mayRise = Mathf.Lerp(0.14f, 0.05f, _crouch);           // crouched knees stay bent
            float lowest = flat < max ? hip.y - Mathf.Sqrt(max * max - flat * flat) : hip.y;
            float raised = Mathf.Max(0f, lowest - ankle.y);
            if (raised > mayRise)
            {
                // out of reach: the foot is dragged along the floor. It must never be lifted towards the hip.
                float height = Mathf.Max(0f, hip.y - ankle.y - mayRise), near = Mathf.Sqrt(Mathf.Max(0.01f, max * max - height * height));
                Vector3 side = new Vector3(ankle.x - hip.x, 0f, ankle.z - hip.z) * (near / Mathf.Max(flat, 0.01f));
                Vector3 pull = new Vector3(hip.x + side.x - ankle.x, 0f, hip.z + side.z - ankle.z);
                ankle += pull; leg.pos += pull; if (!leg.swing && leg.step >= 1f) leg.plantPos += pull;
                raised = mayRise;
            }
            ankle.y += raised;
            bool trailing = Vector3.Dot(ankle - hip, transform.forward) < 0f;
            float footPitch = leg.pitch + Mathf.Min(35f, raised * 220f) * (trailing ? 1f : -0.6f);
            // the knee points between the body and the foot, never sideways out of the hip
            float footTurn = Mathf.DeltaAngle(yaw, leg.yaw);
            Quaternion kneeYaw = Quaternion.AngleAxis(yaw + Mathf.Clamp(footTurn * Mathf.Lerp(0.65f, 0.40f, _crouch) + _yawSmooth * 0.35f, -62f, 62f), Vector3.up);
            TwoBone(leg.upper, leg.lower, leg.foot, ankle, kneeYaw * new Vector3(leg.side * (Mathf.Lerp(0.10f, 0.26f, _crouch) + 0.10f * Mathf.Max(0f, -Stagger(leg))), 0.1f, 1f));
            Quaternion footYaw = Quaternion.AngleAxis(footTurn + leg.side * toeOut, Vector3.up);
            Vector3 footRight = footYaw * transform.right;
            leg.foot.rotation = Quaternion.AngleAxis(footPitch, footRight) * footYaw * body.rotation * leg.footRest;
            if (footPitch > 8f) Turn(leg.toes, footRight, -(footPitch - 8f) * 0.8f);
        }

        /// <summary>Running: the whole stride is made around the hips and turns with them, as in any run animation. On a straight line the foot on the
        /// floor moves back exactly as fast as the player moves forward, so it stands still; in a turn it can never be left behind and pull the leg long.</summary>
        private void Stride(Leg leg, float p, float duty, float reach, Vector3 dir, float dt, float yaw)
        {
            Quaternion face = Quaternion.AngleAxis(yaw + _legYaw, Vector3.up);
            float forward = Mathf.Clamp01(Vector3.Dot(dir, face * Vector3.forward));
            float landAt = _backwards ? 1.12f : Mathf.Lerp(0.88f, 0.66f, _sprint), front = reach * landAt, rear = reach * (2f - landAt);
            float landPitch = _backwards ? 13f : -16f * forward, offPitch = _backwards ? -9f : 46f * forward, offAir = _backwards ? 0.02f : 0.115f * forward;
            float half = Mathf.Lerp(Mathf.Lerp(walkHalfWidth, sprintHalfWidth, _sprint), crouchHalfWidth, _crouch) + 0.16f * _across;
            if (leg.swing && p < leg.lastPhase - 0.3f) Landed(1f);
            leg.lastPhase = p; leg.swing = p >= duty;

            float along, air, pitch, wide = 0f;
            if (!leg.swing)
            {
                float s = p / duty, roll = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, s));
                along = Mathf.Lerp(front, -rear, s);
                air = offAir * roll;
                pitch = landPitch * (1f - Mathf.InverseLerp(0f, 0.2f, s)) + offPitch * roll;
            }
            else
            {
                float t = (p - duty) / (1f - duty), t2 = t * t, t3 = t2 * t, e = Mathf.SmoothStep(0f, 1f, t);
                // follows through behind the body, comes forward, and is already moving back a little when it lands
                float speed = 2f * reach / duty * (1f - duty);
                along = (2f * t3 - 3f * t2 + 1f) * -rear + (t3 - 2f * t2 + t) * -speed * 0.22f + (3f * t2 - 2f * t3) * front + (t3 - t2) * -speed * 0.15f;
                float height = Mathf.Lerp(0.12f, 0.19f, _sprint) * (_backwards ? 0.6f : 1f);
                air = Mathf.Lerp(offAir, 0f, e) + Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI) * height;
                pitch = Mathf.Lerp(offPitch, landPitch, e) + (_backwards ? 0f : 20f * forward * Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI));
                wide = 0.02f * Mathf.Sin(t * Mathf.PI);
            }
            Vector3 centre = body.TransformPoint(new Vector3(0f, 0f, leg.home.z + _feetZ)); centre.y = transform.position.y;
            Vector3 at = centre + dir * along + face * Vector3.right * (leg.side * (half + wide));
            float footYaw = yaw + _legYaw;
            if (leg.join)
            {
                leg.join = false;
                leg.blend = transform.InverseTransformDirection(Vector3.ProjectOnPlane(leg.pos - at, Vector3.up));
                leg.blendYaw = Mathf.DeltaAngle(footYaw, leg.yaw); leg.blendAir = leg.air - air; leg.blendPitch = leg.pitch - pitch;
            }
            float keep = Mathf.Exp(-dt * 11f);
            leg.blend *= keep; leg.blendYaw *= keep; leg.blendAir *= keep; leg.blendPitch *= keep;
            leg.pos = at + transform.TransformDirection(leg.blend); leg.yaw = footYaw + leg.blendYaw;
            leg.air = Mathf.Max(0f, air + leg.blendAir); leg.pitch = pitch + leg.blendPitch;
        }

        /// <summary>Relaxed arm: hangs beside the thigh and swings while walking, rests on the knee when crouched. Wrist stays straight.</summary>
        private void LeftArm(float swing)
        {
            Vector3 shoulder = _armL.position;
            float length = Vector3.Distance(_armL.position, _foreL.position) + Vector3.Distance(_foreL.position, _handL.position);
            Quaternion swinging = Quaternion.AngleAxis(-swing - 5f, transform.right);
            float bend = Mathf.Lerp(0.975f, 0.86f, _sprint * _moveBlend);
            Vector3 hang = shoulder + swinging * (body.TransformDirection(new Vector3(-0.17f, -1f, 0.03f)).normalized * (length * bend));
            Vector3 knee = _left.lower.position + Vector3.up * 0.085f + transform.forward * 0.02f - transform.right * 0.02f;
            float rest = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.95f, _crouch));
            Vector3 target = Vector3.Lerp(hang, knee, rest);
            Vector3 pole = transform.TransformDirection(Vector3.Lerp(new Vector3(-0.30f, 0f, -1f), new Vector3(-0.8f, -0.5f, -0.4f), rest));

            float ab = Vector3.Distance(_armL.position, _foreL.position), bc = length - ab;
            Vector3 to = target - shoulder;
            float d = Mathf.Clamp(to.magnitude, 0.12f, length * 0.995f);
            Vector3 dir = to.normalized, side = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2f * ab * d), -1f, 1f);
            Vector3 elbow = shoulder + dir * (cos * ab) + side * (Mathf.Sqrt(1f - cos * cos) * ab);
            Vector3 fore = (shoulder + dir * d - elbow).normalized;
            Aim(_armL, armRest, armAxis, elbow - shoulder);
            Aim(_foreL, foreRest, foreAxis, fore);
            Aim(_handL, handRest, handAxis, fore + Vector3.down * (0.35f * rest));
        }

        /// <summary>Looking ahead the flashlight script is left alone. Looking down, the beam slides from beside the eye to the lens of the
        /// first-person flashlight, so it no longer paints the player's own belly, and the close floor does not burn out.</summary>
        private void Beam(float down, float dt)
        {
            if (_torch == null) return;
            if (!Mathf.Approximately(_torch.intensity, _dimmed)) _brightness = _torch.intensity;   // the floor or an event set a new value
            _dimmed = _torch.intensity = _brightness;
            if (player.CameraPivot == null) return;
            Transform view = player.CameraPivot, l = _torch.transform;
            _aim = _aim.sqrMagnitude < 0.5f ? view.forward : Vector3.Slerp(_aim, view.forward, 1f - Mathf.Exp(-dt * 16f)).normalized;   // the beam trails the eyes a little
            if (down < 0.001f) return;
            float distance = Physics.Raycast(view.position, view.forward, out RaycastHit seen, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? Mathf.Max(0.4f, seen.distance) : 8f;
            _spotDist = Mathf.Lerp(_spotDist, distance, 1f - Mathf.Exp(-dt * 12f));
            Vector3 offset = lensInView; offset.z = Mathf.Min(offset.z, distance - 0.35f);          // never inside a wall
            Vector3 lens = view.TransformPoint(offset);
            Vector3 spot = view.position + _aim * _spotDist;
            l.SetPositionAndRotation(Vector3.Lerp(l.position, lens, down), Quaternion.Slerp(l.rotation, Quaternion.LookRotation(spot - lens, view.up), down));
            float near = Mathf.Clamp01((spot - lens).magnitude / beamDistance);
            _dimmed = _torch.intensity = _brightness * Mathf.Lerp(1f, near * near, down);
        }

        /// <summary>Never drawn, only its shadow is seen: elbow bent, the flashlight held in front of the waist, a little higher or lower with the view.
        /// The target belongs to the body, not to the camera, so the arm can never be pulled long.</summary>
        private void RightArm()
        {
            float tilt = Mathf.Clamp(player.CurrentPitch, -35f, 35f) / 35f;
            Vector3 shoulder = _armR.position, target = shoulder + transform.TransformDirection(new Vector3(0.02f, -0.30f - 0.09f * tilt, 0.31f - 0.04f * Mathf.Abs(tilt)));
            Vector3 pole = transform.TransformDirection(new Vector3(0.5f, -1f, -0.35f));
            float ab = Vector3.Distance(_armR.position, _foreR.position), bc = Vector3.Distance(_foreR.position, _handR.position);
            Vector3 to = target - shoulder;
            float d = Mathf.Clamp(to.magnitude, 0.12f, (ab + bc) * 0.995f);
            Vector3 dir = to.normalized, side = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2f * ab * d), -1f, 1f);
            Vector3 elbow = shoulder + dir * (cos * ab) + side * (Mathf.Sqrt(1f - cos * cos) * ab);
            Vector3 fore = (shoulder + dir * d - elbow).normalized;
            Aim(_armR, armRestR, armAxisR, elbow - shoulder);
            Aim(_foreR, foreRestR, foreAxisR, fore);
            Aim(_handR, handRestR, handAxisR, fore);
        }

        // Turn a bone from its T-pose by the shortest way, so the forearm never twists.
        private void Aim(Transform bone, Quaternion rest, Vector3 axis, Vector3 direction)
        {
            Vector3 from = body.TransformDirection(axis);
            bone.rotation = Quaternion.FromToRotation(from, direction.normalized) * body.rotation * rest;
        }

        private static void Turn(Transform bone, Vector3 axis, float degrees)
        {
            if (bone != null && Mathf.Abs(degrees) > 0.01f) bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }

        private static void TwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole)
        {
            float ab = Vector3.Distance(a.position, b.position), bc = Vector3.Distance(b.position, c.position);
            Vector3 to = target - a.position;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(ab - bc) + 0.01f, (ab + bc) * 0.998f);
            if (to.sqrMagnitude < 1e-6f) return;
            Vector3 dir = to.normalized;
            Vector3 side = Vector3.ProjectOnPlane(pole, dir).normalized;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2f * ab * d), -1f, 1f);
            Vector3 joint = a.position + dir * (cos * ab) + side * (Mathf.Sqrt(1f - cos * cos) * ab);
            a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + dir * d - b.position) * b.rotation;
        }
    }
}
