using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using CookAndRun.Delivery;
namespace CookAndRun.Cooking
{
    /// <summary>기존 주방 포장과 STAGE1의 연결만 담당. 요리 판정/새 화면은 만들지 않는다.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class KitchenStage1Link : MonoBehaviour
    {
        static int lastAttempt=-1;
        Stage1Run run;
        bool firstKitchenEntry;
        PackingController packing;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() {lastAttempt=-1;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name=="Stage_Select")
            {
                // 선택 화면 진입에서만 영속 작업을 비운다. 철판·조립 표시·포장 선택은 주방 씬과 함께 제거된다.
                PattyTrayStock.ResetForNewAttempt();
                FryerCookingRuntime.ResetForNewAttempt();
                BurgerDraftWorkspace.Reset();
                PackingController.ResetForNewAttempt();
                lastAttempt=-1;
                return;
            }
            if(!CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(scene.name) || Stage1Run.Instance==null)return;
            var go=new GameObject("KitchenStage1Link");SceneManager.MoveGameObjectToScene(go,scene);
            go.AddComponent<KitchenStage1Link>();
        }
        /// <summary>메뉴 새 게임/새 STAGE1 시도에서만 호출. 같은 시도의 주방 왕복에는 미조리·포장 상태를 유지한다.</summary>
        public static void ResetFoods()
        {
            KitchenPattyInventory.ResetForNewAttempt();PattyTrayStock.ResetForNewAttempt();PackingController.ResetForNewAttempt();
            FryerCookingRuntime.ResetForNewAttempt();
        }
        void Awake()
        {
            run=Stage1Run.Instance;
            if(run==null)return;
            firstKitchenEntry=lastAttempt!=run.AttemptToken;
            if(firstKitchenEntry) {ResetFoods();lastAttempt=run.AttemptToken;}
            run.PrepareDeparture=Prepare;
        }
        IEnumerator Start()
        {
            // 포장대 Start에서 자원/저장소를 연결한 다음 참조한다.
            yield return null;
            packing=FindFirstObjectByType<PackingController>();
            var opening=FindFirstObjectByType<CookAndRun.Opening.KitchenOpening>();
            // 튜토리얼에서 오프닝이 없을 때만 첫 주문을 바로 연다.
            // 본편은 HUD의 주문 도착 알림을 먼저 표시하고 사용자가 확인한다. 왕복 시에는 다시 열지 않는다.
            if(firstKitchenEntry && (opening==null || !opening.isActiveAndEnabled) && run!=null && run.IsTutorial && run.hud!=null)run.hud.OpenOrders();
        }
        bool Prepare()
        {
            if(packing==null)packing=FindFirstObjectByType<PackingController>();
            if(packing!=null)packing.TransferToDelivery(run);
            return run!=null && !run.Ended && run.Batch!=null && run.Batch.Delivery.BagCount>0;
        }
        void OnDisable() {if(run!=null && run.PrepareDeparture==Prepare)run.PrepareDeparture=null;}
    }
}
