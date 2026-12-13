using TMPro;
using UnityEngine;

namespace DeadOrbit
{
    /// <summary>
    /// Puts a pictogram above a console's sign and keeps it the sign's colour (red = no power,
    /// amber = do this, green = done), so the sign reads at a glance without reading the words.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LabelIcon : MonoBehaviour
    {
        public int icon = Icons.Power;
        [Tooltip("Icon height compared with one line of the sign's text.")]
        public float scale = 1.6f;

        TMP_Text _label;
        Renderer _icon;

        void Start()
        {
            _label = GetComponent<TMP_Text>();
            float line = _label.fontSize * 0.1f;             // a TextMeshPro line is about fontSize / 10 units tall
            _icon = Icons.Make("Icon", transform, Vector3.zero, line * scale, 2, _label.color, Color.clear,
                               Resources.Load<Texture2D>("DO_Icons"), icon);
            Place();
        }

        void LateUpdate()
        {
            if (!_icon) return;
            _icon.sharedMaterial.SetColor("_Color", _label.color);
            Place();
        }

        void Place()
        {
            _label.ForceMeshUpdate();
            Bounds b = _label.textBounds;
            float top = b.size.y > 0.0001f ? b.max.y : _label.fontSize * 0.06f;
            float s = _icon.transform.localScale.y;
            _icon.transform.localPosition = new Vector3(b.size.y > 0.0001f ? b.center.x : 0f, top + s * 0.65f, -0.002f);
        }
    }
}
