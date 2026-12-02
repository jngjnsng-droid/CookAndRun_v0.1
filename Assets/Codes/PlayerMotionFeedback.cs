using CookAndRun.Audio;
using CookAndRun.Feedback;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>실제 수평 이동 거리에 따른 발소리/달리기 먼지. 이동 입력과 물리는 변경하지 않는다.</summary>
public sealed class PlayerMotionFeedback : MonoBehaviour
{
    PlayerMovement movement;
    Rigidbody2D body;
    SpriteRenderer sprite;
    Vector3 previous;
    float distance;
    bool running;
    void Awake() { movement=GetComponent<PlayerMovement>();body=GetComponent<Rigidbody2D>();sprite=GetComponent<SpriteRenderer>(); }
    void OnEnable() { previous=transform.position;distance=0;running=false; }
    void LateUpdate()
    {
        Vector3 now=transform.position;
        float moved=Mathf.Abs(now.x-previous.x);previous=now;
        var flow=CookAndRun.Progression.GameFlowController.Instance;
        if(movement==null || !movement.enabled || body==null || Time.timeScale<=0 ||
            (CookAndRun.Progression.GameplayLoadingBridge.IsStage5DeliveryScene(gameObject.scene.name) && GameplayLoadingBridge.BusinessFlow?.Session.StudioRace?.IsCrawling == true) ||
            CookAndRun.Cooking.BurgerAssemblyOverlay.BlocksKitchenInput || GameplayLoadingBridge.IsSystemMenuOpen ||
            (flow!=null && (flow.IsLoading || (flow.HasRun && !flow.CanAcceptActions))) ||
            Mathf.Abs(body.linearVelocity.y)>.2f || moved>1.5f) { distance=0;running=false;return; }
        bool nowRunning=moved>.001f && Mathf.Abs(body.linearVelocity.x)>(movement.walkSpeed+movement.runSpeed)*.5f*movement.MovementSpeedScale;
        if(nowRunning!=running) {
            Vector3 feet=sprite!=null?new Vector3(sprite.bounds.center.x,sprite.bounds.min.y,0):now;
            GameFeedback.BurstWorld(feet,new Color(.85f,.79f,.65f,.65f),true,this);
        }
        running=nowRunning;
        if(moved<.001f){distance=0;return;}
        distance+=moved;
        // 기본 속도에서 걷기 약 0.46초/뛰기 약 0.30초 간격. 실제 이동이 멈추면 소리도 멈춘다.
        float stride = (running ? 3f : 2.3f) * movement.MovementSpeedScale;
        if(distance<stride)return;
        distance-=stride;
        bool kitchen=CookAndRun.Progression.GameplayLoadingBridge.IsKitchenScene(SceneManager.GetActiveScene().name);
        GameAudio.PlayThrottled(kitchen?SoundCue.FootstepKitchen:SoundCue.FootstepOutdoor,.23f);
    }
}
