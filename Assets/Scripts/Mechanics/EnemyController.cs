using System.Collections;
using System.Collections.Generic;
using Platformer.Gameplay;
using UnityEngine;
using static Platformer.Core.Simulation;

namespace Platformer.Mechanics
{
    /// <summary>
    /// A simple controller for enemies. Provides movement control over a patrol path.
    /// </summary>
    [RequireComponent(typeof(AnimationController), typeof(Collider2D))]
    public class EnemyController : MonoBehaviour
    {
        public PatrolPath path;
        public AudioClip ouch;

        internal PatrolPath.Mover mover;
        internal AnimationController control;
        internal Collider2D _collider;
        internal AudioSource _audio;
        SpriteRenderer spriteRenderer;

        // ======================= 체력 추가 부분 시작 =======================
        public int health = 1; // 몬스터의 체력을 1로 설정
        // ======================= 체력 추가 부분 끝 =========================

        public Bounds Bounds => _collider.bounds;

        void Awake()
        {
            control = GetComponent<AnimationController>();
            _collider = GetComponent<Collider2D>();
            _audio = GetComponent<AudioSource>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            var player = collision.gameObject.GetComponent<PlayerController>();
            if (player != null)
            {
                var ev = Schedule<PlayerEnemyCollision>();
                ev.player = player;
                ev.enemy = this;
            }
        }

        // ======================= 피격 및 사망 처리 추가 부분 시작 =======================

        /// <summary>
        /// 외부(주로 플레이어의 공격)에서 호출하여 몬스터에게 데미지를 줍니다.
        /// </summary>
        /// <param name="damage">입힐 데미지 양</param>
        public void TakeDamage(int damage)
        {
            // 체력을 데미지만큼 감소시킵니다.
            health -= damage;

            // 체력이 0 이하가 되면 Die 메서드를 호출합니다.
            if (health <= 0)
            {
                Die();
            }
            // 아직 살아있다면 피격 사운드를 재생합니다.
            else
            {
                _audio.PlayOneShot(ouch);
            }
        }

        /// <summary>
        /// 몬스터가 사망했을 때 처리할 로직
        /// </summary>
        private void Die()
        {
            // 피격 사운드를 재생합니다.
            _audio.PlayOneShot(ouch);

            // 몬스터 오브젝트를 파괴합니다.
            Destroy(gameObject);

            // 여기에 추가적으로 사망 애니메이션 재생, 아이템 드랍 등의 코드를 넣을 수 있습니다.
        }

        // ======================= 피격 및 사망 처리 추가 부분 끝 =========================


        void Update()
        {
            if (path != null)
            {
                if (mover == null) mover = path.CreateMover(control.maxSpeed * 0.5f);
                control.move.x = Mathf.Clamp(mover.Position.x - transform.position.x, -1, 1);
            }
        }
    }
}