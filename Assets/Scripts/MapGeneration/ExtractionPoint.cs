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
        [SerializeField, Min(1f)] private float interactionRadius = 3.2f;

        public static ExtractionPoint ActivePoint { get; private set; }

        public bool IsPlayerInside { get; private set; }
        public string PointName => pointName;

        public event Action<ExtractionPoint> OnPlayerEntered;
        public event Action<ExtractionPoint> OnPlayerExited;

        private Transform playerTransform;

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
            UpdateProximity();

            if (indicatorLight == null) return;

            float target = IsPlayerInside
                ? activeLightIntensity
                : idleLightIntensity + Mathf.Sin(Time.time * 2.5f) * 0.6f;

            indicatorLight.intensity = Mathf.Lerp(indicatorLight.intensity, target, 8f * Time.deltaTime);
        }

        private void UpdateProximity()
        {
            if (playerTransform == null)
            {
                PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
                if (pm != null) playerTransform = pm.transform;
                else return;
            }

            Vector3 delta = playerTransform.position - transform.position;
            bool closeEnough = Mathf.Abs(delta.y) <= 2.5f && (delta.x * delta.x + delta.z * delta.z) <= interactionRadius * interactionRadius;

            if (closeEnough && !IsPlayerInside)
            {
                IsPlayerInside = true;
                ActivePoint = this;
                OnPlayerEntered?.Invoke(this);
            }
            else if (!closeEnough && IsPlayerInside)
            {
                IsPlayerInside = false;
                if (ActivePoint == this) ActivePoint = null;
                OnPlayerExited?.Invoke(this);
            }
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
            if (ActivePoint == this) ActivePoint = null;
            OnPlayerExited?.Invoke(this);
        }

        private static bool IsPlayer(Collider other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<PlayerMovement>() != null;
        }
    }
}
