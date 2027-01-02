using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// The mannequin with joints, for the scene at the lift doors (LobbyChase): it bends down into the gap, looks at the player, and its arms follow its hands.
    /// Put together by LobbyChaseBuilder from the shells of the lunging mannequin. All lengths are those of the plain mannequin; the root carries the scale.
    /// </summary>
    public class ChaseGrabber : MonoBehaviour
    {
        [SerializeField] private Transform torso, head;
        [Tooltip("0: its left arm (-X), 1: its right arm (+X). Limbs run along +Z from their joint.")]
        [SerializeField] private Transform[] upper = new Transform[2], fore = new Transform[2], elbows = new Transform[2];
        [Tooltip("In the torso's space.")]
        [SerializeField] private Vector3[] shoulders = new Vector3[2];
        [SerializeField] private float[] upperLength = new float[2], foreLength = new float[2];

        private Vector3 _eyesOffset = new Vector3(0.035f, 0.08f, 0.06f);

        public Transform Head => head;
        public Vector3 Eyes => head.TransformPoint(_eyesOffset);
        public Vector3 Shoulder(int side) => torso.TransformPoint(shoulders[side]);

        /// <summary>feet and facing in the world; lean, twist, tilt of the body in degrees; lookAt: what the head turns to; roll: head to one side.</summary>
        public void Body(Vector3 feet, Vector3 facing, float lean, float twist, float tilt, Vector3 lookAt, float roll)
        {
            transform.SetPositionAndRotation(feet, Quaternion.LookRotation(facing));
            torso.localRotation = Quaternion.Euler(lean, twist, tilt);
            Vector3 to = lookAt - Eyes;
            Quaternion look = Quaternion.LookRotation(to.sqrMagnitude > 1e-4f ? to : facing);
            head.rotation = Quaternion.RotateTowards(torso.rotation, look, 78f) * Quaternion.Euler(0f, 0f, roll);
        }

        /// <summary>Bends one arm so that it ends at the wrist, longer than it should be if it has to.</summary>
        public void Reach(int side, Vector3 wrist, Vector3 elbowTo)
        {
            float size = transform.lossyScale.y, a = upperLength[side] * size, b = foreLength[side] * size;
            Vector3 from = Shoulder(side), line = wrist - from;
            float d = Mathf.Max(0.02f, line.magnitude), longer = Mathf.Max(1f, d / ((a + b) * 0.985f));
            a *= longer; b *= longer;
            Vector3 dir = line / d;
            float along = Mathf.Clamp((a * a - b * b + d * d) / (2f * d), -a, a), out_ = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 side_ = Vector3.ProjectOnPlane(elbowTo, dir);
            Vector3 elbow = from + dir * along + (side_.sqrMagnitude > 1e-5f ? side_.normalized : Vector3.down) * out_;
            upper[side].SetPositionAndRotation(from, Quaternion.LookRotation(elbow - from, -elbowTo)); upper[side].localScale = new Vector3(1f, 1f, longer);
            fore[side].SetPositionAndRotation(elbow, Quaternion.LookRotation(wrist - elbow, -elbowTo)); fore[side].localScale = new Vector3(1f, 1f, longer);
            elbows[side].position = elbow;
        }
    }
}
