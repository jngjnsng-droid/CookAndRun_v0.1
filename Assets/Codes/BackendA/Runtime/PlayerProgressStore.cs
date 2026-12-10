using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CookAndRun.Progression
{
    /// <summary>A 전용 영구 재화/구매/클리어 저장소. 프론트는 직접 저장하지 않고 GameFlowController 요청을 사용한다.</summary>
    public sealed class PlayerProgressStore
    {
        /// <summary>A 저장/검증 담당의 로컬 프로필 키. 프론트에서 직접 삭제하거나 수정하지 않는다.</summary>
        public const string DefaultKey = "CookAndRun.PlayerProgress.v1";
        readonly string key;
        [Serializable] sealed class Data { public int version=1; public string wallet; public int clearedStages; public Purchase[] purchases; public Purchase[] appliedLevels; public string playerName; }
        [Serializable] sealed class Purchase { public string id; public int level; }
        /// <summary>A 초기화 담당이 Load 직후 사용하는 복원 값. 게임 중 상태 변경 요청은 GameFlowController를 사용한다.</summary>
        public sealed class Snapshot
        {
            /// <summary>복원 잔액, 원 단위. 음수 허용 여부는 A가 게임 설정으로 확인한다.</summary>
            public long Wallet;
            /// <summary>0~5번 클리어 비트 마스크. 비트 n이 1이면 n번 클리어다.</summary>
            public int ClearedStages;
            /// <summary>A 복원 담당이 읽는 주인공 이름. 이름이 없는 예전 저장은 null 또는 빈 문자열이다.</summary>
            public string PlayerName { get; internal set; }
            /// <summary>상품 ID별 양의 보유 단계. 세션 생성 시 복사하며 UI가 이 사전으로 게임 구매를 변경하지 않는다.</summary>
            public readonly Dictionary<string,int> Purchases=new Dictionary<string,int>(StringComparer.Ordinal);
            /// <summary>A 복원 담당이 세션 생성 때 전달하는 적용 단계. 구형 저장은 비어 있어 보유 단계로 복원한다.</summary>
            public readonly Dictionary<string,int> AppliedLevels=new Dictionary<string,int>(StringComparer.Ordinal);
            /// <summary>A 초기화 담당이 읽는 강화 보정 여부. true이면 이 Snapshot을 저장해 3단계 보정을 유지하며 재화·다른 구매는 보존한다.</summary>
            public bool HasLevelCorrections { get; internal set; }
        }
        /// <summary>A/검증 담당이 생성. key는 저장 슬롯 식별자이며 null이면 실제 프로필 키를 쓴다.</summary>
        public PlayerProgressStore(string key=null) { this.key=key??DefaultKey; }
        /// <summary>A 초기화 담당 호출. 저장 없음/형식 오류는 기본 잔액(원)과 기존 클리어 마스크로 복구한다.
        /// 유효하지 않은 구매 항목은 제외하고 네 강화 상품만 3단계 이내로 보정한다. 읽기 자체는 저장하지 않으며 HasLevelCorrections로 알린다.</summary>
        public Snapshot Load(long initialWallet,int legacyClears)
        {
            var result=new Snapshot {Wallet=initialWallet,ClearedStages=legacyClears&63};
            if(!PlayerPrefs.HasKey(key))return result;
            Data data;
            try { data=JsonUtility.FromJson<Data>(PlayerPrefs.GetString(key)); }
            catch(ArgumentException) { return result; }
            if(data==null || data.version!=1 || !long.TryParse(data.wallet,NumberStyles.Integer,CultureInfo.InvariantCulture,out var wallet))return result;
            result.Wallet=wallet;result.ClearedStages=(data.clearedStages|legacyClears)&63;
            result.PlayerName=data.playerName;
            if(data.purchases!=null)foreach(var purchase in data.purchases)
                if(purchase!=null && !string.IsNullOrWhiteSpace(purchase.id) && purchase.level>0)
                    result.Purchases[purchase.id]=purchase.level;
            if(data.appliedLevels!=null)foreach(var selection in data.appliedLevels)
                if(selection!=null && !string.IsNullOrWhiteSpace(selection.id) && selection.level>0)
                    result.AppliedLevels[selection.id]=selection.level;
            foreach (var id in new[] { ProgressionSettings.SpatulaId, ProgressionSettings.FryerSpeedMachineId, ProgressionSettings.PattyBurnGuardId, ProgressionSettings.FryBurnGuardId })
            {
                if (result.Purchases.TryGetValue(id, out int owned))
                {
                    int bounded = Math.Min(ProgressionSettings.MaxUpgradeLevel, owned);
                    if (bounded != owned) { result.Purchases[id] = bounded; result.HasLevelCorrections = true; }
                    if (result.AppliedLevels.TryGetValue(id, out int applied))
                    {
                        int selected = Math.Max(1, Math.Min(bounded, applied));
                        if (selected != applied) { result.AppliedLevels[id] = selected; result.HasLevelCorrections = true; }
                    }
                }
                else if (result.AppliedLevels.Remove(id)) result.HasLevelCorrections = true;
            }
            return result;
        }
        /// <summary>A가 정산/구매/클리어 수락 후 호출. wallet은 원, levels는 상품 ID별 보유 단계, selectedLevels는 적용 단계다.
        /// selectedLevels를 생략한 기존 호출은 다음 복원에서 보유 단계의 효과를 사용한다.
        /// playerName은 현재 프로필의 주인공 표시 이름이며, 기본값 null은 이름 없는 저장과 호환된다.
        /// 상태를 한 JSON 값으로 기록하고 디스크에 저장한다. 금액·구매 효과를 추가 적용하지 않는다.</summary>
        public void Save(long wallet,int clears,IReadOnlyDictionary<string,int> levels, IReadOnlyDictionary<string,int> selectedLevels=null, string playerName=null)
        {
            var purchases=new List<Purchase>();
            foreach(var item in levels)if(!string.IsNullOrWhiteSpace(item.Key)&&item.Value>0)purchases.Add(new Purchase{id=item.Key,level=item.Value});
            var selections=new List<Purchase>();
            if(selectedLevels!=null)foreach(var item in selectedLevels)
                if(!string.IsNullOrWhiteSpace(item.Key)&&item.Value>0)selections.Add(new Purchase{id=item.Key,level=item.Value});
            PlayerPrefs.SetString(key,JsonUtility.ToJson(new Data {wallet=wallet.ToString(CultureInfo.InvariantCulture),clearedStages=clears&63,purchases=purchases.ToArray(),appliedLevels=selections.ToArray(),playerName=playerName}));
            PlayerPrefs.Save();
        }
    }
}
