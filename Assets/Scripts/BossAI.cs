using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Boss AI focused on taunts, phase reactions, and light/heavy attack combos.
/// No dodge/stamina. Heavily biased to attack when in range.
/// </summary>
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BossHealth))]
public class BossAI : MonoBehaviour
{
    [Header("Targeting")]
    public Transform Player;
    public float ActivationRange = 18f;
    public float MoveSpeed = 2.5f;
    public float TurnSpeed = 6f;
    public float AttackRange = 2.8f;
    public float DecisionInterval = 0.25f;

    [Header("Light Combo")]
    public float LightHitDelay = 0.25f;
    public float LightChainDelay = 0.2f;
    public int LightDamage = 20;
    public float LightRadius = 2.2f;
    public int LightComboMin = 2;
    public int LightComboMax = 3;

    [Header("Heavy Combo")]
    public float HeavyHitDelay = 0.35f;
    public float HeavyChainDelay = 0.25f;
    public int HeavyDamage = 40;
    public float HeavyRadius = 2.6f;
    public int HeavyComboMin = 1;
    public int HeavyComboMax = 2;

    [Header("Taunt/React")]
    public float TauntDuration = 2.0f;
    public string[] TauntStates = { "Taunt1", "Taunt2" };
    public string HalfHPReactState = "ReactBig";
    public string LowHPReactState = "ReactCritical";
    public float ReactDuration = 2.0f;

    [Header("Animator State Names")]
    public string LightPrefix = "AttackLight";
    public string HeavyPrefix = "AttackHeavy";

    [Header("Hit Detection")]
    public LayerMask AttackLayers = ~0;
    public Transform AttackPoint;

    [Header("Debug")]
    public bool ShowDebugLogs = false;

    private Animator _animator;
    private BossHealth _health;
    private int _animIDSpeed;
    private bool _isActive = false;
    private bool _isAttacking = false;
    private bool _isReacting = false;
    private float _moveSpeedParam = 0f;
    private float _decisionTimer = 0f;

    private void Start()
    {
        _animator = GetComponent<Animator>();
        _health = GetComponent<BossHealth>();
        _animIDSpeed = Animator.StringToHash("Speed");

        if (Player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                Player = playerObject.transform;
        }

        _health.HalfHealthReached += OnHalfHP;
        _health.LowHealthReached += OnLowHP;
    }

    private void OnDestroy()
    {
        if (_health != null)
        {
            _health.HalfHealthReached -= OnHalfHP;
            _health.LowHealthReached -= OnLowHP;
        }
    }

    private void Update()
    {
        if (Player == null) return;
        if (_health.IsDead) return;
        if (_isReacting) return;

        float distance = Vector3.Distance(transform.position, Player.position);

        if (!_isActive)
        {
            if (distance <= ActivationRange)
            {
                _isActive = true;
                StartCoroutine(TauntRoutine());
            }
            else
            {
                return;
            }
        }

        if (!_isAttacking)
            FaceTarget(Player.position);

        _decisionTimer -= Time.deltaTime;
        if (_decisionTimer <= 0f)
        {
            _decisionTimer = DecisionInterval;
            DecideAction(distance);
        }

        // apply move speed parameter
        _animator.SetFloat(_animIDSpeed, _moveSpeedParam);
    }

    private void DecideAction(float distance)
    {
        if (_isAttacking || _isReacting) return;

        if (distance > AttackRange)
        {
            MoveTowardsPlayer();
            return;
        }

        // Bias to attack (e.g., 80% attack, 20% idle shuffle)
        float roll = Random.value;
        if (roll < 0.8f)
        {
            bool heavy = Random.value < 0.35f; // 35% heavy
            if (heavy)
                StartCoroutine(HeavyCombo());
            else
                StartCoroutine(LightCombo());
        }
        else
        {
            // small idle/face target
            MoveTowardsPlayer();
        }
    }

    private void MoveTowardsPlayer()
    {
        Vector3 dir = (Player.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        dir.Normalize();
        transform.position += dir * MoveSpeed * Time.deltaTime;
        FaceTarget(transform.position + dir);
        _moveSpeedParam = 1f;
    }

    private void FaceTarget(Vector3 targetPos)
    {
        Vector3 toTarget = targetPos - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f) return;
        Quaternion look = Quaternion.LookRotation(toTarget);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, TurnSpeed * Time.deltaTime);
        _moveSpeedParam = Mathf.Lerp(_moveSpeedParam, 0.3f, Time.deltaTime * 5f); // small idle sway
    }

    private IEnumerator TauntRoutine()
    {
        _isReacting = true;
        _health.SetInvulnerable(true);

        string tauntState = TauntStates != null && TauntStates.Length > 0
            ? TauntStates[Random.Range(0, TauntStates.Length)]
            : "Taunt";
        _animator.CrossFade(tauntState, 0.1f, 0);
        yield return new WaitForSeconds(TauntDuration);

        _health.SetInvulnerable(false);
        _isReacting = false;
        _moveSpeedParam = 0f;
    }

    private IEnumerator LightCombo()
    {
        _isAttacking = true;
        int chainLength = Random.Range(LightComboMin, LightComboMax + 1);

        for (int i = 1; i <= chainLength; i++)
        {
            string stateName = LightPrefix + i;
            yield return PlayAttackAndWait(stateName, LightHitDelay, LightChainDelay, LightRadius, LightDamage);
        }

        _isAttacking = false;
        _moveSpeedParam = 0f;
    }

    private IEnumerator HeavyCombo()
    {
        _isAttacking = true;
        int chainLength = Random.Range(HeavyComboMin, HeavyComboMax + 1);

        for (int i = 1; i <= chainLength; i++)
        {
            string stateName = HeavyPrefix + i;
            yield return PlayAttackAndWait(stateName, HeavyHitDelay, HeavyChainDelay, HeavyRadius, HeavyDamage);
        }

        _isAttacking = false;
        _moveSpeedParam = 0f;
    }

    private IEnumerator PlayAttackAndWait(string stateName, float hitDelay, float chainDelay, float radius, int damage)
    {
        _animator.CrossFade(stateName, 0.05f, 0);
        float started = Time.time;

        // wait for hit moment
        if (hitDelay > 0f)
            yield return new WaitForSeconds(hitDelay);
        ApplyDamage(radius, damage);

        // wait until animation nearly finishes or at least chainDelay elapsed
        float minEndTime = Time.time + chainDelay;
        int layer = 0;
        while (true)
        {
            AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(layer);
            if (info.IsName(stateName) && info.normalizedTime >= 0.95f && Time.time >= minEndTime)
                break;
            if (Time.time - started > 5f) break; // safety
            yield return null;
        }
    }

    private IEnumerator ReactRoutine(string stateName)
    {
        _isReacting = true;
        _health.SetInvulnerable(true);
        _animator.CrossFade(stateName, 0.1f, 0);
        yield return new WaitForSeconds(ReactDuration);
        _health.SetInvulnerable(false);
        _isReacting = false;
    }

    private void OnHalfHP()
    {
        if (gameObject.activeInHierarchy)
            StartCoroutine(ReactRoutine(HalfHPReactState));
    }

    private void OnLowHP()
    {
        if (gameObject.activeInHierarchy)
            StartCoroutine(ReactRoutine(LowHPReactState));
    }

    private void ApplyDamage(float radius, int damage)
    {
        Transform origin = AttackPoint != null ? AttackPoint : transform;
        Collider[] hits = Physics.OverlapSphere(origin.position, radius, AttackLayers, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0) return;

        var processed = new HashSet<IDamageable>();
        IDamageable self = GetComponent<IDamageable>();

        foreach (var hit in hits)
        {
            IDamageable dmg = hit.GetComponentInParent<IDamageable>();
            if (dmg == null || processed.Contains(dmg) || dmg == self) continue;
            processed.Add(dmg);
            dmg.TakeDamage(damage);
            if (ShowDebugLogs) Debug.Log($"Boss hit {hit.gameObject.name} for {damage}");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Transform origin = AttackPoint != null ? AttackPoint : transform;
        Gizmos.DrawWireSphere(origin.position, AttackRange);
    }
}
