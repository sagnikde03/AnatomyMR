using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace AVMR.AnatomyViewer
{
    /// <summary>
    /// Bridges world-space UI Button and XRSimpleInteractable events to anatomy viewer navigation actions.
    /// </summary>
    public class AnatomyLayerButton : MonoBehaviour
    {
        public enum ButtonAction
        {
            InnerLayer,
            OuterLayer,
            RotateLeft,
            RotateRight
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] AnatomyViewerExperience experience;
        [SerializeField] ButtonAction action;
        [SerializeField] Renderer targetRenderer;
        [SerializeField] Image targetImage;
        [SerializeField] Color availableColor = new(0.95f, 0.71f, 0.16f);
        [SerializeField] Color disabledColor = new(0.38f, 0.38f, 0.38f);
        [SerializeField] Color hoverColor = new(1f, 0.86f, 0.33f);

        XRSimpleInteractable m_Interactable;
        Button m_Button;
        bool m_IsAvailable = true;
        MaterialPropertyBlock m_Block;

        public ButtonAction Action => action;

        void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            m_Button = GetComponent<Button>();
            m_Block = new MaterialPropertyBlock();

            if (m_Interactable != null)
            {
                m_Interactable.selectEntered.AddListener(OnSelected);
                m_Interactable.hoverEntered.AddListener(OnHoverEntered);
                m_Interactable.hoverExited.AddListener(OnHoverExited);
            }

            if (m_Button != null)
                m_Button.onClick.AddListener(OnUiClicked);

            ApplyColor(m_IsAvailable ? availableColor : disabledColor);
        }

        void OnDestroy()
        {
            if (m_Interactable != null)
            {
                m_Interactable.selectEntered.RemoveListener(OnSelected);
                m_Interactable.hoverEntered.RemoveListener(OnHoverEntered);
                m_Interactable.hoverExited.RemoveListener(OnHoverExited);
            }

            if (m_Button != null)
                m_Button.onClick.RemoveListener(OnUiClicked);
        }

        public void SetExperience(AnatomyViewerExperience targetExperience)
        {
            experience = targetExperience;
        }

        public void SetAvailable(bool available)
        {
            m_IsAvailable = available;
            if (m_Interactable != null)
                m_Interactable.enabled = available;
            if (m_Button != null)
                m_Button.interactable = available;

            ApplyColor(available ? availableColor : disabledColor);
        }

        void OnHoverEntered(HoverEnterEventArgs _)
        {
            ApplyColor(m_IsAvailable ? hoverColor : disabledColor);
        }

        void OnHoverExited(HoverExitEventArgs _)
        {
            ApplyColor(m_IsAvailable ? availableColor : disabledColor);
        }

        void OnUiClicked()
        {
            Press();
        }

        void OnSelected(SelectEnterEventArgs _)
        {
            Press();
        }

        void Press()
        {
            if (!m_IsAvailable || experience == null)
                return;

            switch (action)
            {
                case ButtonAction.InnerLayer:
                    experience.ShowInnerLayer();
                    break;
                case ButtonAction.OuterLayer:
                    experience.ShowOuterLayer();
                    break;
                case ButtonAction.RotateLeft:
                    experience.RotateCurrentModelLeft();
                    break;
                case ButtonAction.RotateRight:
                    experience.RotateCurrentModelRight();
                    break;
            }
        }

        void ApplyColor(Color color)
        {
            if (targetRenderer != null)
            {
                m_Block ??= new MaterialPropertyBlock();
                targetRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(BaseColorId, color);
                m_Block.SetColor(ColorId, color);
                targetRenderer.SetPropertyBlock(m_Block);
            }

            if (targetImage != null)
                targetImage.color = color;
        }
    }
}
