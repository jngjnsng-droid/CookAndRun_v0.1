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
        public Sprite listPanel, receiptPanel, bagPanel, bag, envelope, selection, check, contentsPanel, confirmPanel, resultPanel;
    }
}
