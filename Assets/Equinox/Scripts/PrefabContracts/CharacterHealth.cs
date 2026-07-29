using System;
using UnityEngine;

namespace Game.Gameplay.Characters
{
    /// <summary>
    /// Serialized health contract used by the shared character prefab family.
    /// The planning runtime mirrors its current values into this component.
    /// </summary>
    public sealed class CharacterHealth : MonoBehaviour
    {
        [SerializeField] private int maxHp = 100;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip damageClip;
        [SerializeField] private AudioClip deathClip;

        public int CurrentHp { get; private set; }
        public int MaxHp => maxHp;
        public bool IsDead { get; private set; }

        public event Action<int, int> OnHealthChanged;

        private void Awake()
        {
            Initialize(maxHp);
        }

        public void Initialize(int hp)
        {
            maxHp = Mathf.Max(1, hp);
            CurrentHp = maxHp;
            IsDead = false;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void SetHealth(int current, int maximum)
        {
            maxHp = Mathf.Max(1, maximum);
            CurrentHp = Mathf.Clamp(current, 0, maxHp);
            IsDead = CurrentHp == 0;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || IsDead)
                return;

            CurrentHp = Mathf.Clamp(CurrentHp - amount, 0, maxHp);
            IsDead = CurrentHp == 0;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);

            AudioClip clip = IsDead ? deathClip : damageClip;
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead)
                return;

            CurrentHp = Mathf.Clamp(CurrentHp + amount, 0, maxHp);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }
    }
}
