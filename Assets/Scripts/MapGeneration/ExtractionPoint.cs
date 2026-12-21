using System;
using UnityEngine;

namespace LowPolyMapGen
{
    public class ExtractionPoint : MonoBehaviour
    {
        [SerializeField] private string pointName = "Extraction Point";
        [SerializeField] private Light indicatorLight;
        [SerializeField] private float idleLightIntensity = 2f;
        [SerializeField] private float activeLightIntensity = 7f;

        public bool IsPlayerInside { get; private set; }
        public string PointName => pointName;

        public event Action<ExtractionPoint> OnPlayerEntered;
        public event Action<ExtractionPoint> OnPlayerExited;

        private GUIStyle _titleStyle;
        private GUIStyle _subStyle;

        public void Initialize(string label, Light lightRef)
        {
            pointName = label;
            indicatorLight = lightRef;
            if (indicatorLight != null)
            {
                indicatorLight.intensity = idleLightIntensity;
            }
        }

        private void Update()
        {
            if (indicatorLight == null) return;

            float target = IsPlayerInside
                ? activeLightIntensity
                : idleLightIntensity + Mathf.Sin(Time.time * 2.5f) * 0.6f;

            indicatorLight.intensity = Mathf.Lerp(indicatorLight.intensity, target, 8f * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayer(other)) return;

            IsPlayerInside = true;
            OnPlayerEntered?.Invoke(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayer(other)) return;

            IsPlayerInside = false;
            OnPlayerExited?.Invoke(this);
        }

        private static bool IsPlayer(Collider other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null;
        }

        private void OnGUI()
        {
            if (!IsPlayerInside) return;

            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 22,
                    fontStyle = FontStyle.Bold
                };
                _titleStyle.normal.textColor = new Color(0.25f, 1f, 0.45f);
            }

            if (_subStyle == null)
            {
                _subStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14
                };
                _subStyle.normal.textColor = Color.white;
            }

            float boxW = 340f;
            float boxH = 74f;
            float boxX = (Screen.width - boxW) * 0.5f;
            float boxY = Screen.height - 140f;

            GUI.Box(new Rect(boxX, boxY, boxW, boxH), "");
            GUI.Label(new Rect(boxX, boxY + 10f, boxW, 30f), "EXTRACTION POINT", _titleStyle);
            GUI.Label(new Rect(boxX, boxY + 42f, boxW, 24f), $"{pointName} — Exit Zone", _subStyle);
        }
    }
}
