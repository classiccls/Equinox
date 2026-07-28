using UnityEngine;
using UnityEngine.EventSystems;

namespace Equinox.Planning
{
    /// <summary>
    /// Read-only pointer inspection for the skill currently occupying a
    /// combat skill slot. The runtime slot is retained because its skill
    /// changes whenever the spellbook draws a replacement card.
    /// </summary>
    public sealed class PlanningSkillCardView :
        MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerClickHandler,
        IPointerMoveHandler
    {
        private PlanningPrototypeController _controller;
        private CombatSpellSlotRuntimeState _slot;

        public void Configure(
            PlanningPrototypeController controller,
            CombatSpellSlotRuntimeState slot)
        {
            _controller = controller;
            _slot = slot;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            ShowCurrentSkill(eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _controller?.HideTooltip();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            ShowCurrentSkill(eventData);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            ShowCurrentSkill(eventData);
        }

        private void ShowCurrentSkill(PointerEventData eventData)
        {
            if (_controller == null || _slot?.Card == null)
            {
                _controller?.HideTooltip();
                return;
            }

            _controller.ShowSkillInfo(_slot.Card, eventData.position);
        }
    }
}
