using UnityEngine;

namespace AVMR.AnatomyViewer
{
    /// <summary>
    /// Maintains a stable three-point spotlight rig framed around the active anatomy specimen.
    /// Uses world-space offsets so lighting stays consistent while the specimen is rotated or scaled.
    /// </summary>
    public class AnatomyLightingRig : MonoBehaviour
    {
        [SerializeField] Transform followTarget;
        [SerializeField] Light keyLight;
        [SerializeField] Light fillLight;
        [SerializeField] Light rimLight;

        [SerializeField] Vector3 keyOffset = new(0.55f, 1.45f, -0.85f);
        [SerializeField] Vector3 fillOffset = new(-0.8f, 0.95f, 0.7f);
        [SerializeField] Vector3 rimOffset = new(0.1f, 1.15f, 1.1f);
        [SerializeField] float defaultLookHeight = 0.75f;

        float m_LookHeightOffset = 0.75f;

        void Awake()
        {
            m_LookHeightOffset = defaultLookHeight;
            if (followTarget != null)
                CacheLookHeight(followTarget);
        }

        public void SetFollowTarget(Transform target)
        {
            followTarget = target;
            if (target != null)
                CacheLookHeight(target);
            else
                m_LookHeightOffset = defaultLookHeight;
        }

        void LateUpdate()
        {
            if (followTarget == null)
                return;

            var focusPoint = followTarget.position + Vector3.up * m_LookHeightOffset;
            UpdateLight(keyLight, followTarget.position + keyOffset, focusPoint, 1.1f, 35f);
            UpdateLight(fillLight, followTarget.position + fillOffset, focusPoint, 0.55f, 55f);
            UpdateLight(rimLight, followTarget.position + rimOffset, focusPoint, 0.75f, 45f);
        }

        void CacheLookHeight(Transform target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                m_LookHeightOffset = defaultLookHeight;
                return;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            m_LookHeightOffset = Mathf.Max(0.1f, bounds.center.y - target.position.y);
        }

        static void UpdateLight(Light lightToMove, Vector3 worldPosition, Vector3 focusPoint, float intensity, float spotAngle)
        {
            if (lightToMove == null)
                return;

            lightToMove.transform.position = worldPosition;
            lightToMove.transform.LookAt(focusPoint);
            lightToMove.intensity = intensity;
            lightToMove.spotAngle = spotAngle;
        }
    }
}
