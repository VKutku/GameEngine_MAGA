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

        public static ExtractionPoint ActivePoint { get; private set; }

        public bool IsPlayerInside { get; private set; }
        public string PointName => pointName;

        public event Action<ExtractionPoint> OnPlayerEntered;
        public event Action<ExtractionPoint> OnPlayerExited;

        public void Initialize(string label, Light lightRef)
        {
            pointName = label;
            indicatorLight = lightRef;
            if (indicatorLight != null)
                indicatorLight.intensity = idleLightIntensity;
        }

        private void OnDisable()
        {
            IsPlayerInside = false;
            if (ActivePoint == this)
                ActivePoint = null;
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
            ActivePoint = this;
            OnPlayerEntered?.Invoke(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayer(other)) return;

            IsPlayerInside = false;
            if (ActivePoint == this)
                ActivePoint = null;
            OnPlayerExited?.Invoke(this);
        }

        private static bool IsPlayer(Collider other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null;
        }
    }
}
