using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Equinox.Planning
{
    public enum CharacterDropDestination
    {
        FormationEnd,
        FormationBefore,
        Reserve
    }

    public sealed class PlanningCharacterDropZone :
        MonoBehaviour,
        IDropHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        private PlanningPrototypeController _controller;
        private CharacterDropDestination _destination;
        private CharacterState _anchorCharacter;
        private Image _targetGraphic;
        private Color _baseColor;

        public CharacterDropDestination Destination => _destination;
        public CharacterState AnchorCharacter => _anchorCharacter;

        public void Configure(
            PlanningPrototypeController controller,
            CharacterDropDestination destination,
            CharacterState anchorCharacter = null)
        {
            _controller = controller;
            _destination = destination;
            _anchorCharacter = anchorCharacter;
            _targetGraphic = GetComponent<Image>();
            if (_targetGraphic != null)
                _baseColor = _targetGraphic.color;
        }

        public void OnDrop(PointerEventData eventData)
        {
            _controller?.DraggingCharacter?.SetPendingTarget(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_controller?.DraggingCharacter == null || _targetGraphic == null)
                return;

            _targetGraphic.color = Color.Lerp(
                _baseColor,
                new Color32(57, 211, 190, 255),
                0.55f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ResetHighlight();
        }

        public void ResetHighlight()
        {
            if (_targetGraphic != null)
                _targetGraphic.color = _baseColor;
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlanningCharacterDragView :
        MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        private PlanningPrototypeController _controller;
        private CharacterState _character;
        private PlanningCharacterDropZone _pendingTarget;
        private CanvasGroup _canvasGroup;
        private RectTransform _ghost;
        private bool _isDragging;

        public CharacterState Character => _character;

        public void Configure(
            PlanningPrototypeController controller,
            CharacterState character)
        {
            _controller = controller;
            _character = character;
            _canvasGroup = GetComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_controller == null || _character == null)
                return;

            _isDragging = true;
            _pendingTarget = null;
            _canvasGroup.alpha = 0.35f;
            _canvasGroup.blocksRaycasts = false;
            _ghost = CreateGhost();
            PositionGhost(eventData);
            _controller.BeginCharacterDrag(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;

            PositionGhost(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;

            PlanningCharacterDropZone target = _pendingTarget;
            _isDragging = false;
            _pendingTarget = null;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;

            if (_ghost != null)
                Destroy(_ghost.gameObject);
            _ghost = null;

            _controller.EndCharacterDrag(this);
            if (target != null)
                _controller.TryPlaceCharacter(_character, target);
        }

        public void SetPendingTarget(PlanningCharacterDropZone target)
        {
            if (_isDragging)
                _pendingTarget = target;
        }

        private RectTransform CreateGhost()
        {
            GameObject ghostObject = new GameObject(
                $"Dragging_{_character.Definition.Id}",
                typeof(RectTransform),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Outline));
            RectTransform rect = ghostObject.GetComponent<RectTransform>();
            rect.SetParent(_controller.DragLayer, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(126f, 126f);

            Image portrait = ghostObject.GetComponent<Image>();
            portrait.sprite = _controller.LoadSprite(
                _character.Definition.PortraitResource);
            portrait.color = Color.white;
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            CanvasGroup group = ghostObject.GetComponent<CanvasGroup>();
            group.alpha = 0.92f;
            group.blocksRaycasts = false;
            group.interactable = false;

            Outline outline = ghostObject.GetComponent<Outline>();
            outline.effectColor = new Color32(57, 211, 190, 255);
            outline.effectDistance = new Vector2(3f, -3f);
            return rect;
        }

        private void PositionGhost(PointerEventData eventData)
        {
            if (_ghost == null)
                return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _controller.DragLayer,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                _ghost.anchoredPosition = localPoint;
            }
        }
    }
}
