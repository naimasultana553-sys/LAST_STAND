using System.Collections;
using UnityEngine;

namespace LastStand
{
    public enum ChapterInteraction
    {
        CellarKey,
        CellarDoor,
        Fuse,
        CarKey,
        GarageDoor,
        Car
    }

    /// <summary>
    /// One physical interaction in the optional Mansion Search chapter. Doors keep their own
    /// hinge pivot so the player always walks through the opening; nothing teleports.
    /// </summary>
    public class ChapterInteractable : MonoBehaviour
    {
        public ChapterInteraction kind;
        public Transform doorPivot;
        public float openAngle = -105f;
        public float openDuration = 3f;
        public GameObject visualRoot;
        public float interactRadius = 4.5f;
        public Collider[] blockers;

        Quaternion closedRotation;
        Coroutine openRoutine;
        bool open;

        public bool IsOpen => open;
        public Quaternion ClosedRotation => closedRotation;
        public Quaternion OpenRotation => closedRotation * Quaternion.Euler(0f, openAngle, 0f);

        void Awake()
        {
            if (doorPivot != null) closedRotation = doorPivot.localRotation;
        }

        public void Reset()
        {
            if (openRoutine != null)
            {
                StopCoroutine(openRoutine);
                openRoutine = null;
            }

            open = false;
            if (doorPivot != null) doorPivot.localRotation = closedRotation;
            SetCollision(true);
        }

        /// <summary>Disabled during navmesh baking and while the door is opening.</summary>
        public void SetCollision(bool value)
        {
            if (blockers == null)
                return;
            foreach (Collider collider in blockers)
                if (collider != null) collider.enabled = value;
        }

        public void SetVisible(bool visible)
        {
            if (visualRoot != null) visualRoot.SetActive(visible);
        }

        public void BeginOpen(MonoBehaviour runner)
        {
            if (open || openRoutine != null || doorPivot == null)
                return;
            SetCollision(false);
            openRoutine = runner.StartCoroutine(OpenRoutine());
        }

        IEnumerator OpenRoutine()
        {
            float elapsed = 0f;
            float duration = Mathf.Max(0.1f, openDuration);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                doorPivot.localRotation = Quaternion.Slerp(closedRotation, OpenRotation, t);
                yield return null;
            }

            doorPivot.localRotation = OpenRotation;
            open = true;
            openRoutine = null;
        }

        public void ForceOpen()
        {
            if (doorPivot != null) doorPivot.localRotation = OpenRotation;
            SetCollision(false);
            open = true;
        }
    }
}
