using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Act 5 Single Relocating Lift (uses real Elevator PBR cabin textures & normal ride transition!).
    /// - There is physically only ONE lift instance per floor.
    /// - On floors with an entryAnchor (404, B-∞), arriving from the previous floor places the lift
    ///   at entryAnchor with the player standing INSIDE the real brushed-steel cabin.
    /// - Doors ding & slide open. Once the player steps out (> relocateMinDistance) AND turns away
    ///   so the entryAnchor is completely outside the camera view, this SAME lift silently relocates
    ///   to exitAnchor at the far end of the map! Turning back reveals an empty wall.
    /// - At exitAnchor, once all floor switches (0-3) are turned off, doors unlock & open.
    ///   Interacting triggers a normal elevator ride: doors close -> cabin ride hum & gentle sway ->
    ///   seamless fade swap -> arrives INSIDE the next floor's cabin at its entryAnchor!
    /// </summary>
    public class Act5ExitLift : MonoBehaviour, IInteractable
    {
        [Header("Navigation")]
        [SerializeField] private string targetFloorId = "floor_21";
        [SerializeField] private string destinationLabel = "404";
        [SerializeField] private int requiredSwitchesOverride = -1;

        [Header("Relocating Single-Lift Anchors (Floor-local)")]
        [SerializeField] private bool hasEntryAnchor;
        [SerializeField] private Vector3 entryLocalPos;
        [SerializeField] private float entryLocalYaw;
        [SerializeField] private Vector3 exitLocalPos;
        [SerializeField] private float exitLocalYaw = 180f;
        [SerializeField] private float relocateMinDistance = 3.6f;

        [Header("Visuals & Audio")]
        [SerializeField] private Transform leftDoor;
        [SerializeField] private Transform rightDoor;
        [SerializeField] private Renderer lanternRenderer;
        [SerializeField] private Light lanternLight;
        [SerializeField] private Light cabinLight;
        [SerializeField] private float doorSlideOffset = 0.78f;
        [SerializeField] private float doorAnimDuration = 0.85f;
        [SerializeField] private float rideTravelDuration = 2.15f;

        private bool _unlocked;
        private bool _transitioning;
        private bool _atExit = true;
        private bool _awaitingRelocate;
        private bool _doorsOpen;
        private Vector3 _leftClosed;
        private Vector3 _rightClosed;
        private AudioSource _rideAudioSource;
        private Coroutine _doorRoutine;
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public bool IsUnlocked => _unlocked;
        public bool HasEntryAnchor => hasEntryAnchor;
        public bool IsAtExit => _atExit;

        public void Configure(
            string targetId,
            string label,
            Transform lDoor,
            Transform rDoor,
            Renderer lantern,
            Light lLight,
            Light cLight,
            bool useEntryAnchor,
            Vector3 entryPos,
            float entryYaw,
            Vector3 exitPos,
            float exitYaw)
        {
            targetFloorId = targetId;
            destinationLabel = label;
            leftDoor = lDoor;
            rightDoor = rDoor;
            lanternRenderer = lantern;
            lanternLight = lLight;
            cabinLight = cLight;
            hasEntryAnchor = useEntryAnchor;
            entryLocalPos = entryPos;
            entryLocalYaw = entryYaw;
            exitLocalPos = exitPos;
            exitLocalYaw = exitYaw;
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (leftDoor != null) _leftClosed = leftDoor.localPosition;
            if (rightDoor != null) _rightClosed = rightDoor.localPosition;

            _rideAudioSource = gameObject.AddComponent<AudioSource>();
            _rideAudioSource.clip = ProceduralAudioBank.ElevatorRideLoopClip;
            _rideAudioSource.loop = true;
            _rideAudioSource.playOnAwake = false;
            _rideAudioSource.spatialBlend = 0f;
            _rideAudioSource.volume = 0.55f * GameSettingsManager.SfxVolumeScale;
        }

        private void Start()
        {
            var glm = GameLoopManager.Instance;
            if (glm != null)
            {
                glm.OnSwitchFlipped += HandleSwitchFlipped;
                glm.OnLastSwitchTriggered += HandleLastSwitch;
            }
            if (_atExit) RefreshUnlockState();
        }

        private void OnDestroy()
        {
            var glm = GameLoopManager.Instance;
            if (glm != null)
            {
                glm.OnSwitchFlipped -= HandleSwitchFlipped;
                glm.OnLastSwitchTriggered -= HandleLastSwitch;
            }
        }

        private void Update()
        {
            if (!_awaitingRelocate || _transitioning || !hasEntryAnchor) return;

            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            if (player == null) return;

            Camera cam = player.PlayerCamera != null ? player.PlayerCamera : Camera.main;
            Vector3 liftWorld = transform.position + transform.up * 1.35f;
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude < relocateMinDistance) return;

            if (cam != null && IsEntryVisibleToCamera(cam, liftWorld)) return;

            // Player walked out AND is not looking back -> silently move this exact lift to exitAnchor!
            RelocateToExit(silent: false);
        }

        private bool IsEntryVisibleToCamera(Camera cam, Vector3 center)
        {
            Vector3 toLift = center - cam.transform.position;
            if (toLift.sqrMagnitude < 0.01f) return true;
            float dot = Vector3.Dot(cam.transform.forward, toLift.normalized);
            if (dot < 0.05f) return false;

            // Generous bounding box around cabin so doors/frame never pop out at screen edge!
            Bounds b = new Bounds(center, new Vector3(3.1f, 3.2f, 3.1f));
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            return GeometryUtility.TestPlanesAABB(planes, b);
        }

        /// <summary>
        /// Places this single lift at entryAnchor, teleports player inside cabin facing outward,
        /// dings & opens sliding doors, and arms look-away relocation to exitAnchor.
        /// </summary>
        public void PlaceAtEntryAndOpen(PlayerController player)
        {
            if (!hasEntryAnchor)
            {
                RelocateToExit(silent: true);
                return;
            }

            _atExit = false;
            _awaitingRelocate = true;
            transform.localPosition = entryLocalPos;
            transform.localRotation = Quaternion.Euler(0f, entryLocalYaw, 0f);
            SetDoorsInstant(open: false);
            ApplyLanternVisual(unlocked: true);

            if (player != null)
            {
                Vector3 insidePos = transform.TransformPoint(new Vector3(0f, 0.06f, -0.52f));
                player.Teleport(insidePos, transform.eulerAngles.y, 0f);
            }

            StartCoroutine(ArrivalOpenRoutine());
        }

        private IEnumerator ArrivalOpenRoutine()
        {
            yield return new WaitForSeconds(0.28f);
            ProceduralAudioBank.PlayElevatorDing(transform.position);
            yield return new WaitForSeconds(0.18f);
            AnimateDoors(open: true);
        }

        public void RelocateToExit(bool silent)
        {
            _awaitingRelocate = false;
            _atExit = true;
            transform.localPosition = exitLocalPos;
            transform.localRotation = Quaternion.Euler(0f, exitLocalYaw, 0f);
            if (!silent)
                ProceduralAudioBank.PlayElevatorDoors(transform.position); // subtle distant mechanical shift
            RefreshUnlockState();
        }

        private void HandleSwitchFlipped(int off, int total)
        {
            if (_atExit) RefreshUnlockState();
        }

        private void HandleLastSwitch()
        {
            if (!_atExit) return;
            SetUnlocked(true, playDing: true);
        }

        public void RefreshUnlockState()
        {
            var glm = GameLoopManager.Instance;
            int total = requiredSwitchesOverride >= 0 ? requiredSwitchesOverride : (glm != null ? glm.TotalSwitches : 0);
            int off = glm != null ? glm.SwitchedOffCount : 0;
            bool shouldUnlock = total <= 0 || off >= total;
            SetUnlocked(shouldUnlock, playDing: false);
        }

        private void SetUnlocked(bool state, bool playDing)
        {
            if (_unlocked == state && !playDing)
            {
                ApplyLanternVisual(state);
                SetDoorsInstant(open: state);
                return;
            }
            _unlocked = state;
            ApplyLanternVisual(state);
            if (state)
            {
                if (playDing) ProceduralAudioBank.PlayElevatorDing(transform.position);
                AnimateDoors(open: true);
            }
            else
            {
                SetDoorsInstant(open: false);
            }
        }

        private void SetDoorsInstant(bool open)
        {
            if (_doorRoutine != null) { StopCoroutine(_doorRoutine); _doorRoutine = null; }
            _doorsOpen = open;
            float off = open ? doorSlideOffset : 0f;
            if (leftDoor != null) leftDoor.localPosition = _leftClosed + new Vector3(-off, 0f, 0f);
            if (rightDoor != null) rightDoor.localPosition = _rightClosed + new Vector3(off, 0f, 0f);
        }

        private void AnimateDoors(bool open)
        {
            if (_doorRoutine != null) StopCoroutine(_doorRoutine);
            _doorRoutine = StartCoroutine(DoorSlideRoutine(open));
        }

        private IEnumerator DoorSlideRoutine(bool open)
        {
            ProceduralAudioBank.PlayElevatorDoors(transform.position);
            Vector3 lStart = leftDoor != null ? leftDoor.localPosition : Vector3.zero;
            Vector3 rStart = rightDoor != null ? rightDoor.localPosition : Vector3.zero;
            float off = open ? doorSlideOffset : 0f;
            Vector3 lEnd = _leftClosed + new Vector3(-off, 0f, 0f);
            Vector3 rEnd = _rightClosed + new Vector3(off, 0f, 0f);

            float t = 0f;
            while (t < doorAnimDuration)
            {
                t += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / doorAnimDuration));
                if (leftDoor != null) leftDoor.localPosition = Vector3.Lerp(lStart, lEnd, u);
                if (rightDoor != null) rightDoor.localPosition = Vector3.Lerp(rStart, rEnd, u);
                yield return null;
            }
            if (leftDoor != null) leftDoor.localPosition = lEnd;
            if (rightDoor != null) rightDoor.localPosition = rEnd;
            _doorsOpen = open;
            _doorRoutine = null;
        }

        private void ApplyLanternVisual(bool unlocked)
        {
            Color col = unlocked ? ArtPalette.SignalSafeExit : ArtPalette.SignalDanger;
            if (lanternRenderer != null)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                lanternRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, col);
                _mpb.SetColor(EmissionColorId, col * (unlocked ? 2.4f : 1.0f));
                lanternRenderer.SetPropertyBlock(_mpb);
            }
            if (lanternLight != null)
            {
                lanternLight.color = col;
                lanternLight.intensity = unlocked ? 5.5f : 2.2f;
            }
            if (cabinLight != null)
            {
                cabinLight.color = ArtPalette.LightElevatorCabin;
                cabinLight.intensity = unlocked ? 12.2f : 8.2f;
            }
        }

        public string GetPromptText()
        {
            if (_transitioning || !_atExit) return string.Empty;
            if (!_unlocked)
            {
                var glm = GameLoopManager.Instance;
                int rem = glm != null ? glm.RemainingSwitches : 1;
                return $"Locked — {rem} Switch{(rem == 1 ? "" : "es")} Remaining";
            }
            return string.IsNullOrEmpty(targetFloorId)
                ? "[E] End of Act 5 Preview"
                : $"[E] Ride Lift — {destinationLabel}";
        }

        public bool CanInteract() => !_transitioning && _atExit;

        public void Interact(GameObject interactor)
        {
            if (_transitioning || !_atExit) return;
            if (!_unlocked)
            {
                ProceduralAudioBank.PlayElevatorLocked(transform.position);
                return;
            }
            if (string.IsNullOrEmpty(targetFloorId))
            {
                ProceduralAudioBank.PlayElevatorDing(transform.position);
                Debug.Log("[Act5ExitLift] Reached end of current Act 5 level-design preview!");
                return;
            }
            StartCoroutine(NormalRideTransitionRoutine());
        }

        /// <summary>
        /// Normal elevator ride between Act 5 floors:
        /// Step into cabin -> button click -> doors slide shut -> ride rumble & micro sway inside
        /// real brushed-steel cabin -> brief black crossfade swap -> arrive INSIDE next floor's cabin!
        /// </summary>
        private IEnumerator NormalRideTransitionRoutine()
        {
            _transitioning = true;
            var glm = GameLoopManager.Instance;
            var player = glm != null ? glm.Player : null;
            glm?.Interactor?.SetInteractionEnabled(false);
            ProceduralAudioBank.PlayElevatorButtonClick(transform.position, heavy: true);

            // Guide player cleanly inside the cabin center facing the doors
            if (player != null)
            {
                player.SetInputEnabled(false);
                Vector3 insidePos = transform.TransformPoint(new Vector3(0f, 0.06f, -0.52f));
                player.Teleport(insidePos, transform.eulerAngles.y, 0f);
            }

            // 1. Slide sliding steel doors smoothly closed
            yield return StartCoroutine(DoorSlideRoutine(open: false));

            // 2. Real elevator ride motor loop + gentle sway inside the lit brushed-steel cabin!
            if (_rideAudioSource != null)
            {
                _rideAudioSource.clip = ProceduralAudioBank.ElevatorRideLoopClip;
                _rideAudioSource.time = 0f;
                _rideAudioSource.volume = 0.58f * GameSettingsManager.SfxVolumeScale;
                _rideAudioSource.Play();
            }

            float rt = 0f;
            float baseCabinInt = cabinLight != null ? cabinLight.intensity : 12.2f;
            while (rt < rideTravelDuration)
            {
                rt += Time.deltaTime;
                float env = Mathf.Sin(Mathf.Clamp01(rt / rideTravelDuration) * Mathf.PI);
                if (player != null)
                {
                    float swayY = Mathf.Sin(rt * 22f) * 0.008f * env;
                    float swayX = Mathf.Sin(rt * 11f) * 0.006f * env;
                    float roll = Mathf.Sin(rt * 6.5f) * 0.45f * env;
                    player.SetCutsceneAdditiveFX(new Vector3(swayX, swayY, 0f), roll, 0f);
                }
                if (cabinLight != null)
                {
                    float hum = 1f - 0.08f * Mathf.Clamp01(Mathf.PerlinNoise(rt * 4.5f, 1.3f));
                    cabinLight.intensity = baseCabinInt * hum;
                }
                yield return null;
            }
            if (player != null) player.ClearCutsceneAdditiveFX();
            if (cabinLight != null) cabinLight.intensity = baseCabinInt;

            // 3. Persistent black crossfade host ONLY for the seamless floor swap (so cabin swap never pops!)
            var host = new GameObject("__Act5RideFade");
            Object.DontDestroyOnLoad(host);
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 260;
            var imgGo = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(host.transform, false);
            var rect = imgGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var img = imgGo.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;

            float f = 0f;
            while (f < 0.35f)
            {
                f += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f / 0.35f));
                img.color = new Color(0f, 0f, 0f, u);
                if (_rideAudioSource != null) _rideAudioSource.volume = Mathf.Lerp(0.58f, 0.15f, u) * GameSettingsManager.SfxVolumeScale;
                yield return null;
            }

            if (_rideAudioSource != null) _rideAudioSource.Stop();

            // 4. Find destination floor by ID and spawn player INSIDE its real brushed-steel cabin!
            int targetIdx = -1;
            if (glm != null && glm.FloorSequence != null)
            {
                for (int i = 0; i < glm.FloorSequence.Count; i++)
                {
                    if (glm.FloorSequence[i] != null && glm.FloorSequence[i].floorId == targetFloorId)
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }

            var runner = host.AddComponent<FadeOutDestroyer>();
            if (targetIdx >= 0 && glm != null)
            {
                glm.LoadFloor(targetIdx, spawnInsideElevator: true);
                glm.NotifyFloorDoorsOpened();
            }
            runner.BeginFadeOut(img);
        }

        private class FadeOutDestroyer : MonoBehaviour
        {
            public void BeginFadeOut(Image img) => StartCoroutine(Run(img));
            private IEnumerator Run(Image img)
            {
                yield return new WaitForSeconds(0.22f);
                float t = 0f;
                while (t < 0.45f)
                {
                    t += Time.deltaTime;
                    img.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f)));
                    yield return null;
                }
                Destroy(gameObject);
            }
        }
    }
}
