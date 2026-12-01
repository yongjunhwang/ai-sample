using System.Collections;
using UnityEngine;

namespace Tartarus.Infrastructure.UnityViews
{
    /// <summary>
    /// Controls a blast gate (built from real SM_Blast_Wall_4m meshes) that slides open
    /// when the required zone is cleared.
    /// </summary>
    public class ZoneBlastGate : MonoBehaviour
    {
        [SerializeField] private int unlockWhenZoneCleared = 1;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 4.5f, 0f);
        [SerializeField] private float openDuration = 1.6f;

        private Vector3 closedPos;
        private bool isOpen;

        public int UnlockWhenZoneCleared => unlockWhenZoneCleared;

        private void Awake()
        {
            closedPos = transform.localPosition;
        }

        public void OpenGate()
        {
            if (isOpen) return;
            isOpen = true;
            StartCoroutine(SlideOpenRoutine());
        }

        private IEnumerator SlideOpenRoutine()
        {
            Vector3 targetPos = closedPos + openOffset;
            float elapsed = 0f;
            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / openDuration));
                transform.localPosition = Vector3.Lerp(closedPos, targetPos, t);
                yield return null;
            }
            transform.localPosition = targetPos;
        }
    }
}
