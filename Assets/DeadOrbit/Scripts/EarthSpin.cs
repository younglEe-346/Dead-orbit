using UnityEngine;

namespace DeadOrbit
{
    /// <summary>Very slow rotation of the Earth seen from the Cupola.</summary>
    public class EarthSpin : MonoBehaviour
    {
        public float degreesPerSecond = 0.6f;
        void Update() { transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.Self); }
    }
}
