using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace AVMR.AnatomyViewer
{
    /// <summary>
    /// Restricts AR plane and bounding-box visualization to horizontal surfaces classified as tables.
    /// Reuses component buffers to avoid per-frame managed allocations on standalone XR headsets.
    /// </summary>
    public class TableOnlySurfaceVisualizer : MonoBehaviour
    {
        ARPlaneManager m_PlaneManager;
        ARBoundingBoxManager m_BoundingBoxManager;

        readonly List<Renderer> m_RendererBuffer = new();
        readonly List<Canvas> m_CanvasBuffer = new();
        readonly List<LineRenderer> m_LineBuffer = new();

        void LateUpdate()
        {
            if (m_PlaneManager == null)
                m_PlaneManager = FindFirstObjectByType<ARPlaneManager>();
            if (m_BoundingBoxManager == null)
                m_BoundingBoxManager = FindFirstObjectByType<ARBoundingBoxManager>();

            if (m_PlaneManager != null)
            {
                foreach (var plane in m_PlaneManager.trackables)
                {
                    var isTable = plane.alignment == PlaneAlignment.HorizontalUp &&
                        (plane.classifications & PlaneClassifications.Table) != 0;
                    SetVisualsEnabled(plane.gameObject, isTable);
                }
            }

            if (m_BoundingBoxManager != null)
            {
                foreach (var box in m_BoundingBoxManager.trackables)
                {
                    var isTable = (box.classifications & BoundingBoxClassifications.Table) != 0;
                    SetVisualsEnabled(box.gameObject, isTable);
                }
            }
        }

        void SetVisualsEnabled(GameObject root, bool enabled)
        {
            root.GetComponentsInChildren(true, m_RendererBuffer);
            for (var i = 0; i < m_RendererBuffer.Count; i++)
                m_RendererBuffer[i].enabled = enabled;

            root.GetComponentsInChildren(true, m_CanvasBuffer);
            for (var i = 0; i < m_CanvasBuffer.Count; i++)
                m_CanvasBuffer[i].enabled = enabled;

            root.GetComponentsInChildren(true, m_LineBuffer);
            for (var i = 0; i < m_LineBuffer.Count; i++)
                m_LineBuffer[i].enabled = enabled;
        }
    }
}
