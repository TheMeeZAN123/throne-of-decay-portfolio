using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Animator))]
public class EnemyAI : MonoBehaviour
{
    [Header("Targeting")]
    public Transform Player;
    public float ActivationRange = 12f;
    public float AttackRange = 2.25f;
    public float MoveSpeed = 3.5f;
    public float TurnSpeed = 8f;
    public float DecisionInterval = 0.35f;

    [Header("Attack")]
    public float ComboWindow = 0.5f;
    public float AttackCooldown = 0.25f;
    public int AttackDamage = 15;
    public float AttackHitDelay = 0.2f;
    public float AttackRadius = 1.25f;
    public Transform AttackPoint;
    public LayerMask AttackLayers = ~0; // default: set to Player layer at runtime if available
    public float AttackStaminaCost = 15f;

    [Header("Block")]
    public float BlockDuration = 1.0f;
    public float BlockStaminaCost = 10f;

    [Header("Dodge")]
    public float DodgeDuration = 0.6f;
    public float DodgeSpeed = 2.0f;
    public float DodgeStaminaCost = 20f;

    [Header("Debug")]
    public bool ShowDebugLogs = false;

    private Animator _animator;
    private Rigidbody _rb;
    private Stamina _stamina;

    private int _animIDAttack;
    private int _animIDAttackIndex;
    private int _animIDBlock;
    private int _animIDDodge;

    private bool _isActive = false;
    private bool _isAttacking = false;
    private bool _isBlocking = false;
    private bool _isDodging = false;

    private int _attackCount = 0;
    private float _lastAttackTime = -999f;
    private float _attackCooldownTimer = 0f;
    private Coroutine _attackRoutine;
    private const int MAX_COMBO = 3;
    private const float CHAIN_POINT = 0.9f;

    private float _decisionTimer = 0f;

    private void Start()
    {
        _animator = GetComponent<Animator>();
        _rb = GetComponent<Rigidbody>();
        _stamina = GetComponent<Stamina>();

        if (Player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                Player = playerObject.transform;
        }

        _animIDAttack = Animator.StringToHash("Attack");
        _animIDAttackIndex = Animator.StringToHash("AttackIndex");
        _animIDBlock = Animator.StringToHash("Block");
        _animIDDodge = Animator.StringToHash("Dodge");

        // Auto-limit attacks to the "Player" layer if it exists and no mask was set explicitly.
        int playerLayer = LayerMask.NameToLayer("Player");
        if (AttackLayers == ~0 && playerLayer != -1)
            AttackLayers = 1 << playerLayer;
    }

    private void Update()
    {
        if (Player == null) return;
        if (_stamina != null && _stamina.IsExhausted) return;

        float distance = Vector3.Distance(transform.position, Player.position);

        if (!_isActive)
        {
            if (distance <= ActivationRange)
                _isActive = true;
            else
                return;
        }

        if (!_isAttacking && !_isDodging)
            FaceTarget(Player.position);

        if (_attackCooldownTimer > 0f)
            _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - Time.deltaTime);

        _decisionTimer -= Time.deltaTime;
        if (_decisionTimer <= 0f)
        {
            _decisionTimer = DecisionInterval;
            DecideAction(distance);
        }
    }

    private void DecideAction(float distanceToPlayer)
    {
        if (_isAttacking || _isDodging || _isBlocking)
            return;

        // Move closer if out of range
        if (distanceToPlayer > AttackRange)
        {
            MoveTowardsPlayer();
            return;
        }

        // In range: bias toward attacking, rarely dodge.
        float roll = Random.value;
        if (roll < 0.6f)
        {
            TryAttack();
        }
        else if (roll < 0.9f)
        {
            StartCoroutine(BlockRoutine());
        }
        else
        {
            // low chance to dodge
            TryDodge();
        }
    }

    private void MoveTowardsPlayer()
    {
        if (_isBlocking) return;

        Vector3 direction = (Player.position - transform.position);
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;

        direction.Normalize();
        transform.position += direction * MoveSpeed * Time.deltaTime;
        FaceTarget(transform.position + direction);
    }

    private void FaceTarget(Vector3 targetPos)
    {
        Vector3 toTarget = targetPos - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(toTarget);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, TurnSpeed * Time.deltaTime);
    }

    private void TryAttack()
    {
        if (_attackCooldownTimer > 0f || _isAttacking) return;
        if (_stamina != null && !_stamina.Use(AttackStaminaCost))
        {
            if (ShowDebugLogs) Debug.Log("Enemy: not enough stamina to attack");
            return;
        }

        bool withinCombo = (Time.time - _lastAttackTime) <= ComboWindow && _attackCount > 0 && _attackCount < MAX_COMBO;
        int startIndex = withinCombo ? _attackCount + 1 : 1;

        StartAttack(startIndex);
    }

    private void StartAttack(int startIndex)
    {
        _attackCount = Mathf.Clamp(startIndex, 1, MAX_COMBO);
        _isAttacking = true;

        if (_attackRoutine != null)
            StopCoroutine(_attackRoutine);

        _attackRoutine = StartCoroutine(AttackSequence());
    }

    private void PlayAttackAnimation(int attackIndex)
    {
        _lastAttackTime = Time.time;
        _attackCooldownTimer = AttackCooldown;

        _animator.SetInteger(_animIDAttackIndex, attackIndex);
        if (attackIndex == 1)
        {
            _animator.ResetTrigger(_animIDAttack);
            _animator.SetTrigger(_animIDAttack);
        }
        _animator.CrossFade("Attack" + attackIndex, 0.05f, 0);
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

                // Randomly decide to chain while mid-animation after threshold
                if (!chainNext && _attackCount < MAX_COMBO && normalizedTime >= CHAIN_POINT)
                {
                    if (Random.value > 0.65f)
                    {
                        chainNext = true;
                        _attackCount++;
                        break; // start next loop attack
                    }
                }

                if (normalizedTime >= 0.98f)
                {
                    FinishAttack();
                    yield break;
                }

                if (Time.time - waitStart > 2f)
                {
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

        var processed = new HashSet<IDamageable>();
        IDamageable self = GetComponent<IDamageable>();

        foreach (var hit in hits)
        {
            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            if (damageable == null || processed.Contains(damageable))
                continue;
            if (damageable == self) continue;

            processed.Add(damageable);
            damageable.TakeDamage(AttackDamage);

            if (ShowDebugLogs) Debug.Log($"Enemy hit {hit.gameObject.name} for {AttackDamage}");
        }
    }

    private void FinishAttack()
    {
        _isAttacking = false;
        _attackRoutine = null;
        _lastAttackTime = Time.time;
        _attackCount = 0;
    }

    private IEnumerator BlockRoutine()
    {
        if (_isBlocking) yield break;
        if (_stamina != null && _stamina.IsExhausted) yield break;
        _isBlocking = true;

        if (_rb != null)
            _rb.velocity = Vector3.zero;

        _animator.SetBool(_animIDBlock, true);
        if (ShowDebugLogs) Debug.Log("Enemy block");

        yield return new WaitForSeconds(BlockDuration);

        _animator.SetBool(_animIDBlock, false);
        _isBlocking = false;
    }

    private void TryDodge()
    {
        if (_isDodging || _isAttacking) return;
        if (_stamina != null && !_stamina.Use(DodgeStaminaCost))
        {
            if (ShowDebugLogs) Debug.Log("Enemy: not enough stamina to dodge");
            return;
        }
        _isDodging = true;

        _animator.SetTrigger(_animIDDodge);

        StartCoroutine(DodgeRoutine());
        if (ShowDebugLogs) Debug.Log("Enemy dodge");
    }

    private IEnumerator DodgeRoutine()
    {
        float elapsed = 0f;
        Vector3 dodgeDir = (transform.position - Player.position).normalized;
        if (dodgeDir.sqrMagnitude < 0.001f)
            dodgeDir = -transform.forward;

        while (elapsed < DodgeDuration)
        {
            transform.position += dodgeDir * (MoveSpeed * DodgeSpeed) * Time.deltaTime;
            elapsed += Time.deltaTime;
            yield return null;
        }

        _isDodging = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, ActivationRange);

        Gizmos.color = Color.red;
        Transform origin = AttackPoint != null ? AttackPoint : transform;
        Gizmos.DrawWireSphere(origin.position, AttackRadius);
    }

    public bool IsBlocking => _isBlocking;

    public bool TryConsumeBlock()
    {
        if (!_isBlocking) return false;
        if (_stamina == null) return false;
        return _stamina.Use(BlockStaminaCost);
    }
}
