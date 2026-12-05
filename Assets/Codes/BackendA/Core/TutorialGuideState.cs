using System;
namespace CookAndRun.Progression
{
    /// <summary>프론트가 표시하는 단계. 변경은 GameFlowController.ObserveTutorialGuide로 요청한다.</summary>
    public enum TutorialGuideStep { ReadOrder, Move, Run, CookPatty, StorePatty, FryFries, TakeDrink, AssembleBurger, DepositFoods, PackBag, Deliver, Complete, StageRules, ReturnToFryer, RetryFries }
    /// <summary>프론트가 실제 플레이에서 관측한 읽기 전용 사실. 거리 단위는 Unity 월드 단위, 수량 단위는 개다.</summary>
    public struct TutorialGuideObservation
    {
        public double walkedDistance, ranDistance;
        public int cookedPatties, trayPatties, fries, drinks, burgers, packingFoods, packedBags;
        public bool atGrill, orderChecked, deliverySucceeded, holdCurrentCard, ownedPackingOverlay, rulesRead;
        /// <summary>주방 안내가 읽은 첫 바구니의 투입 여부, 탄 상태, 실제 바구니 근접 여부다.</summary>
        public bool friesStarted, friesBurnt, atFryer;
    }
    /// <summary>A 소유 안내 진행 모델. 음식/시간/재화를 지급하거나 변경하지 않는다.</summary>
    public sealed class TutorialGuideState
    {
        /// <summary>프론트 표시 담당이 화면 재연결 때 읽는 현재 단계. 회차 안에서는 씬 왕복에도 유지한다.</summary>
        public TutorialGuideStep Step { get; private set; }
        bool cooked, stored, assembled, deposited, packed;
        /// <summary>소개/안내 담당이 읽는 규칙 설명 확인 여부. 새 회차 Reset에서만 초기화한다.</summary>
        public bool RulesExplained { get; private set; }
        /// <summary>A의 소개 확인 요청 전용. 중복은 false. 현재 안내 단계를 바꾸지 않고 규칙 확인만 기록한다.</summary>
        public bool ConfirmRules() { if(RulesExplained)return false;RulesExplained=true;return true; }
        /// <summary>A가 새 튜토리얼 회차 시작 때만 호출한다. 중간 화면 재연결에서 호출하지 않는다.</summary>
        public void Reset() { Step = TutorialGuideStep.ReadOrder; RulesExplained=false; cooked = stored = assembled = deposited = packed = false; }
        /// <summary>A가 튜토리얼 실패 후 재조리를 준비할 때 호출한다. 이동/달리기 안내는 반복하지 않고 조리 증명만 초기화한다.</summary>
        public void RestartCooking() { bool rules=RulesExplained;Reset(); RulesExplained=rules;Step = TutorialGuideStep.CookPatty; }
        /// <summary>A가 음식이 맞는 배달 재시도에서만 호출. 조리/포장 증명을 유지하며 목적지 안내부터 재개한다.</summary>
        public void RestartDelivery() { Step = TutorialGuideStep.Deliver; }
        /// <summary>A가 실제 행동의 관측값을 받는다. 한 호출당 최대 한 단계 진행, true는 단계 변경이다.
        /// 부족한 행동/음수 거리/NaN은 false이며 보상이나 게임 판정에 영향을 주지 않는다.</summary>
        public bool Observe(TutorialGuideObservation value)
        {
            cooked |= value.cookedPatties > 0 || value.trayPatties > 0 || value.burgers > 0;
            stored |= value.trayPatties > 0 || value.burgers > 0;
            assembled |= value.burgers > 0;
            deposited |= value.packingFoods >= 3; packed |= value.packedBags > 0;
            if(value.holdCurrentCard) return false;
            if (value.atGrill && RulesExplained && (Step == TutorialGuideStep.Move || Step == TutorialGuideStep.Run))
            {
                Step = TutorialGuideStep.CookPatty;
                return true;
            }
            bool ready;
            switch (Step)
            {
                case TutorialGuideStep.ReadOrder: ready = value.orderChecked; break;
                case TutorialGuideStep.Move: ready = value.walkedDistance >= .8 && !double.IsInfinity(value.walkedDistance); break;
                case TutorialGuideStep.Run:
                    if(value.ranDistance < .8 || double.IsNaN(value.ranDistance) || double.IsInfinity(value.ranDistance))return false;
                    Step=RulesExplained?TutorialGuideStep.CookPatty:TutorialGuideStep.StageRules;return true;
                case TutorialGuideStep.StageRules:
                    if(!value.rulesRead)return false;
                    RulesExplained=true;Step=TutorialGuideStep.CookPatty;return true;
                case TutorialGuideStep.CookPatty: ready = cooked; break;
                case TutorialGuideStep.StorePatty: ready = stored; break;
                case TutorialGuideStep.FryFries: ready = value.friesStarted; break;
                case TutorialGuideStep.TakeDrink:
                    if (value.drinks <= 0) return false;
                    Step = TutorialGuideStep.ReturnToFryer; return true;
                case TutorialGuideStep.ReturnToFryer:
                    if (!value.atFryer || !value.friesBurnt) return false;
                    Step = TutorialGuideStep.RetryFries; return true;
                case TutorialGuideStep.RetryFries:
                    if (value.fries <= 0) return false;
                    Step = TutorialGuideStep.AssembleBurger; return true;
                case TutorialGuideStep.AssembleBurger: ready = assembled; break;
                case TutorialGuideStep.DepositFoods: ready = deposited; break;
                case TutorialGuideStep.PackBag: ready = packed; break;
                case TutorialGuideStep.Deliver: ready = value.deliverySucceeded; break;
                default: return false;
            }
            if (!ready) return false;
            Step++; return true;
        }
    }
}
