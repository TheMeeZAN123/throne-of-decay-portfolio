using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(ThirdPersonController))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Combat Settings")]
    public float ComboWindow = 0.5f;
    public float DodgeDuration = 0.6f;
    public float DodgeSpeed = 2.0f;
    public float DodgeDistance = 4.0f;
    public float DodgeTeleportDelay = 0.05f;
    public float DodgeTravelTime = 0.15f;
    public float DodgeCheckRadius = 0.4f;
    public LayerMask DodgeObstacles = ~0;
    public ParticleSystem DodgeStartFX;
    public ParticleSystem DodgeEndFX;

    [Header("Attack Settings")]
    public float AttackCooldown = 0.3f;
    public int AttackDamage = 25;
    public float AttackHitDelay = 0.15f;
    public float AttackRadius = 1.25f;
    public Transform AttackPoint;
    public LayerMask AttackLayers = ~0;

    [Header("Stamina Costs")]
    public float AttackStaminaCost = 20f;
    public float DodgeStaminaCost = 25f;
    public float BlockStaminaCost = 10f;

    [Header("Block Settings")]
    [Range(0f, 1f)]
    public float BlockMovementMultiplier = 0.3f;

    [Header("Debug")]
    public bool ShowDebugLogs = false;

    // Components
    private Animator _animator;
    private ThirdPersonController _movement;
    private PlayerHealth _health;
    private Stamina _stamina;
    private float _baseMoveSpeed;
    private Renderer[] _renderers;

    // Animator IDs
    private int _animIDAttack;
    private int _animIDAttackIndex;
    private int _animIDBlock;
    private int _animIDDodge;

    // State
    private bool _isAttacking = false;
    private bool _isBlocking = false;
    private bool _isDodging = false;
    private bool _isHealing = false;

    // combo
    private int _attackCount = 0;                // current attack index (1..4)
    private float _lastAttackTime = -999f;       // time when last attack started
    private float _attackCooldownTimer = 0f;
    private bool _comboQueued = false;
    private Coroutine _attackRoutine;
    private const int MAX_COMBO = 3;
    private const float CHAIN_POINT = 0.9f; // normalized time before chaining
    private bool _movementDisabledForAction = false;

    private int _combatLayerIndex = -1;
    private int _dodgeLayerIndex = -1;

    private void Start()
    {
        _animator = GetComponent<Animator>();
        _movement = GetComponent<ThirdPersonController>();
        _health = GetComponent<PlayerHealth>();
        _stamina = GetComponent<Stamina>();
        if (_movement != null) _baseMoveSpeed = _movement.MoveSpeed;
        _renderers = GetComponentsInChildren<Renderer>(true);

        _animIDAttack = Animator.StringToHash("Attack");
        _animIDAttackIndex = Animator.StringToHash("AttackIndex");
        _animIDBlock = Animator.StringToHash("Block");
        _animIDDodge = Animator.StringToHash("Dodge");

        _combatLayerIndex = GetLayerIndex("Combat");
        _dodgeLayerIndex = GetLayerIndex("Dodge");

        if (ShowDebugLogs)
            Debug.Log($"Combat initialized. DodgeLayer={_dodgeLayerIndex} CombatLayer={_combatLayerIndex}");
    }

    private void Update()
    {
        HandleCombatInput();
        UpdateCombatTimers();
    }

    private void HandleCombatInput()
    {
        if (_isDodging) return; // block inputs during dodge
        if (_isHealing) return; // block inputs during heal

        // Debug logs
        if (ShowDebugLogs)
        {
            if (Input.GetMouseButtonDown(0)) Debug.Log("INPUT: M1");
            if (Input.GetMouseButtonDown(1)) Debug.Log("INPUT: M2 down");
            if (Input.GetMouseButtonUp(1)) Debug.Log("INPUT: M2 up");
            if (Input.GetKeyDown(KeyCode.LeftControl)) Debug.Log("INPUT: LCtrl");
            if (Input.GetKeyDown(KeyCode.H)) Debug.Log("INPUT: Heal");
        }

        HandleAttackButton();

        // BLOCK
        bool blockDown = Input.GetMouseButtonDown(1);
        bool blockUp = Input.GetMouseButtonUp(1);
        HandleBlock(blockDown, blockUp);

        // DODGE
        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            TryDodge();
        }

        // HEAL
        if (Input.GetKeyDown(KeyCode.H))
        {
            TryHeal();
        }
    }

    private void HandleAttackButton()
    {
        if (!Input.GetMouseButtonDown(0)) return;

        if (_isBlocking || _isDodging || _isHealing)
        {
            if (ShowDebugLogs) Debug.Log("Blocked: cannot attack while blocking or dodging");
            return;
        }

        if (_stamina != null && !_stamina.Use(AttackStaminaCost))
        {
            if (ShowDebugLogs) Debug.Log("Not enough stamina to attack");
            return;
        }

        // cooldown gate when idle
        if (!_isAttacking && _attackCooldownTimer > 0f)
        {
            if (ShowDebugLogs) Debug.Log("Attack input ignored: cooldown");
            return;
        }

        // Already attacking -> queue next swing
        if (_isAttacking)
        {
            if (_attackCount < MAX_COMBO)
            {
                if (!_comboQueued && ShowDebugLogs) Debug.Log("Next combo attack queued");
                _comboQueued = true;
            }
            else if (ShowDebugLogs)
            {
                Debug.Log("Already at max combo");
            }
            return;
        }

        // not attacking -> start fresh combo
        StartAttack(1);
    }

    private void UpdateCombatTimers()
    {
        if (_attackCooldownTimer > 0f)
            _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - Time.deltaTime);
    }

    private void HandleBlock(bool blockDown, bool blockUp)
    {
        if (blockDown && !_isAttacking && !_isDodging)
        {
            _isBlocking = true;
            _animator.SetBool(_animIDBlock, true);
            ApplyBlockMoveModifier(true);
            SetMovementDisabled(true);
            if (ShowDebugLogs) Debug.Log("Block started");
        }

        if (blockUp)
        {
            _isBlocking = false;
            _animator.SetBool(_animIDBlock, false);
            ApplyBlockMoveModifier(false);
            SetMovementDisabled(false);
            if (ShowDebugLogs) Debug.Log("Block ended");
        }
    }

    private void ApplyBlockMoveModifier(bool blocking)
    {
        if (_movement == null) return;
        if (blocking)
            _movement.MoveSpeed = _baseMoveSpeed * BlockMovementMultiplier;
        else
            _movement.MoveSpeed = _baseMoveSpeed;
    }

    private void TryHeal()
    {
        if (_health == null) return;
        if (_isAttacking || _isDodging || _isBlocking || _isHealing) return;
        if (_stamina != null && (_stamina.IsExhausted || _stamina.Current <= 0f)) { if (ShowDebugLogs) Debug.Log("Heal blocked: no stamina"); return; }

        _isHealing = true;
        SetMovementDisabled(true);

        bool healed = _health.TryHeal();
        if (!healed && ShowDebugLogs) Debug.Log("Heal failed (no charges or dead)");

        _isHealing = false;
        SetMovementDisabled(false);
    }

    private void TryDodge()
    {
        if (_isAttacking || _isDodging || _isHealing || _isBlocking) return;
        if (_stamina != null && !_stamina.Use(DodgeStaminaCost))
        {
            if (ShowDebugLogs) Debug.Log("Not enough stamina to dodge");
            return;
        }

        _isDodging = true;
        SetMovementDisabled(true);
        _animator.SetTrigger(_animIDDodge);

        if (_dodgeLayerIndex != -1)
            _animator.SetLayerWeight(_dodgeLayerIndex, 1f);

        StartCoroutine(DodgeTeleportRoutine());
        if (ShowDebugLogs) Debug.Log("Dodge started");
    }

    private IEnumerator DodgeTeleportRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 direction = GetDodgeDirection();
        Vector3 targetPos = ComputeDodgeTarget(startPos, direction);

        SpawnFX(DodgeStartFX, startPos);
        SetRenderersVisible(false);

        // small delay for the blink feel
        yield return new WaitForSeconds(Mathf.Max(0f, DodgeTeleportDelay));

        // quick dash/lerp for more dramatic movement
        float travel = Mathf.Max(0.01f, DodgeTravelTime);
        float elapsed = 0f;
        while (elapsed < travel)
        {
            float t = Mathf.Clamp01(elapsed / travel);
            transform.position = Vector3.Lerp(startPos, targetPos, t);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = targetPos;

        SpawnFX(DodgeEndFX, targetPos);
        SetRenderersVisible(true);

        if (_dodgeLayerIndex != -1)
            _animator.SetLayerWeight(_dodgeLayerIndex, 0f);

        _isDodging = false;
        SetMovementDisabled(false);
        if (ShowDebugLogs) Debug.Log($"Dodge finished -> {targetPos}");
    }

    private void StartAttack(int startIndex)
    {
        _attackCount = Mathf.Clamp(startIndex, 1, MAX_COMBO);
        _isAttacking = true;
        _comboQueued = false;
        SetMovementDisabled(true);

        if (_attackRoutine != null)
            StopCoroutine(_attackRoutine);

        _attackRoutine = StartCoroutine(AttackSequence());
    }

    private void PlayAttackAnimation(int attackIndex)
    {
        _lastAttackTime = Time.time;
        _attackCooldownTimer = AttackCooldown;

        _animator.SetInteger(_animIDAttackIndex, attackIndex);

        // Trigger only on first, but crossfade every attack to ensure it starts
        if (attackIndex == 1)
        {
            _animator.ResetTrigger(_animIDAttack);
            _animator.SetTrigger(_animIDAttack);
        }

        _animator.CrossFade("Attack" + attackIndex, 0.05f, 0);

        if (_combatLayerIndex != -1)
            _animator.SetLayerWeight(_combatLayerIndex, 1f);
    }

    private IEnumerator AttackSequence()
    {
        while (true)
        {
            PlayAttackAnimation(_attackCount);
            if (AttackHitDelay > 0f)
                yield return new WaitForSeconds(AttackHitDelay);

            ApplyDamage();

            bool chainNext = false;
            float waitStart = Time.time;

            while (true)
            {
                AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
                float normalizedTime = state.normalizedTime;

                if (!chainNext && _comboQueued && _attackCount < MAX_COMBO && normalizedTime >= CHAIN_POINT)
                {
                    chainNext = true;
                    _comboQueued = false;
                    _attackCount++;
                    break; // start next attack in the loop
                }

                if (normalizedTime >= 0.98f)
                {
                    FinishAttack();
                    yield break;
                }

                if (Time.time - waitStart > 2f)
                {
                    if (ShowDebugLogs) Debug.LogWarning("Attack animation timeout -> combo aborted");
                    FinishAttack();
                    yield break;
                }

                yield return null;
            }
        }
    }

    private void ApplyDamage()
    {
        Transform origin = AttackPoint != null ? AttackPoint : transform;
        Collider[] hits = Physics.OverlapSphere(origin.position, AttackRadius, AttackLayers, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0) return;

        var processed = new HashSet<EnemyHealth>();

        foreach (var hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null || processed.Contains(enemy))
                continue;

            processed.Add(enemy);
            enemy.TakeDamage(AttackDamage);

            if (ShowDebugLogs) Debug.Log($"Hit {enemy.gameObject.name} for {AttackDamage} damage");
        }
    }

    private Vector3 GetDodgeDirection()
    {
        if (_movement != null && _movement.LastMoveDirection.sqrMagnitude > 0.001f)
            return _movement.LastMoveDirection.normalized;

        Vector3 dir = transform.forward;
        return dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
    }

    private Vector3 ComputeDodgeTarget(Vector3 startPos, Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
        direction.Normalize();

        Vector3 origin = startPos + Vector3.up * 0.1f;
        float maxDist = DodgeDistance;

        // Avoid clipping into obstacles; use a sphere cast to keep some clearance
        if (Physics.SphereCast(origin, DodgeCheckRadius, direction, out RaycastHit hit, DodgeDistance, DodgeObstacles, QueryTriggerInteraction.Ignore))
        {
            maxDist = Mathf.Max(0.5f, hit.distance - 0.1f);
        }

        Vector3 target = startPos + direction * maxDist;
        target.y = startPos.y; // keep same height to avoid dipping into the floor
        return target;
    }

    private void SpawnFX(ParticleSystem fx, Vector3 position)
    {
        if (fx == null) return;
        ParticleSystem instance = Instantiate(fx, position, Quaternion.identity);
        instance.Play();
        Destroy(instance.gameObject, instance.main.duration + instance.main.startLifetime.constantMax);
    }

    private void SetRenderersVisible(bool visible)
    {
        if (_renderers == null) return;
        for (int i = 0; i < _renderers.Length; i++)
            if (_renderers[i] != null) _renderers[i].enabled = visible;
    }

    private void FinishAttack()
    {
        _isAttacking = false;
        _comboQueued = false;
        _attackRoutine = null;
        _lastAttackTime = Time.time;
        _attackCount = 0;
        SetMovementDisabled(false);

        if (_combatLayerIndex != -1)
            _animator.SetLayerWeight(_combatLayerIndex, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Transform origin = AttackPoint != null ? AttackPoint : transform;
        if (origin == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin.position, AttackRadius);

        // Dodge clearance check radius around the player position
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.5f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, DodgeCheckRadius);
    }

    private int GetLayerIndex(string layerName)
    {
        for (int i = 0; i < _animator.layerCount; i++)
            if (_animator.GetLayerName(i) == layerName) return i;
        return -1;
    }

    // Optional external API
    public bool IsAttacking() => _isAttacking;
    public bool IsBlocking() => _isBlocking;
    public bool IsDodging() => _isDodging;
    public bool CanMove() => !_movementDisabledForAction && !_isAttacking && !_isDodging && !_isBlocking && !_isHealing && (_stamina == null || (!_stamina.IsExhausted && _stamina.Current > 0f));

    private void SetMovementDisabled(bool disabled)
    {
        _movementDisabledForAction = disabled;
        if (_movement != null)
            _movement.CanMoveOverride = !disabled;
    }
}
