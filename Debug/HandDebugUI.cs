using UnityEngine;
using UnityEngine.UI;

namespace TactFeedback
{
    public class HandDebugUI : MonoBehaviour
    {
        [Header("Refs")]
        public ContactAnalyzer analyzer;

        [Header("Zone Images (assign in order: Thumb, Index, Middle, Ring, Pinky, IndexMid, MiddleMid, Palm, Wrist)")]
        public Image[] zoneImages = new Image[9];

        [Header("Info Text")]
        public Text interactionTypeText;
        public Text strengthText;
        public Text materialText;
        public Text zoneText;

        [Header("Colors")]
        public Color colorIdle    = new Color(0.2f, 0.2f, 0.2f, 0.6f);
        public Color colorTouch   = new Color(1.0f, 0.9f, 0.1f, 1f);
        public Color colorSlide   = new Color(1.0f, 0.5f, 0.0f, 1f);
        public Color colorHold    = new Color(0.9f, 0.1f, 0.1f, 1f);
        public Color colorRelease = new Color(0.2f, 0.2f, 0.2f, 0.6f);

        static readonly string[] ZoneNames =
        {
            "Thumb", "Index", "Middle", "Ring", "Pinky",
            "IndexMid", "MiddleMid", "Palm", "Wrist"
        };

        void Update()
        {
            if (analyzer == null) return;

            var evt = analyzer.lastEvent;
            Color activeColor = EventColor(evt.type);

            // Update zone images
            for (int i = 0; i < zoneImages.Length; i++)
            {
                if (zoneImages[i] == null) continue;
                bool active = ((evt.activatedZonesMask >> i) & 1) == 1
                              && evt.type != InteractionType.Release;
                zoneImages[i].color = active ? activeColor : colorIdle;
            }

            // Update text
            if (interactionTypeText != null)
                interactionTypeText.text = evt.type.ToString();

            if (strengthText != null)
                strengthText.text = $"Strength: {evt.strength:F2}";

            if (materialText != null)
                materialText.text = evt.type != InteractionType.Release
                    ? $"{evt.objectProperties.type}  H:{evt.objectProperties.hardness:F1}  T:{evt.objectProperties.texture:F1}"
                    : "—";

            if (zoneText != null)
                zoneText.text = ActiveZoneNames(evt.activatedZonesMask);
        }

        Color EventColor(InteractionType type) => type switch
        {
            InteractionType.Touch  => colorTouch,
            InteractionType.Slide  => colorSlide,
            InteractionType.Hold   => colorHold,
            _                      => colorRelease,
        };

        string ActiveZoneNames(int mask)
        {
            if (mask == 0) return "—";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < ZoneNames.Length; i++)
                if (((mask >> i) & 1) == 1)
                { if (sb.Length > 0) sb.Append(", "); sb.Append(ZoneNames[i]); }
            return sb.ToString();
        }
    }
}
