using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Platformer.Gameplay;
using static Platformer.Core.Simulation;
using Platformer.Model;
using Platformer.Core;
using UnityEngine.InputSystem;

namespace Platformer.Mechanics
{
    /// <summary>
    /// This is the main class used to implement control of the player.
    /// </summary>
    public class PlayerController : KinematicObject
    {
        public int score = 0; //점수계산을 위한 함수
        public AudioClip jumpAudio; // 공격 오디오 클립으로 사용 가능
        public AudioClip respawnAudio;
        public AudioClip ouchAudio;

        public float maxSpeed = 7;
        // public float jumpTakeOffSpeed = 7; // 점프를 사용하지 않으므로 주석 처리 또는 삭제

        // public JumpState jumpState = JumpState.Grounded; // 점프 상태를 사용하지 않음
        // private bool stopJump; // 점프를 사용하지 않음
        public Collider2D collider2d;
        public AudioSource audioSource;
        public Health health;
        public bool controlEnabled = true;

        // bool jump; // 점프를 사용하지 않음
        Vector2 move;
        SpriteRenderer spriteRenderer;
        internal Animator animator;
        readonly PlatformerModel model = Simulation.GetModel<PlatformerModel>();

        private InputAction m_MoveAction;
        private InputAction m_AttackAction; // m_JumpAction을 m_AttackAction으로 변경

        // ======================= 공격 기능 추가 부분 시작 =======================
        [Header("Attack Settings")]
        public int attackDamage = 1;
        public float attackDashSpeed = 8f; // 공격 시 돌진 속도
        public float attackDuration = 0.2f; // 공격 상태 지속 시간
        public float attackCooldown = 0.5f; // 공격 쿨타임

        private bool isAttacking = false;
        private float lastAttackTime = -1f;
        // ======================= 공격 기능 추가 부분 끝 =========================


        public Bounds Bounds => collider2d.bounds;

        // === 펫 추적용 상태 히스토리 ===
        public List<PlayerState> stateHistory = new List<PlayerState>();
        [SerializeField] private float historyDuration = 0.5f;
        // =============================

        void Awake()
        {
            health = GetComponent<Health>();
            audioSource = GetComponent<AudioSource>();
            collider2d = GetComponent<Collider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            if (model != null) model.player = this;

            m_MoveAction = InputSystem.actions.FindAction("Player/Move");
            // Input Action 이름을 "Jump"에서 "Attack"으로 변경해야 합니다.
            m_AttackAction = InputSystem.actions.FindAction("Player/Attack");

            m_MoveAction?.Enable();
            m_AttackAction?.Enable();

            if (collider2d == null) Debug.LogWarning("[PlayerController] Collider2D is missing.");
            if (health == null) Debug.LogWarning("[PlayerController] Health is missing.");
            if (audioSource == null) Debug.LogWarning("[PlayerController] AudioSource is missing.");
        }

        protected override void Update()
        {
            if (controlEnabled && !isAttacking) // 공격 중에는 이동 입력을 받지 않도록 수정
            {
                move.x = m_MoveAction != null ? m_MoveAction.ReadValue<Vector2>().x : 0f;

                // 점프 입력 대신 공격 입력 확인
                if (m_AttackAction != null && m_AttackAction.WasPressedThisFrame() && Time.time >= lastAttackTime + attackCooldown)
                {
                    Attack();
                }
            }
            else if (!isAttacking) // 공격 중이 아닐 때만 이동 값을 0으로 초기화
            {
                move.x = 0;
            }

            // UpdateJumpState(); // 점프 로직 비활성화
            base.Update();
        }

        // ======================= 공격 메서드 수정/추가 =======================
        private void Attack()
        {
            isAttacking = true;
            lastAttackTime = Time.time;

            // 바라보는 방향을 결정 (움직임이 없으면 현재 바라보는 방향 유지)
            float attackDirection = spriteRenderer.flipX ? -1f : 1f;

            // 공격 애니메이션 트리거
            animator.SetTrigger("attack");
            // 공격 오디오 재생 (기존 jumpAudio 활용)
            if (jumpAudio != null) audioSource.PlayOneShot(jumpAudio);

            // 공격 시 짧게 돌진
            velocity.x = attackDirection * attackDashSpeed;
            velocity.y = 0; // 공중 공격 시 중력 무시 또는 약하게 적용 가능

            // 일정 시간 후 공격 상태 해제
            StartCoroutine(StopAttackAfterDelay(attackDuration));
        }

        private IEnumerator StopAttackAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            isAttacking = false;
        }
        // =================================================================


        // void UpdateJumpState() { ... } // 이 메서드는 더 이상 필요 없으므로 삭제하거나 주석 처리합니다.

        protected override void ComputeVelocity()
        {
            // 공격 중이 아닐 때만 일반적인 속도 계산
            if (!isAttacking)
            {
                // 기존 점프 로직은 모두 제거
                if (move.x > 0.01f)
                    spriteRenderer.flipX = false;
                else if (move.x < -0.01f)
                    spriteRenderer.flipX = true;

                animator.SetBool("grounded", IsGrounded); // IsGrounded는 여전히 유용할 수 있음
                animator.SetFloat("velocityX", Mathf.Abs(velocity.x) / maxSpeed);

                targetVelocity = move * maxSpeed;
            }
        }

        void LateUpdate()
        {
            // 이 부분은 펫 추적용이므로 그대로 둡니다.
            var state = new PlayerState
            {
                Timestamp = Time.time,
                Position = transform.position,
                IsFlipped = spriteRenderer != null && spriteRenderer.flipX,
                VelocityX = Mathf.Abs(velocity.x) / maxSpeed,
                IsGrounded = IsGrounded
            };
            stateHistory.Add(state);

            float cutoff = Time.time - historyDuration;
            stateHistory.RemoveAll(s => s.Timestamp < cutoff);
        }

        // public enum JumpState { ... } // 이 enum은 더 이상 필요 없으므로 삭제하거나 주석 처리합니다.
    }
}