using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace DeadOrbit
{
    /// <summary>
    /// Thumbstick locomotion that reads the Quest controllers directly (no Input System actions):
    /// left stick = walk (head relative, blocked by walls), right stick left/right = snap turn.
    /// Replaces the old XRI 2.x move/turn providers of the copied rig, which did not respond on Quest.
    /// Teleport (right stick forward) is left to the rig.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class StickLocomotion : MonoBehaviour
    {
        public XROrigin origin;
        public CharacterController body;
        public float moveSpeed = 1.6f;
        public float snapAngle = 30f;
        public float deadZone = 0.2f;
        public bool smoothTurn;
        public float smoothTurnSpeed = 70f;

        public bool Walking { get; private set; }
        bool _snapReady = true;
        float _fallSpeed;
        readonly List<InputDevice> _devices = new List<InputDevice>();

        void Reset()
        {
            origin = GetComponent<XROrigin>();
            body = GetComponent<CharacterController>();
        }

        Vector2 Stick(XRNode node)
        {
            _devices.Clear();
            InputDevices.GetDevicesAtXRNode(node, _devices);
            foreach (var d in _devices)
            {
                Vector2 v;
                if (d.isValid && d.TryGetFeatureValue(CommonUsages.primary2DAxis, out v)) return v;
            }
            return Vector2.zero;
        }

        void Update()
        {
            if (!origin) return;
            var cam = origin.Camera ? origin.Camera.transform : null;
            if (!cam) return;
            float dt = Time.deltaTime;

            // ---- walk
            Vector2 l = Stick(XRNode.LeftHand);
            if (l.magnitude < deadZone) l = Vector2.zero;
            Walking = l != Vector2.zero;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            Vector3 move = (fwd * l.y + right * l.x) * moveSpeed;

            if (body && body.enabled)
            {
                // keep the capsule under the head before moving it
                Vector3 head = origin.transform.InverseTransformPoint(cam.position);
                body.height = Mathf.Clamp(head.y, 1.0f, 2.0f);
                body.center = new Vector3(head.x, body.height / 2f + body.skinWidth, head.z);
                _fallSpeed = body.isGrounded ? 0.5f : Mathf.Min(_fallSpeed + 9.8f * dt, 6f);
                body.Move((move + Vector3.down * _fallSpeed) * dt);
            }
            else origin.transform.position += move * dt;

            // ---- turn (x axis only, so pushing forward still teleports)
            Vector2 r = Stick(XRNode.RightHand);
            if (smoothTurn)
            {
                if (Mathf.Abs(r.x) > deadZone)
                    origin.RotateAroundCameraUsingOriginUp(r.x * smoothTurnSpeed * dt);
            }
            else
            {
                if (_snapReady && Mathf.Abs(r.x) > 0.7f && Mathf.Abs(r.x) > Mathf.Abs(r.y))
                {
                    origin.RotateAroundCameraUsingOriginUp(Mathf.Sign(r.x) * snapAngle);
                    _snapReady = false;
                }
                else if (Mathf.Abs(r.x) < 0.3f) _snapReady = true;
            }
        }
    }
}
