using System;
using UnityEngine;

namespace CookAndRun.Progression
{
    /// <summary>
    /// 챕터/상품 데이터 설정이며 이미지나 UI 에셋이 아니다. 관리자가 Resources/ProgressionSettings.asset을 읽는다.
    /// 파일이 없으면 아래 기본값으로 실행한다. 필요하면 프론트/팀이 Create > CookAndRun > Progression Settings로 생성한다.
    /// 챕터 규칙은 관리자 초기화 때 복사되므로 값을 수정한 뒤 Play를 다시 시작한다.
    /// </summary>
    [CreateAssetMenu(menuName = "CookAndRun/Progression Settings")]
    public sealed class ProgressionSettings : ScriptableObject
    {
        /// <summary>새 게임/재시작 시 보유금. 확정값은 0원.</summary>
        public int initialWallet = 0;
        /// <summary>손실로 음수가 된 잔액도 기록한다. 상점에서는 가격 이상의 잔액이 있어야 구매할 수 있다.</summary>
        public bool allowNegativeWallet = true;
        /// <summary>챕터 제한 시간(초). 프론트의 표시용 타이머와 별도로 감소시키지 않는다.</summary>
        [Min(1)] public float chapterDuration = 180f;
        /// <summary>이전 기획의 CH 1~5 목표 정산 수익. 호환용 데이터이며 현재 클리어 판정에는 사용하지 않는다.</summary>
        public int[] chapterTargets = { 20000, 30000, 45000, 60000, 80000 };
        /// <summary>이전 기획의 CH 5 정확도. 통계 호환용이며 현재 통과 조건이 아니다.</summary>
        [Range(0, 100)] public int finalAccuracyPercent = 80;
        /// <summary>결승 설정 담당. 사장의 기본 조리·배달 진행 목표 초. 합계가 게이지 100% 기준이며 실제 영업 소요 시간은 도움/제재에 따라 달라진다.</summary>
        [Min(.1f)] public float stage5RivalCookingSeconds = 108;
        [Min(.1f)] public float stage5RivalDeliverySeconds = 72;
        /// <summary>5번 기획 조정용 임시 값: 부정행위 사용 여부. 새 회차부터 적용하며 기존 씬은 재저장하지 않는다.</summary>
        public bool stage5KitchenFoulsEnabled = true;
        /// <summary>5번 임시 밸런스: 첫 직원 출현/신고 후 다음 출현 대기(영업 초). 확정 기획 수치가 아니다.</summary>
        [Min(.1f)] public float stage5FoulFirstDelay = 18, stage5FoulInterval = 22;
        /// <summary>이전 설정 파일/코드 연결 호환용 값이며 사용하지 않는다. 도움은 신고 또는 사장 배달 출발까지 지속한다.</summary>
        [HideInInspector] public float stage5FoulHelpDuration = 14;
        /// <summary>5번 임시 밸런스: 들키지 않은 조리 도움 중 사장 진행 배율. 1보다 커야 한다. 제재는 별도로 정확히 5초다.</summary>
        [Min(1.01f)] public float stage5FoulHelpMultiplier = 1.8f;
        /// <summary>B 조리/상점 프론트가 GetPurchaseLevel로 조회하는 영구 상품 ID. 저장 호환성을 위해 변경하지 않는다.</summary>
        public const string FryerSpeedMachineId = "kitchen.fryer-speed.v1";
        public const string AutoPattyMachineId = "kitchen.auto-patty.v1";
        /// <summary>상점/조리 담당이 구매 단계 0~3를 조회하는 영구 뒤집개 ID. 변경 요청은 TryBuy로 보낸다.</summary>
        public const string SpatulaId = "kitchen.spatula.v1";
        /// <summary>상점/조리 담당의 영구 상품 ID. 기존 상품 카드 ID를 그대로 사용하며 구매 요청은 TryBuy로 보낸다.</summary>
        public const string PattyBurnGuardId = "catalog.patty-burn-guard";
        public const string AutoFryMachineId = "catalog.auto-fry-packing";
        public const string FryBurnGuardId = "catalog.fry-burn-guard";
        /// <summary>상점/저장/조리 담당이 공유하는 네 강화 상품의 최대 단계. 미보유는 0, 적용 단계는 1~보유 단계다.</summary>
        public const int MaxUpgradeLevel = 3;
        /// <summary>표시/저장 담당의 강화 상품 판정. 자동 조리 기계와 없는 ID는 false이며 구매 상태는 변경하지 않는다.</summary>
        public static bool IsUpgradeable(string id) => id == SpatulaId || id == FryerSpeedMachineId || id == PattyBurnGuardId || id == FryBurnGuardId;
        /// <summary>상점 가격(원)과 상품별 구매·강화 한도. 이후 가격 변경은 Resources/ProgressionSettings에서 한다.</summary>
        public ShopItemDefinition[] shopItems = {
            new ShopItemDefinition { id = FryerSpeedMachineId, displayName = "감자튀김 조리 가속기", effectDescription = "레벨마다 감자튀김 조리 시간이 2초 줄어듭니다. 최대 3레벨.", price = 4000, upgradePrices = new[] { 6000, 9000 }, maxLevel = MaxUpgradeLevel },
            new ShopItemDefinition { id = AutoPattyMachineId, displayName = "패티 자동 조리·이송 기계", effectDescription = "패티를 자동으로 굽고 완성 즉시 트레이로 옮깁니다.", price = 62000, maxLevel = 1 },
            new ShopItemDefinition { id = SpatulaId, displayName = "뒤집개 강화", effectDescription = "레벨마다 패티 조리 시간이 1초 줄어듭니다. 최대 3레벨.", price = 4000, upgradePrices = new[] { 6000, 9000 }, maxLevel = MaxUpgradeLevel },
            new ShopItemDefinition { id = PattyBurnGuardId, displayName = "패티 탐 방지 시간 연장 장치", effectDescription = "레벨마다 완성 후 탐 유예가 1초 늘어납니다. 최대 3레벨.", price = 2000, upgradePrices = new[] { 4000, 6000 }, maxLevel = MaxUpgradeLevel },
            new ShopItemDefinition { id = AutoFryMachineId, displayName = "감자튀김 자동 조리·포장대 이송 기계", effectDescription = "감자튀김을 자동 조리해 완성 즉시 포장대로 옮깁니다.", price = 58000, maxLevel = 1 },
            new ShopItemDefinition { id = FryBurnGuardId, displayName = "감자튀김 탐 방지 시간 연장 장치", effectDescription = "레벨마다 완성 후 탐 유예가 1초 늘어납니다. 최대 3레벨.", price = 2000, upgradePrices = new[] { 4000, 6000 }, maxLevel = MaxUpgradeLevel }
        };

        public ChapterRules[] BuildRules()
        {
            if (chapterTargets == null || chapterTargets.Length != 5)
                throw new InvalidOperationException("챕터 목표 금액은 CH 1~5의 다섯 개가 필요합니다.");
            var rules = new ChapterRules[5];
            for (int i = 0; i < rules.Length; i++)
                rules[i] = new ChapterRules(i + 1, i == 4 ? 0 : chapterDuration, chapterTargets[i], i == 4 ? finalAccuracyPercent : 0,
                    i == 4 ? Stage5DeliveryRace.RoomCount : 3, requiredAccurateOrders: i == 4 ? Stage5DeliveryRace.RoomCount : 2);
            return rules;
        }
    }

    [Serializable]
    public sealed class ShopItemDefinition
    {
        /// <summary>TryBuy/GetPurchaseLevel/ItemPurchased에서 공유할 고유 키. 상품끼리 중복하거나 변경하지 않는다.</summary>
        public string id;
        /// <summary>프론트가 상품 이름으로 표시할 텍스트. 구매 요청에는 이 값 대신 id를 보낸다.</summary>
        public string displayName;
        /// <summary>프론트 표시용 효과 설명. 실제 조리/번역 효과는 B/프론트가 구매 단계를 읽어 적용한다.</summary>
        [TextArea] public string effectDescription;
        /// <summary>첫 강화 또는 일회성 설치 가격(원). 추가 가격표가 없는 기존 상품은 매 단계 이 가격을 쓴다.</summary>
        [Min(0)] public int price;
        /// <summary>상점 설정 담당이 입력하는 2단계부터의 개별 강화 비용(원). 첫 원소가 1→2 비용이다.</summary>
        public int[] upgradePrices;
        /// <summary>최대 구매 횟수/단계. 1이면 한 회차에서 한 번만 구매한다.</summary>
        [Min(1)] public int maxLevel = 1;

        /// <summary>상점 표시와 구매 검증 시 GetPurchaseLevel(id)로 읽은 보유 단계를 전달한다.
        /// 다음 강화·설치 비용(원)을 반환한다. 최고 단계, 잘못된 단계 또는 가격 설정이면 null이며 차감하지 않는다.</summary>
        public int? GetNextPrice(int ownedLevel)
        {
            if (ownedLevel < 0 || ownedLevel >= maxLevel) return null;
            int cost = price;
            if (ownedLevel > 0 && upgradePrices != null && upgradePrices.Length > 0)
            {
                if (ownedLevel > upgradePrices.Length) return null;
                cost = upgradePrices[ownedLevel - 1];
            }
            return cost >= 0 ? cost : (int?)null;
        }
    }
}
