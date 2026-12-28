using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AllOfTheLights
{
    /// <summary>
    /// Floor 25 (777) Multi-Lift Dead Mall hallucination elevator (Idea #8).
    /// Visually identical to the brushed-steel persistent elevator except subtle uncanny tells
    /// (glitched floor code, dead lantern). Interacting triggers a smooth door-close black fade
    /// and silently loops the player back to the food-court entrance — uncanny dread, ZERO death.
    /// </summary>
    public class Act5FakeElevator : MonoBehaviour, IInteractable
    {
        [SerializeField] private Vector3 loopReturnWorldPos = new Vector3(0f, 0.05f, 76f);
        [SerializeField] private float loopReturnYaw = 0f;
        [SerializeField] private string glitchedCode = "7777";
        [SerializeField] private AudioClip hollowDingClip;

        private bool _looping;
        private AudioSource _audio;

        public void Configure(Vector3 returnPos, float returnYaw, string code, AudioClip ding = null)
        {
            loopReturnWorldPos = returnPos;
            loopReturnYaw = returnYaw;
            glitchedCode = code;
            hollowDingClip = ding;
        }

        private void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 1f;
            _audio.maxDistance = 16f;
        }

        public string GetPromptText() => _looping ? string.Empty : $"[E] Select Floor ({glitchedCode})";

        public bool CanInteract() => !_looping;

        public void Interact(GameObject interactor)
        {
            if (_looping) return;
            StartCoroutine(HallucinationLoopRoutine());
        }

        private IEnumerator HallucinationLoopRoutine()
        {
            _looping = true;
            var glm = GameLoopManager.Instance;
            var pc = glm != null ? glm.Player : FindFirstObjectByType<PlayerController>();

            if (pc != null) pc.SetInputEnabled(false);

            // Off-pitch eerie hollow ding!
            var clip = hollowDingClip != null ? hollowDingClip : ProceduralAudioBank.ElevatorDingClip;
            if (clip != null)
            {
                _audio.pitch = 0.72f;
                _audio.volume = 0.55f * GameSettingsManager.SfxVolumeScale;
                _audio.PlayOneShot(clip);
            }

            // Lightweight temporary black fade overlay
            var canvasGo = new GameObject("FakeLift_FadeCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            var imgGo = new GameObject("Fade");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            // Fade to black (0.55s)
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                img.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / 0.55f));
                yield return null;
            }
            yield return new WaitForSeconds(0.45f);

            // Silently teleport player back to the plaza entrance facing the 5 lifts again!
            if (pc != null)
            {
                var cc = pc.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                pc.transform.SetPositionAndRotation(loopReturnWorldPos, Quaternion.Euler(0f, loopReturnYaw, 0f));
                if (cc != null) cc.enabled = true;
                Physics.SyncTransforms();
            }

            yield return new WaitForSeconds(0.20f);
            if (pc != null) pc.SetInputEnabled(true);

            // Fade back in (0.65s)
            t = 0f;
            while (t < 0.65f)
            {
                t += Time.deltaTime;
                img.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / 0.65f));
                yield return null;
            }

            Destroy(canvasGo);
            _looping = false;
        }
    }
}
