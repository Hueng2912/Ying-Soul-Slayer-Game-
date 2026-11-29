using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using System.Collections;

/// <summary>
/// Uses the supplied Mixamo FBX model and clip assets for enemy visuals.
/// The Enemy root keeps its CharacterController and gameplay scripts; only its
/// primitive renderer is hidden.
/// </summary>
public class EnemyModelAnimator : MonoBehaviour
{
    [Header("Model and animation assets")]
    public GameObject runningModel;
    public AnimationClip runningClip;
    public GameObject attackingModel;
    public AnimationClip attackingClip;
    [Header("Boss-only model and clips")]
    public GameObject bossRunningModel;
    public AnimationClip bossRunningClip;
    public GameObject bossAttackingModel;
    public AnimationClip bossAttackingClip;
    [Min(0.01f)] public float visualScale = 1f;
    [Tooltip("The Enemy root is centered in its capsule; Mixamo model roots are usually at the feet.")]
    public float visualLocalYOffset = -1f;
    [Min(0f)] public float attackExtraDisplayTime = 0.65f;
    [Min(0.01f)] public float modelTransitionDuration = 0.16f;

    private GameObject runningInstance;
    private GameObject attackingInstance;
    private PlayableGraph runningGraph;
    private AnimationClipPlayable runningPlayable;
    private PlayableGraph attackingGraph;
    private AnimationClipPlayable attackingPlayable;
    private float attackTimeRemaining;
    private bool attackVisualActive;
    private bool returningFromAttack;
    private Coroutine transitionCoroutine;
    private Vector3 fullVisualScale;
    private GameObject activeRunningModel;
    private AnimationClip activeRunningClip;
    private GameObject activeAttackingModel;
    private AnimationClip activeAttackingClip;

    void Awake()
    {
        fullVisualScale = Vector3.one * visualScale;
        EnemyHealth health = GetComponent<EnemyHealth>();
        bool isBoss = health != null && health.isBoss;
        activeRunningModel = isBoss && bossRunningModel != null ? bossRunningModel : runningModel;
        activeRunningClip = isBoss && bossRunningClip != null ? bossRunningClip : runningClip;
        activeAttackingModel = isBoss && bossAttackingModel != null ? bossAttackingModel : attackingModel;
        activeAttackingClip = isBoss && bossAttackingClip != null ? bossAttackingClip : attackingClip;

        if (activeRunningModel == null)
        {
            Debug.LogError("EnemyModelAnimator needs the Drunk Run Forward FBX assigned.", this);
            return;
        }

        Renderer[] primitiveRenderers = GetComponents<Renderer>();
        foreach (Renderer primitiveRenderer in primitiveRenderers)
            primitiveRenderer.enabled = false;

        runningInstance = CreateModelInstance(activeRunningModel, isBoss ? "Boss Running Model" : "Running Model");
        if (activeRunningClip != null)
            CreateAnimationGraph(runningInstance, activeRunningClip, true,
                out runningGraph, out runningPlayable);
        else
            Debug.LogWarning("Running model is loaded, but its animation clip is missing. The model will still be shown.", this);

        if (activeAttackingModel != null)
        {
            attackingInstance = CreateModelInstance(activeAttackingModel, isBoss ? "Boss Attacking Model" : "Attacking Model");
            attackingInstance.SetActive(false);
            if (activeAttackingClip == null)
                Debug.LogWarning("Attack model is loaded, but its animation clip is missing.", this);
        }
        else
        {
            Debug.LogWarning("EnemyModelAnimator has no attack model/clip; enemies will use the running model only.", this);
        }
    }

    GameObject CreateModelInstance(GameObject prefab, string instanceName)
    {
        GameObject instance = Instantiate(prefab, transform, false);
        instance.name = instanceName;
        instance.transform.localPosition = Vector3.up * visualLocalYOffset;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * visualScale;

        Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
        foreach (Animator animator in animators)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        return instance;
    }

    void CreateAnimationGraph(GameObject model, AnimationClip clip, bool loop,
        out PlayableGraph graph, out AnimationClipPlayable playable)
    {
        Animator animator = model.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
            Animator sourceAnimator = activeRunningModel.GetComponentInChildren<Animator>(true);
            if (sourceAnimator != null)
                animator.avatar = sourceAnimator.avatar;
        }

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create($"{name} {clip.name}");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, clip.name, animator);
        playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(true);
        if (loop)
            playable.SetDuration(double.PositiveInfinity);
        output.SetSourcePlayable(playable);
        graph.Play();
    }

    void Update()
    {
        bool runModelVisible = runningInstance != null && runningInstance.activeSelf;
        if (runningGraph.IsValid() && activeRunningClip != null && activeRunningClip.length > 0f &&
            runModelVisible)
        {
            double nextTime = runningPlayable.GetTime() + Time.deltaTime;
            if (nextTime >= activeRunningClip.length)
                nextTime %= activeRunningClip.length;
            runningPlayable.SetTime(nextTime);
            runningGraph.Evaluate(0f);
        }

        if (!attackVisualActive || returningFromAttack)
            return;

        attackTimeRemaining -= Time.deltaTime;
        if (attackingGraph.IsValid() && activeAttackingClip != null && activeAttackingClip.length > 0f)
        {
            double nextTime = attackingPlayable.GetTime() + Time.deltaTime;
            attackingPlayable.SetTime(Mathf.Min((float)nextTime, activeAttackingClip.length));
            attackingGraph.Evaluate(0f);
        }

        if (attackTimeRemaining <= 0f)
            FinishAttackVisual();
    }

    public void PlayAttackAnimation()
    {
        if (attackingInstance == null || activeAttackingClip == null)
            return;

        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
            transitionCoroutine = null;
        }

        if (!attackVisualActive)
        {
            attackVisualActive = true;
            attackingInstance.transform.localScale = Vector3.zero;
            attackingInstance.SetActive(true);
            CreateAnimationGraph(attackingInstance, activeAttackingClip, false,
                out attackingGraph, out attackingPlayable);
            transitionCoroutine = StartCoroutine(CrossFadeToAttackModel());
        }
        else
        {
            returningFromAttack = false;
            if (runningInstance != null)
            {
                runningInstance.SetActive(false);
                runningInstance.transform.localScale = fullVisualScale;
            }
            attackingInstance.transform.localScale = fullVisualScale;
            attackingInstance.SetActive(true);
            if (attackingGraph.IsValid())
            {
                attackingPlayable.SetTime(0d);
                attackingGraph.Play();
            }
        }

        attackTimeRemaining = Mathf.Max(0.1f, activeAttackingClip.length) + attackExtraDisplayTime;
    }

    void FinishAttackVisual()
    {
        if (returningFromAttack)
            return;
        returningFromAttack = true;
        transitionCoroutine = StartCoroutine(CrossFadeToRunModel());
    }

    IEnumerator CrossFadeToAttackModel()
    {
        float elapsed = 0f;
        while (elapsed < modelTransitionDuration)
        {
            float blend = Mathf.SmoothStep(0f, 1f, elapsed / modelTransitionDuration);
            if (runningInstance != null)
                runningInstance.transform.localScale = Vector3.Lerp(fullVisualScale, Vector3.zero, blend);
            if (attackingInstance != null)
                attackingInstance.transform.localScale = Vector3.Lerp(Vector3.zero, fullVisualScale, blend);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (runningInstance != null)
        {
            runningInstance.transform.localScale = fullVisualScale;
            runningInstance.SetActive(false);
        }
        if (attackingInstance != null)
            attackingInstance.transform.localScale = fullVisualScale;
        transitionCoroutine = null;
    }

    IEnumerator CrossFadeToRunModel()
    {
        if (runningInstance != null)
        {
            runningInstance.transform.localScale = Vector3.zero;
            runningInstance.SetActive(true);
        }
        if (runningGraph.IsValid())
            runningGraph.Play();

        float elapsed = 0f;
        while (elapsed < modelTransitionDuration)
        {
            float blend = Mathf.SmoothStep(0f, 1f, elapsed / modelTransitionDuration);
            if (attackingInstance != null)
                attackingInstance.transform.localScale = Vector3.Lerp(fullVisualScale, Vector3.zero, blend);
            if (runningInstance != null)
                runningInstance.transform.localScale = Vector3.Lerp(Vector3.zero, fullVisualScale, blend);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (attackingGraph.IsValid())
        {
            attackingGraph.Stop();
            attackingGraph.Destroy();
        }
        if (attackingInstance != null)
        {
            attackingInstance.transform.localScale = fullVisualScale;
            attackingInstance.SetActive(false);
        }
        if (runningInstance != null)
            runningInstance.transform.localScale = fullVisualScale;
        returningFromAttack = false;
        attackVisualActive = false;
        transitionCoroutine = null;
    }

    void OnDisable()
    {
        DestroyGraph(ref runningGraph);
        DestroyGraph(ref attackingGraph);
    }

    void OnDestroy()
    {
        DestroyGraph(ref runningGraph);
        DestroyGraph(ref attackingGraph);
    }

    static void DestroyGraph(ref PlayableGraph graph)
    {
        if (!graph.IsValid())
            return;
        graph.Stop();
        graph.Destroy();
    }
}
