using UnityEngine;
using UnityEngine.EventSystems;

namespace Equinox.Planning
{
    /// <summary>
    /// Read-only pointer inspection for a status icon over a portrait.
    /// The controller refreshes the text when the status value changes.
    /// </summary>
    public sealed class PlanningStatusView :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler,
        IPointerMoveHandler
    {
        private PlanningPrototypeController _controller;
        private string _title;
        private string _body;
        private Color _accent;

        public void Configure(
            PlanningPrototypeController controller,
            string title,
            string body,
            Color accent)
        {
            _controller = controller;
            _title = title;
            _body = body;
            _accent = accent;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            ShowStatus(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _controller?.HideTooltip();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            ShowStatus(eventData);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            ShowStatus(eventData);
        }

        private void ShowStatus(PointerEventData eventData)
        {
            if (_controller == null || string.IsNullOrEmpty(_title))
            {
                _controller?.HideTooltip();
                return;
            }

            _controller.ShowStatusInfo(
                _title,
                _body,
                _accent,
                eventData.position);
        }
    }
}
