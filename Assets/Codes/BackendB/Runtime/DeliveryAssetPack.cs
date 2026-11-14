using UnityEngine;
using UnityEngine.UI;

namespace CookAndRun.Delivery
{
    /// <summary>표시 담당: Inspector에서 연결하는 제공 PNG의 Sprite 묶음. 주문·입력·정산을 처리하지 않는다.</summary>
    public sealed class DeliveryAssetPack : ScriptableObject
    {
        [System.Serializable] public sealed class ButtonArt
        {
            public Sprite normal, highlighted, pressed;
            public void Apply(Button button)
            {
                button.image.sprite=normal; button.image.overrideSprite=null;
                button.image.type=Image.Type.Simple; button.image.preserveAspect=true; button.image.color=Color.white;
                button.transition=Selectable.Transition.SpriteSwap;
                button.spriteState=new SpriteState {highlightedSprite=highlighted,selectedSprite=highlighted,pressedSprite=pressed,disabledSprite=normal};
            }
        }
        public ButtonArt knock, bell, doorstepInside, hand, doorstepOutside, prompt, receipt, listItem, back, close;
        public ButtonArt review, confirm, reselect, details, reaction, returning;
        /// <summary>학교 표시 담당: 튜토리얼 원화 기반의 방식 3개·노크 O/X 일반/강조/눌림 Sprite.
        /// 메뉴 전환 때 적용하며 글자·키캡·아이콘은 원화에 포함되어 별도 UI를 겹치지 않는다. 입력/정산은 Controller가 담당한다.</summary>
        public ButtonArt schoolDoorstep, schoolPrepaid, schoolCash, schoolKnockYes, schoolKnockNo;
        public Sprite listPanel, receiptPanel, bagPanel, bag, envelope, selection, check, contentsPanel, confirmPanel, resultPanel;
    }
}
