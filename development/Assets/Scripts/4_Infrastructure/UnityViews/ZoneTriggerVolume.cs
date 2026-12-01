using System;
using UnityEngine;

namespace Tartarus.Infrastructure.UnityViews
{
    [RequireComponent(typeof(BoxCollider))]
    public class ZoneTriggerVolume : MonoBehaviour
    {
        [SerializeField] private int targetZoneIndex = 1;
        private bool triggered;
        private Action<int> onPlayerEntered;

        public void Bind(Action<int> callback)
        {
            onPlayerEntered = callback;
        }

        private void Awake()
        {
            BoxCollider col = GetComponent<BoxCollider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggered) return;
            if (other.GetComponent<Tartarus.Combat.FPSController>() != null || other.CompareTag("Player"))
            {
                triggered = true;
                onPlayerEntered?.Invoke(targetZoneIndex);
            }
        }
    }
}
