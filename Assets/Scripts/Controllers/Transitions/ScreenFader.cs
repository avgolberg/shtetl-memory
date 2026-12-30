using Unity.Cinemachine;
using System.Threading.Tasks;
using UnityEngine;

public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance;
    [SerializeField] CanvasGroup canvasGroup;
    //Every door and waypoint fades through here (MapTransition). Owner decision 2026-11-10: 0.6 s each way (was 2.5 s,
    //a serialized scene value; the fields are new so the scene's old value no longer applies)
    [SerializeField] float fadeOutSeconds = 0.6f;
    [SerializeField] float fadeInSeconds = 0.6f;
    [SerializeField] CinemachineVirtualCameraBase cam;
    CinemachinePositionComposer composer;
    Vector3 originalDamping;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        composer = cam.GetCinemachineComponent(CinemachineCore.Stage.Body) as CinemachinePositionComposer;
        originalDamping = composer.Damping;
    }

    async Task Fade(float targetTransparency, float duration)
    {
        float start = canvasGroup.alpha, t = 0;
        while (t < duration)
        {
            //A frame hitch (e.g. right after the teleport) can't swallow most of a short fade
            t += Mathf.Min(Time.deltaTime, 1f / 30f);
            canvasGroup.alpha = Mathf.Lerp(start, targetTransparency, t / duration);
            await Task.Yield();
            //Play Mode stopped during the fade (the editor keeps running tasks without a domain reload)
            if (!this || canvasGroup == null) return;
        }
        canvasGroup.alpha = targetTransparency;
    }

    public async Task FadeOut()
    {
        await Fade(1, fadeOutSeconds); //Fade to black
        SetDamping(Vector3.zero); //turn off damping
    }

    public async Task FadeIn()
    {
        await Fade(0, fadeInSeconds); //Fade to transparent
        SetDamping(originalDamping);
    }

    void SetDamping(Vector3 d)
    {
        if (!composer) return;
        composer.Damping = d;
    }
    public void NotifyTargetWarped(Transform target, Vector3 delta)
    {
        if (cam != null)
            cam.OnTargetObjectWarped(target, delta);
    }

    public void SnapCameraToTarget(Transform target)
    {
        var camTransform = cam.transform;
        Vector3 p = target.position;
        p.z = camTransform.position.z;

        cam.ForceCameraPosition(p, camTransform.rotation);
    }
}
